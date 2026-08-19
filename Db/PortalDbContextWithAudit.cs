using FrutaDivinaAuthEngine.Dto;
using FrutaDivinaAuthEngine.GUI;
using FrutaDivinaAuthEngine.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using NuGet.Protocol;
using PortalFrutaDivina.Data;
using System.Linq;
using System.Reflection;

namespace FrutaDivinaAuthEngine.Db
{
	public class PortalDbContextWithAudit : PortalDbContext
	{
		private readonly AuditSender _auditSender;

		private AuthorizedCampoCollection _authorizedCampos = new AuthorizedCampoCollection();

		// Cache para controlar os IDs negativos quando estamos em modo Offline
		private readonly Dictionary<Type, int> _cacheIdsNegativos = new Dictionary<Type, int>();

		// Propriedade auxiliar para saber se estamos ligados ao SQLite
		private bool IsSqlite => this.Database.ProviderName != null && this.Database.ProviderName.EndsWith("Sqlite");

		public PortalDbContextWithAudit(DbContextOptions<PortalDbContext> options, AuditSender auditSender)
			: base(options)
		{
			_auditSender = auditSender;
			_authorizedCampos = _auditSender.AuthorizedCampos.GetAuthorizedCampos();
		}

		// Override to disallow direct calls to SaveChanges()
		public override int SaveChanges()
		{
			throw new InvalidOperationException("Direct calls to SaveChanges() are not allowed. Use SaveChangesWithAudit(string formName) instead.");
		}

		// Override to disallow direct calls to SaveChangesAsync()
		public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
		{
			throw new InvalidOperationException("Direct calls to SaveChangesAsync() are not allowed. Use SaveChangesWithAuditAsync(string formName) instead.");
		}

		// SaveChanges without audit logging or CamposId validation
		public int SaveChangesBypass()
		{
			if (IsSqlite)
			{
				GerarIdsNegativosParaNovasEntidades();
			}

			// Directly save the changes to the database without performing any validation or logging
			return base.SaveChanges();
		}

		// SaveChanges with audit logging
		public int SaveChangesWithAudit(string formName)
		{
			if (IsSqlite)
			{
				GerarIdsNegativosParaNovasEntidades();
			}

			if (_auditSender.AuthDesativado)
				return base.SaveChanges();

			if(formName.StartsWith("Transitados"))
				return base.SaveChanges();

			// Step 1: Prepare the audit entry
			var auditEntryDto = new AuditEntryDto
			{
				AppName = _auditSender.AppName,
				FormName = formName
			};

			var newEntries = new Dictionary<(string TableName, string TempId), EntityEntry>();  // Track added entries
			bool hasChanges = false;

			// Step 2: Collect new values for additions or modifications (before SaveChanges)
			foreach (var entry in ChangeTracker.Entries())
			{
				if (entry.State == EntityState.Unchanged)
					continue;

				if (entry.State == EntityState.Modified || entry.State == EntityState.Added || entry.State == EntityState.Deleted)
				{
					// Recursively search for the "Campos" entity in the object hierarchy
					if (FindAndValidateCamposId(entry))
					{
						throw new InvalidOperationException("Saving data is denied for this field.");
					}

					// Use custom order (orderedProperties) to order entry.Properties
					foreach (var property in entry.Properties)
					{
						if (property.Metadata.IsConcurrencyToken)
							continue;

						var newValue = entry.CurrentValues[property.Metadata.Name]?.ToString();
						var oldValue = entry.OriginalValues[property.Metadata.Name]?.ToString();

						if (entry.State == EntityState.Modified)
						{
							if (newValue != oldValue)
							{
								auditEntryDto.AddOldValue(
									property.Metadata.Name,
									oldValue,
									entry.Entity.GetType().Name,
									entry.State.ToString(),
									entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue?.ToString()
								);

								// Add new value to audit
								auditEntryDto.AddNewValue(
									property.Metadata.Name,
									newValue,
									entry.Entity.GetType().Name,
									entry.State.ToString(),
									entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue?.ToString()
								);

								hasChanges = true;
							}
						}
						else if (entry.State == EntityState.Added)
						{
							var primaryKey = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue?.ToString();

							// Add new value to audit
							auditEntryDto.AddNewValue(
								property.Metadata.Name,
								newValue,
								entry.Entity.GetType().Name,
								"Added",
								primaryKey
							);

							newEntries.TryAdd((entry.Entity.GetType().Name, primaryKey), entry);
							hasChanges = true;
						}
						// Handle Deleted entries
						else
						{
							auditEntryDto.AddOldValue(
								property.Metadata.Name,
								oldValue,
								entry.Entity.GetType().Name,
								entry.State.ToString(),
								entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue?.ToString()
							);
							hasChanges = true;
						}
					}
				}
			}

			// Step 3: Save the changes to the database (this generates IDs for new entries)
			var result = base.SaveChanges();

			// Step 4: Update the audit entries with the generated IDs for new records
			foreach (var entry in newEntries)
			{
				var generatedId = entry.Value.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue?.ToString();

				auditEntryDto.EditRecordPrimaryKey(
						 entry.Value.Entity.GetType().Name,
						 "Added",
						 entry.Key.TempId,
						 generatedId // Update only the RecordId with the newly generated ID
				);
			}

			// Step 5: Only send audit logs if there are changes
			if (hasChanges)
			{
				Task.Run(async () => await _auditSender.SendAuditToServerAsync(auditEntryDto));
			}

			return result;
		}

