using FrutaDivinaAuthEngine.Dto;
using FrutaDivinaAuthEngine.IO;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

namespace FrutaDivinaAuthEngine.Helpers
{
	public class AuditSender
    {
        private readonly AuthManager _authManager;

        public AuditSender(AuthManager authManager)
        {
            _authManager = authManager;
        }

        public string AppName => _authManager.AppName;
        public bool AuthDesativado => _authManager.AuthDesativado;

        // Resolve AuditSender using the ServiceProvider from Program.cs
        public AuthorizedCampoManager AuthorizedCampos => _authManager.ServiceProvider.GetRequiredService<AuthorizedCampoManager>();

        public async Task SendAuditToServerAsync(AuditEntryDto auditEntry)
        {
            try
            {
				// Retrieve the access token from AuthManager (which is a singleton)
				var accessToken = await _authManager.GetAccessToken();

				// Retrieve the API endpoint for sending audit logs
				var apiEndpoint = _authManager.GetApiUrl("Auth/LogAudit");

				// Get the HWID using AuthEngine or custom helper
				var hwid = HardwareIdHelper.GetCombinedHardwareId();  // Helper for HWID

				// Prepare the token model DTO
				var tokenModel = new ClientTokenModelDto
				{
					AccessToken = accessToken,
					Hwid = hwid
				};

				// Prepare the final payload with token and the single audit entry
				var payload = new
				{
					TokenModel = tokenModel,
					AuditEntry = auditEntry  // Single audit entry being passed
				};

				// Serialize the payload to JSON format
				var jsonPayload = JsonSerializer.Serialize(payload);
				var httpContent = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

				using (var client = new HttpClient())
				{
					try
					{
						// Send the audit data to the server
						var response = await client.PostAsync(apiEndpoint, httpContent);

						if (!response.IsSuccessStatusCode)
						{
							var responseContent = await response.Content.ReadAsStringAsync();
							Logging.LogError("SendAuditToServerAsync", $"Failed to send audit log. " +
								$"\nServer response: {responseContent}");
						}
					}
					catch (Exception ex)
					{
						Logging.LogError("SendAuditToServerAsync", $"Error sending audit log: {ex.Message}");
					}
				}
			}
            catch (Exception ex)
            {
				Logging.LogError("SendAuditToServerAsync", $"Error processing audit log: {ex.Message}");
			}
        }
    }
}