		private bool FindAndValidateCamposId(
			EntityEntry entry,
			HashSet<object> visitedEntities = null)
		{
			if (entry?.Entity == null)
				return false;

			// Inicializa o conjunto de visitados na primeira chamada
			visitedEntities ??= new HashSet<object>();

			var entity = entry.Entity;

			// Se já visitámos esta instância de entidade, abortamos aqui
			if (!visitedEntities.Add(entity))
				return false;

			// Se for a entidade Campos, valida o Id
			if (entity.GetType().Name == "Campos")
			{
				var idProp = entity.GetType().GetProperty("Id");
				if (idProp?.GetValue(entity) is int camposIdValue)
				{
					var campo = _authorizedCampos.GetByCamposId(camposIdValue);
					if (!campo.Authorized)
					{
						AuthEngineMessageBox
							.ShowError($"User is not allowed to save data for Campo {campo.CampoName}.");
						return true;  // Campos não autorizado
					}
				}
				return false;  // Campos válido ou sem Id
			}

			// Percorre as navegações
			foreach (var navigation in entry.Navigations)
			{
				if (!navigation.IsLoaded)
					navigation.Load();

				var current = navigation.CurrentValue;
				if (current is IEnumerable<object> coll)
				{
					foreach (var child in coll)
					{
						var childEntry = entry.Context.Entry(child);
						if (FindAndValidateCamposId(childEntry, visitedEntities))
							return true;
					}
				}
				else if (current != null)
				{
					var childEntry = entry.Context.Entry(current);
					if (FindAndValidateCamposId(childEntry, visitedEntities))
						return true;
				}
			}

			return false;
		}

		private bool FindAndValidateCamposId_(EntityEntry entry)
		{
			var entity = entry.Entity;

			if (entity == null)
			{
				return false;
			}

			var entityType = entity.GetType();

			// Check if the entity is of type "Campos" and has an "Id" property
			if (entityType.Name == "Campos")
			{
				var idProperty = entityType.GetProperty("Id");
				if (idProperty != null && idProperty.GetValue(entity) is int camposIdValue)
				{
					// Use AuthorizedCampoCollection for validation
					var campo = _authorizedCampos.GetByCamposId(camposIdValue);
					if (!campo.Authorized)
					{
						AuthEngineMessageBox.ShowError($"User is not allowed to save data for Campo {campo.CampoName}.");
						return true; // Unauthorized CamposId found
					}
				}
				return false; // Valid CamposId or no Id found
			}

			// Explicitly load related entities (foreign key objects or collections) if they are not already loaded
			foreach (var navigation in entry.Navigations)
			{
				if (!navigation.IsLoaded)
				{
					// Explicitly load the navigation property
					navigation.Load();
				}

				// Handle collections and single related entities
				if (navigation.CurrentValue is IEnumerable<object> relatedEntities)
				{
					// Recursively check each related entity
					foreach (var relatedEntity in relatedEntities)
					{
						var relatedEntry = entry.Context.Entry(relatedEntity);
						if (FindAndValidateCamposId(relatedEntry))
						{
							return true; // Invalid CamposId found in related entity
						}
					}
				}
				else if (navigation.CurrentValue is object relatedEntity)
				{
					var relatedEntry = entry.Context.Entry(relatedEntity);
					if (FindAndValidateCamposId(relatedEntry))
					{
						return true; // Invalid CamposId found in related entity
					}
				}
			}

			return false; // No unauthorized CamposId found
		}

		// --- COLAR NO FIM DA CLASSE ---

		private void GerarIdsNegativosParaNovasEntidades()
		{
			// Filtra apenas registos novos (Added)
			var entries = ChangeTracker.Entries().Where(e => e.State == EntityState.Added);

			foreach (var entry in entries)
			{
				var pk = entry.Metadata.FindPrimaryKey();
				// Verifica se tem chave primária simples (1 campo)
				if (pk != null && pk.Properties.Count == 1)
				{
					var prop = pk.Properties[0];
					// Verifica se é INT e se ainda está a 0
					if (prop.ClrType == typeof(int))
					{
						var currentVal = (int)entry.Property(prop.Name).CurrentValue;
						if (currentVal == 0)
						{
							int novoId = ObterProximoIdNegativo(entry.Metadata.ClrType);
							entry.Property(prop.Name).CurrentValue = novoId;
						}
					}
				}
			}
		}

		private int ObterProximoIdNegativo(Type tipoEntidade)
		{
			if (!_cacheIdsNegativos.ContainsKey(tipoEntidade))
			{
				// Cria um seed baseado no tempo para evitar repetir IDs se reiniciar a App
				int seed = -Math.Abs(Environment.TickCount);
				if (seed >= 0) seed = -1; // Garante que é negativo
				_cacheIdsNegativos[tipoEntidade] = seed;
			}

			// Decrementa (ex: -500, -501, -502)
			_cacheIdsNegativos[tipoEntidade]--;
			return _cacheIdsNegativos[tipoEntidade];
		}
	}
}
