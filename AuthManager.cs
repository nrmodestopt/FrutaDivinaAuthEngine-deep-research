using FrutaDivinaAuthEngine.Attributes;
using FrutaDivinaAuthEngine.Config;
using FrutaDivinaAuthEngine.Dto;
using FrutaDivinaAuthEngine.GUI;
using FrutaDivinaAuthEngine.Helpers;
using FrutaDivinaAuthEngine.IO;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using NuGet.Packaging;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace FrutaDivinaAuthEngine
{
	public class AuthManager
	{
		private readonly bool _authDesativado = false;
		private readonly bool _devMode;
		private readonly string _appName;

		private readonly RSA _publicKey;
		private readonly AuthConfiguration _authConfig;

		private int _refreshRetries = 5;        // máximo de tentativas
		private int _refreshRetryDelayMs = 1000; // delay base (ms) entre tentativas

		private string _accessToken;
		private string _refreshToken;
		private string _refreshTokenId;
		private bool _keepSessionAlive;

		private string serverToPing = "www.google.com"; // Change this to your target server
		private int timeoutMs = 3000; // 3-second timeout for the ping

		private ClaimManager _claimManager;

		public bool AuthDesativado => _devMode || _authDesativado;

		public bool? IsAdmin => _claimManager?.IsAdmin();

		public IServiceProvider ServiceProvider { get; private set; }

		// Constructs full API URL based on endpoint
		//public string GetApiUrl(string endpoint) => $"{_authConfig.ApiBaseUrl}{endpoint}";

		public string GetApiUrl(string endpoint) =>
			_devMode
				? $"{_authConfig.ApiDevUrl}{endpoint}"
				: $"{_authConfig.ApiBaseUrl}{endpoint}";

		public string NomeCompleto => _claimManager?.GetFullName() ?? "Guest";

		public string Email => _claimManager?.GetEmail() ?? "N/A";

		public string UserId => _claimManager?.GetUserId() ?? "0c1a0349-7df7-4fbd-9e1b-65db9c3fc4b7";

		public string AppName => _appName ?? "NoName";

		public AuthManager(string appname, bool devMode)
		{
			_appName = appname;
			_devMode = devMode;

			_authConfig = new AuthConfiguration();

			if (!AuthDesativado)
			{
				_publicKey = LoadPublicKey();
				_accessToken = LoadAccessToken();
				_refreshToken = LoadRefreshToken();
				_refreshTokenId = LoadRefreshTokenId();

				if (_accessToken != null)
				{
					_claimManager = new ClaimManager(_accessToken);
				}
			}

			// Initialize DI container
			var serviceCollection = new ServiceCollection();
			ConfigureServices(serviceCollection);
			ServiceProvider = serviceCollection.BuildServiceProvider();
		}

		private void ConfigureServices(ServiceCollection services)
		{
			// Register AuthorizedCampoManager as a singleton
			services.AddSingleton<AuthorizedCampoManager>();
			services.AddSingleton<AuthorizedFormManager>();
		}

		public void UpdateAuthorizedCampos(IEnumerable<AuthorizedCampoDto> updatedCampos)
		{
			var campoManager = ServiceProvider.GetService<AuthorizedCampoManager>();
			campoManager.UpdateAuthorizedCampos(updatedCampos);
		}

		public void UpdateAuthorizedForms(IEnumerable<AuthorizedFormDto> updatesForms)
		{
			var formManager = ServiceProvider.GetService<AuthorizedFormManager>();
			formManager.UpdateAuthorizedForms(updatesForms);
		}

		public async Task InitializeFormGroupsByNamespaceAsync()
		{
			FormGroupHelper formGroupHelper = new FormGroupHelper(this);
			var formGroupsByNamespace = formGroupHelper.GetFormGroupsByNamespace();

			var formDetails = new FormDetailsDto
			{
				AppName = _appName,
				FromGroups = formGroupsByNamespace
			};

			var success = await RegisterFormGroups(formDetails);

			if (success)
			{
				Console.WriteLine("Form groups with UUIDs successfully sent to portal.");
			}
			else
			{
				Console.WriteLine("Failed to send form groups with UUIDs to portal.");
			}
		}

		public async Task<bool> RegisterFormGroups(FormDetailsDto formGroups)
		{
			try
			{
				// Prepare the form groups DTO
				var formGroupDtos = new
				{
					AppName = formGroups.AppName,
					FormData = formGroups.FromGroups.Select(f => new
					{
						Namespace = f.Key,
						Forms = f.Value.Forms // The list of FormDto
					}).ToList()
				};

				var jsonPayload = JsonSerializer.Serialize(formGroupDtos);
				var httpContent = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

				// The API endpoint
				var apiUrl = GetApiUrl("Auth/RegisterForms"); // Adjust the endpoint as necessary

				// Add the JWT token to the Authorization header
				using (var client = new HttpClient())
				{
					// Assuming _accessToken is your stored JWT token
					client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

					// Make the POST request
					var response = await client.PostAsync(apiUrl, httpContent);

					// Handle the response
					if (response.IsSuccessStatusCode)
					{
						return true;
					}
					else
					{
						var responseString = await response.Content.ReadAsStringAsync();
						var errorDetails = JsonSerializer.Deserialize<Dictionary<string, string>>(responseString);
						if (errorDetails != null && errorDetails.TryGetValue("message", out string errorMessage))
						{
							Logging.LogError("RegisterFormGroups", $"Failed to register forms: {errorMessage}");
						}
						else
						{
							Logging.LogError("RegisterFormGroups", "Failed to register forms. No detailed message was provided.");
						}
						return false;
					}
				}
			}
			catch (JsonException ex)
			{
				Logging.LogError("RegisterFormGroups", $"Could not parse JSON response: {ex.Message}");
			}
			catch (Exception ex)
			{
				Logging.LogError("RegisterFormGroups", $"An unhandled error occurred: {ex.Message}");
			}

			return false;
		}

		// Initializes the main application form if authentication is successful
		public void InitializeApp<TMainForm>(IServiceProvider serviceProvider) where TMainForm : Form
		{
			// Use the service provider to resolve and open the main application form
			var mainForm = serviceProvider.GetRequiredService<TMainForm>();

			if (AuthDesativado)
			{
				Application.Run(mainForm);
			}
			else
			{
				while (true)
				{
					// First, check for a general network connection
					if (!NetworkInterface.GetIsNetworkAvailable())
					{
						Logging.LogError("Internet Connection", "No network connection available. Retrying in 2 seconds...");
						Thread.Sleep(2000);
						continue; // Skip to the next iteration of the loop
					}

					// If a network is available, try to ping the server
					if (PingServer(serverToPing, timeoutMs))
					{
						break; // Exit the loop
					}
					else
					{
						Logging.LogError("Internet Connection", $"Network is available, but could not ping {serverToPing}. Retrying in 2 seconds...");
						Thread.Sleep(2000);
					}
				}

				bool tokenValid = RefreshAccessToken();

				if (tokenValid)
				{
					if (_claimManager != null && _claimManager.IsAdmin())
					{
						Task.Run(() => InitializeFormGroupsByNamespaceAsync());
					}

					Application.Run(mainForm);
				}
				else
				{
					// If session is invalid or expired, show login form here
					if (ProcessLogin())
					{
						Application.Run(mainForm);
					}
				}
			}
		}

		private bool ProcessLogin()
		{
			using (var loginForm = new AccountLogin(this))
			{
				var result = loginForm.ShowDialog();
				return result == DialogResult.OK;
			}
		}

		public async Task<bool> LoginAsync(string username, string password, bool keepAlive)
		{
			_keepSessionAlive = keepAlive;

			try
			{
				await AuthenticateWithUserCredentials(username, password);

				return IsTokenValid();
			}
			catch (AuthenticationException ex)
			{
				AuthEngineMessageBox.ShowError("Authentication Failure:\n" +
					ex.Message);
			}
			catch (Exception ex)
			{
				AuthEngineMessageBox.ShowError("Could not authenticate session:\n" +
					ex.Message);
			}

			return false;
		}

		public async Task<bool> LogoutAsync()
		{
			try
			{
				var logoutEndpoint = GetApiUrl("Auth/Logout");

				var hwid = HardwareIdHelper.GetCombinedHardwareId(); // Assuming you have this method

				// Create a TokenModel object to send to the server
				var tokenModel = new ClientTokenModelRefreshDto
				{
					AccessToken = _accessToken,
					RefreshToken = _refreshToken,
					RefreshTokenId = _refreshTokenId,
					Hwid = hwid
				};

				var jsonPayload = JsonSerializer.Serialize(tokenModel);
				var httpContent = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

				using (var client = new HttpClient())
				{
					var response = await client.PostAsync(logoutEndpoint, httpContent);

					if (response.IsSuccessStatusCode)
					{
						// Successfully logged out, now delete local tokens
						ClearTokens();
						return true;
					}
					else
					{
						var responseString = await response.Content.ReadAsStringAsync();
						var errorDetails = JsonSerializer.Deserialize<Dictionary<string, string>>(responseString);
						if (errorDetails != null && errorDetails.TryGetValue("message", out string errorMessage))
						{
							Logging.LogError("LogoutAsync", $"Logout failed: {errorMessage}");
						}
						else
						{
							Logging.LogError("LogoutAsync", "Logout failed. No detailed message was provided.");
						}
					}
				}
			}
			catch (JsonException ex)
			{
				Logging.LogError("LogoutAsync", $"Could not parse JSON response from the server..");
			}
			catch (Exception ex)
			{
				Logging.LogError("LogoutAsync", $"An unhandled error has occurred: " +
					$"\n{ex.Message}");
			}

			return false;
		}

		// Clear tokens from local storage and memory
		private void ClearTokens()
		{
			_accessToken = null;
			_refreshToken = null;
			_refreshTokenId = null;

			// Delete the tokens from storage
			DeleteToken("AccessToken");
			DeleteToken("RefreshToken");
			DeleteToken("RefreshTokenId");
		}

		// Method to delete a token file from local storage
		private void DeleteToken(string tokenName)
		{
			try
			{
				var obfuscatedName = ObfuscateTokenName(tokenName);
				var filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
					"FrutaDivinaAuthEngine", $"{obfuscatedName}.dat");

				if (File.Exists(filePath))
				{
					File.Delete(filePath);
				}
			}
			catch (Exception ex)
			{
				Logging.LogError("DeleteToken", $"Error deleting {tokenName}:\n{ex.Message}");
			}
		}

		private async Task AuthenticateWithUserCredentials(string username, string password)
		{
			try
			{
				var loginEndpoint = GetApiUrl("Auth/Login");
				var hwid = HardwareIdHelper.GetCombinedHardwareId(); // Assuming you have this method

				var loginPayload = new
				{
					email = username,
					password = password,
					hwid = hwid // Send HWID to the server
				};

				var jsonPayload = JsonSerializer.Serialize(loginPayload);
				var httpContent = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

				using (var client = new HttpClient())
				{
					var response = await client.PostAsync(loginEndpoint, httpContent);

					// Check if the response is successful and in JSON format
					if (response.IsSuccessStatusCode && response.Content.Headers.ContentType?.MediaType == "application/json")
					{
						var responseString = await response.Content.ReadAsStringAsync();
						var tokenResponse = JsonSerializer.Deserialize<TokenResponseDto>(responseString);

						if (tokenResponse != null)
						{
							UpdateAuthorizedForms(tokenResponse.FormAuthorizations);
							UpdateAuthorizedCampos(tokenResponse.CampoAuthorizations);

							_accessToken = tokenResponse.AccessToken;
							_refreshToken = tokenResponse.RefreshToken;
							_refreshTokenId = tokenResponse.RefreshTokenId;

							_claimManager = new ClaimManager(_accessToken);

							if (_keepSessionAlive)
							{
								SaveAccessToken(_accessToken);
								SaveRefreshToken(_refreshToken);
								SaveRefreshTokenId(_refreshTokenId);
							}
						}
						else
						{
							throw new AuthenticationException("Unable to parse server response.");
						}
					}
					else
					{
						var responseString = await response.Content.ReadAsStringAsync();

						// Check if the response is in JSON format when the status code indicates an error
						if (response.Content.Headers.ContentType?.MediaType == "application/json")
						{
							try
							{
								var errorDetails = JsonSerializer.Deserialize<Dictionary<string, string>>(responseString);
								if (errorDetails != null && errorDetails.TryGetValue("message", out string errorMessage))
								{
									throw new AuthenticationException($"{errorMessage}");
								}
								else
								{
									throw new AuthenticationException("No detailed message was provided.");
								}
							}
							catch (JsonException)
							{
								throw new AuthenticationException("Unable to parse error details.");
							}
						}
						else
						{
							throw new AuthenticationException("The server response was not in the expected format.");
						}
					}
				}
			}
			catch (Exception ex)
			{
				throw;
			}
		}

		// Loads the token securely from a file, validating the hardware ID
		private string LoadToken(string tokenName)
		{
			try
			{
				// Obfuscate the token name
				var obfuscatedName = ObfuscateTokenName(tokenName);
				var filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
					"FrutaDivinaAuthEngine",
					$"{obfuscatedName}.dat");

				if (File.Exists(filePath))
				{
					// Keep saving updated tokens to disk
					_keepSessionAlive = true;

					var encryptedData = File.ReadAllBytes(filePath);
					var decryptedData = DecryptData(encryptedData);

					// Split the data to retrieve the hashed part and the original token
					string[] parts = decryptedData.Split(':');
					if (parts.Length == 2)
					{
						string storedHwid = parts[0];
						string storedToken = parts[1];

						// Get the current hardware information
						string hwid = HardwareIdHelper.GetCombinedHardwareId();

						// Compare the stored hash with the recreated hash
						if (storedHwid == hwid)
						{
							return storedToken; // Return the original token if validation passes
						}
						else
						{
							Logging.LogError("LoadToken", $"{tokenName} validation failed. Hardware ID mismatch or tampering detected.");
						}
					}
				}
			}
			catch (Exception ex)
			{
				// Log the error instead of showing a message box
				Logging.LogError("LoadToken", $"Error loading {tokenName}: {ex.Message}");
			}

			return null;
		}

		// Saves the token securely to a file, including the hardware ID
		private void SaveToken(string token, string tokenName)
		{
			try
			{
				// Obfuscate the token name
				var obfuscatedName = ObfuscateTokenName(tokenName);
				var filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
					"FrutaDivinaAuthEngine",
					$"{obfuscatedName}.dat");

				if (!string.IsNullOrEmpty(filePath))
				{
					// Ensure the directory exists
					Directory.CreateDirectory(Path.GetDirectoryName(filePath));

					// If the file exists, remove the hidden attribute before overwriting
					if (File.Exists(filePath))
					{
						File.SetAttributes(filePath, FileAttributes.Normal);
					}

					// Get hardware information
					string hwid = HardwareIdHelper.GetCombinedHardwareId();

					// Combine the hashed data with the original token for validation
					string dataToSave = $"{hwid}:{token}";

					// Encrypt the combined data
					var encryptedData = EncryptData(dataToSave);
					File.WriteAllBytes(filePath, encryptedData);

					// Set file attribute back to hidden
					File.SetAttributes(filePath, FileAttributes.Hidden);
				}
			}
			catch (Exception ex)
			{
				// Log the error instead of showing a message box
				Logging.LogError("SaveToken", $"Error saving {tokenName}: {ex.Message}");
			}
		}

		// Method to obfuscate the token name using MD5 for a shorter, but still unique, output
		private string ObfuscateTokenName(string tokenName)
		{
			using (var md5 = MD5.Create())
			{
				byte[] hashBytes = md5.ComputeHash(Encoding.UTF8.GetBytes(tokenName));
				return BitConverter.ToString(hashBytes).Replace("-", "").Substring(0, 10); // Shorten to 10 characters
			}
		}

		// Method to get the current access token, validating and refreshing if necessary
		public async Task<string> GetAccessToken()
		{
			if (IsTokenValid())
			{
				return _accessToken;  // Return the valid token
			}

			// If token refresh fails, throw an exception or handle it (e.g., require re-login)
			throw new AuthenticationException("Failed to get a valid access token. Please log in again.");
		}

		private bool IsTokenValid()
		{
			if (string.IsNullOrEmpty(_accessToken))
			{
				return false;
			}

			// Validate the token and refresh if necessary
			if (ValidateTokenUsingCertificate(_accessToken))
			{
				return true;
			}

			return false;
		}

		private bool ValidateTokenUsingCertificate(string token)
		{
			try
			{
				var tokenHandler = new JwtSecurityTokenHandler();
				var validationParameters = new TokenValidationParameters
				{
					ValidateIssuerSigningKey = true,
					IssuerSigningKey = new RsaSecurityKey(_publicKey),
					ValidateIssuer = true,
					ValidateAudience = true,
					ValidIssuer = _authConfig.Issuer,
					ValidAudience = _authConfig.Audience,
					ValidateLifetime = true,
					ClockSkew = TimeSpan.Zero
				};

				// Validate the token
				tokenHandler.ValidateToken(token, validationParameters, out SecurityToken validatedToken);

				return true;
			}
			catch (SecurityTokenExpiredException)
			{
				return RefreshAccessToken();
			}
			catch (Exception ex)
			{
				// Token validation failed for other reasons
				// You may want to log the exception or handle it differently
				return false;
				//return RefreshAccessToken();
			}
		}

		private bool RefreshAccessToken_()
		{
			try
			{
				var refreshEndpoint = GetApiUrl("Auth/Refresh");
				var hwid = HardwareIdHelper.GetCombinedHardwareId(); // Assuming you have this method

				// Use the client-side model
				var refreshPayload = new ClientTokenModelRefreshDto
				{
					AccessToken = _accessToken, // Optionally pass the access token if needed by the API
					RefreshToken = _refreshToken,
					RefreshTokenId = _refreshTokenId,
					Hwid = hwid
				};

				var jsonPayload = JsonSerializer.Serialize(refreshPayload);
				var httpContent = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

				using (var client = new HttpClient())
				{
					var response = client.PostAsync(refreshEndpoint, httpContent).Result;

					if (response.IsSuccessStatusCode)
					{
						var responseString = response.Content.ReadAsStringAsync().Result;
						var tokenResponse = JsonSerializer.Deserialize<TokenResponseDto>(responseString);

						UpdateAuthorizedForms(tokenResponse.FormAuthorizations);
						UpdateAuthorizedCampos(tokenResponse.CampoAuthorizations);

						_accessToken = tokenResponse.AccessToken;
						_refreshToken = tokenResponse.RefreshToken;
						_refreshTokenId = tokenResponse.RefreshTokenId;

						_claimManager = new ClaimManager(_accessToken);

						if (_keepSessionAlive)
						{
							SaveAccessToken(_accessToken);
							SaveRefreshToken(_refreshToken);
							SaveRefreshTokenId(_refreshTokenId);
						}

						return true;
					}
					else
					{
						// Check if the response content type is JSON
						if (response.Content.Headers.ContentType?.MediaType == "application/json")
						{
							var responseString = response.Content.ReadAsStringAsync().Result;

							var errorDetails = JsonSerializer.Deserialize<Dictionary<string, string>>(responseString);
							if (errorDetails != null && errorDetails.TryGetValue("message", out string errorMessage))
							{
								Logging.LogError("RefreshAccessToken", $"Token refresh failed: {errorMessage}");
							}
							else
							{
								Logging.LogError("RefreshAccessToken", "An error occurred while refreshing the token. No detailed message was provided.");
							}
						}
						else
						{
							Logging.LogError("RefreshAccessToken", "An error occurred while refreshing the token. Server response is not in the expected format.");
						}

						return false;
					}
				}
			}
			catch (JsonException ex)
			{
				Logging.LogError("RefreshAccessToken", $"An error occurred parsing the response from the server.");
				return false;
			}
			catch (Exception ex)
			{
				Logging.LogError("RefreshAccessToken", $"An error occurred while refreshing the token: {ex.Message}");
				return false;
			}
		}

		private bool RefreshAccessToken()
		{
			var refreshEndpoint = GetApiUrl("Auth/Refresh");
			var hwid = HardwareIdHelper.GetCombinedHardwareId();

			using (var client = new HttpClient())
			{
				for (int attempt = 1; attempt <= _refreshRetries; attempt++)
				{
					try
					{
						var refreshPayload = new ClientTokenModelRefreshDto
						{
							AccessToken = _accessToken,
							RefreshToken = _refreshToken,
							RefreshTokenId = _refreshTokenId,
							Hwid = hwid
						};

						var jsonPayload = JsonSerializer.Serialize(refreshPayload);
						using var httpContent = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

						var response = client.PostAsync(refreshEndpoint, httpContent).Result;

						if (response.IsSuccessStatusCode)
						{
							var responseString = response.Content.ReadAsStringAsync().Result;

							TokenResponseDto tokenResponse = null;
							try
							{
								tokenResponse = JsonSerializer.Deserialize<TokenResponseDto>(responseString);
							}
							catch (JsonException jex)
							{
								Logging.LogError("RefreshAccessToken",
									$"Tentativa {attempt}/{_refreshRetries}: erro JSON: {jex.Message}");
								continue; // tentar de novo
							}

							// valida tokens
							if (tokenResponse == null ||
								string.IsNullOrWhiteSpace(tokenResponse.AccessToken) ||
								string.IsNullOrWhiteSpace(tokenResponse.RefreshToken) ||
								string.IsNullOrWhiteSpace(tokenResponse.RefreshTokenId))
							{
								Logging.LogError("RefreshAccessToken",
									$"Tentativa {attempt}/{_refreshRetries}: resposta inválida (tokens em branco/nulos).");
								continue; // tentar de novo
							}

							// atualização das permissões
							UpdateAuthorizedForms(tokenResponse.FormAuthorizations);
							UpdateAuthorizedCampos(tokenResponse.CampoAuthorizations);

							// guardar tokens
							_accessToken = tokenResponse.AccessToken;
							_refreshToken = tokenResponse.RefreshToken;
							_refreshTokenId = tokenResponse.RefreshTokenId;

							_claimManager = new ClaimManager(_accessToken);

							if (_keepSessionAlive)
							{
								SaveAccessToken(_accessToken);
								SaveRefreshToken(_refreshToken);
								SaveRefreshTokenId(_refreshTokenId);
							}

							return true; // sucesso
						}
						else
						{
							var responseString = response.Content.ReadAsStringAsync().Result;
							string apiMessage = null;

							if (response.Content.Headers.ContentType?.MediaType == "application/json" &&
								!string.IsNullOrWhiteSpace(responseString))
							{
								try
								{
									var err = JsonSerializer.Deserialize<Dictionary<string, string>>(responseString);
									if (err != null && err.TryGetValue("message", out var msg))
										apiMessage = msg;
								}
								catch { /* ignore */ }
							}

							Logging.LogError("RefreshAccessToken",
								$"Tentativa {attempt}/{_refreshRetries}: HTTP {(int)response.StatusCode}. {apiMessage ?? "Sem detalhes."}");
						}
					}
					catch (Exception ex)
					{
						Logging.LogError("RefreshAccessToken",
							$"Tentativa {attempt}/{_refreshRetries}: erro inesperado: {ex.Message}");
					}

					if (attempt < _refreshRetries)
						Thread.Sleep(_refreshRetryDelayMs); // delay síncrono
				}
			}

			return false; // falhou após todas as tentativas
		}

		public bool OpenForm<TForm>() where TForm : Form, new()
		{
			var formName = typeof(TForm).Name;
			var formGroup = typeof(TForm).GetCustomAttribute<FormGroupAttribute>()?.GroupName;

			if (AuthDesativado)
			{
				TForm form = new TForm();
				form.Show();
				return true;
			}

			if (IsTokenValid())
			{
				// Check if the user has full access (Admin role)
				if (_claimManager.IsAdmin() || _claimManager.HasTotalAccess())
				{
					TForm form = new TForm();
					form.Show();
					return true;
				}

				// Otherwise, check specific form authorization
				if (HasFormAuthorization(formName, formGroup))
				{
					TForm form = new TForm();
					form.Show();
					return true;
				}
				else
				{
					AuthEngineMessageBox.ShowError("You do not have permission to access this form.");
				}
			}
			else
			{
				AuthEngineMessageBox.ShowError("Your session has expired.");
			}

			return false;
		}

		// Define a new method to open form but passes this auth instance to the constructor of the form
		// So that the form has access to authentication methods
		public bool OpenFormWithAuth<TForm>() where TForm : Form
		{
			var formName = typeof(TForm).Name;
			var formGroup = typeof(TForm).GetCustomAttribute<FormGroupAttribute>()?.GroupName;

			if (AuthDesativado)
			{
				var form = (TForm)Activator.CreateInstance(typeof(TForm), this);
				form.Show();
				return true;
			}

			if (IsTokenValid())
			{
				// Check if the user has full access (Admin role)
				if (_claimManager.IsAdmin() || _claimManager.HasTotalAccess())
				{
					var form = (TForm)Activator.CreateInstance(typeof(TForm), this);
					if (form != null)
					{
						form.Show();
						return true;
					}
				}

				// Otherwise, check specific form authorization
				if (HasFormAuthorization(formName, formGroup))
				{
					var form = (TForm)Activator.CreateInstance(typeof(TForm), this);
					if (form != null)
					{
						form.Show();
						return true;
					}
				}
				else
				{
					AuthEngineMessageBox.ShowError("You do not have permission to access this form.");
				}
			}
			else
			{
				AuthEngineMessageBox.ShowError("Your session has expired.");
			}

			return false;
		}

		// Define an authorization block that only runs the provided code if the user is authorized
		public void AuthorizeAndExecuteForm(Type formType, Action action)
		{
			// Retrieve the form group dynamically based on the form type
			var formGroup = FormGroupHelper.GetFormGroup(formType);

			if (AuthDesativado)
			{
				action.Invoke();
				return;
			}

			if (IsTokenValid())
			{
				// Check if the user has full access (Admin role)
				if (_claimManager.IsAdmin() || _claimManager.HasTotalAccess())
				{
					// User is authorized, execute the action
					action.Invoke();
				}

				// Check if the user has permission to access the form
				if (HasFormAuthorization(formType.Name, formGroup))
				{
					// User is authorized, execute the action
					action.Invoke();
				}
				else
				{
					AuthEngineMessageBox.ShowError("You do not have permission to access this form.");
				}
			}
			else
			{
				AuthEngineMessageBox.ShowError("Your session has expired.");
			}
		}

		// Define an authorization block that only runs the provided code if the user is authorized for a specific group
		public void AuthorizeAndExecuteFormWithAuth(Type formType, Action action)
		{
			var formGroup = FormGroupHelper.GetFormGroup(formType);

			if (AuthDesativado)
			{
				var form = (Form)Activator.CreateInstance(formType, this);
				if (form != null)
				{
					action.Invoke();
				}
				return;
			}

			if (IsTokenValid())
			{
				// Check if the user has full access (Admin role)
				if (_claimManager.IsAdmin() || _claimManager.HasTotalAccess())
				{
					// User is authorized, execute the action
					action.Invoke();
				}

				if (HasFormAuthorization(formType.Name, formGroup))
				{
					var form = (Form)Activator.CreateInstance(formType, this);
					if (form != null)
					{
						action.Invoke();
					}
				}
				else
				{
					AuthEngineMessageBox.ShowError("You do not have permission to access this form.");
				}
			}
			else
			{
				AuthEngineMessageBox.ShowError("Your session has expired.");
			}
		}

		// Define an authorization block that only runs the provided code if the user is authorized for a specific group
		public void AuthorizeAndExecuteAction(string groupName, Action action)
		{
			if (AuthDesativado)
			{
				action.Invoke();
				return;
			}

			if (IsTokenValid())
			{
				// Check if the user has permission for the given group
				if (_claimManager.HasRole(groupName))
				{
					// User is authorized, execute the action
					action.Invoke();
				}
				else
				{
					AuthEngineMessageBox.ShowError("You do not have permission to perform this action.");
				}
			}
			else
			{
				AuthEngineMessageBox.ShowError("Your session has expired.");
			}
		}

		// Method to validate if the user has the authorization to open a specific form
		private bool HasFormAuthorization(string formName, string? formGroup)
		{
			// Check if the user is an admin
			if (_claimManager.IsAdmin() || _claimManager.HasTotalAccess())
			{
				return true;
			}

			var authFormManager = ServiceProvider.GetRequiredService<AuthorizedFormManager>();

			// Check if the user has the required form authorization
			var authorization = authFormManager.GetAuthorizedForms().FirstOrDefault(fa =>
					fa.FormName.Equals(formName, StringComparison.OrdinalIgnoreCase) &&
					fa.ApplicationName.Equals(_appName, StringComparison.OrdinalIgnoreCase));

			if (authorization != null)
			{
				return authorization.AcessoAutorizado;
			}

			// Check if the user has the role required to access the form
			if (!string.IsNullOrEmpty(formGroup))
			{
				if (_claimManager.HasRole(formGroup))
				{
					return true;
				}
				else
				{
					return false;
				}
			}

			return false;
		}

		private RSA LoadPublicKey()
		{
			try
			{
				var assembly = Assembly.GetExecutingAssembly();
				using (Stream stream = assembly.GetManifestResourceStream(_authConfig.PublicKeyResourceName))
				using (StreamReader reader = new StreamReader(stream))
				{
					string publicKeyPem = reader.ReadToEnd();
					RSA rsa = RSA.Create();
					rsa.ImportFromPem(publicKeyPem.ToCharArray());
					return rsa;
				}
			}
			catch (Exception ex)
			{
				AuthEngineMessageBox.ShowError($"Failed to load public key: {ex.Message}");
				throw new Exception("Public key could not be loaded.");
			}
		}

		private byte[] EncryptData(string data)
		{
			using (var aes = Aes.Create())
			{
				aes.Key = GetEncryptionKey();
				aes.GenerateIV();

				using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
				using (var ms = new MemoryStream())
				{
					ms.Write(aes.IV, 0, aes.IV.Length);
					using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
					using (var writer = new StreamWriter(cs))
					{
						writer.Write(data);
					}
					return ms.ToArray();
				}
			}
		}

		private string DecryptData(byte[] data)
		{
			using (var aes = Aes.Create())
			{
				aes.Key = GetEncryptionKey();
				var iv = new byte[aes.BlockSize / 8];
				Array.Copy(data, iv, iv.Length);
				aes.IV = iv;

				using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
				using (var ms = new MemoryStream(data, iv.Length, data.Length - iv.Length))
				using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
				using (var reader = new StreamReader(cs))
				{
					return reader.ReadToEnd();
				}
			}
		}

		private byte[] GetEncryptionKey()
		{
			// Placeholder: Derive an encryption key (use a secure method, e.g., hash from password/salt)
			return Encoding.UTF8.GetBytes("aabf5d15c6de87eee19bfaa296500367");
		}

		/// <summary>
		/// Pings a specified host to check for connectivity.
		/// </summary>
		/// <param name="hostNameOrAddress">The host name or IP address to ping.</param>
		/// <param name="timeout">The maximum time to wait for a reply, in milliseconds.</param>
		/// <returns>True if the ping was successful, otherwise false.</returns>
		public static bool PingServer(string hostNameOrAddress, int timeout)
		{
			try
			{
				using (Ping pingSender = new Ping())
				{
					PingReply reply = pingSender.Send(hostNameOrAddress, timeout);
					return (reply.Status == IPStatus.Success);
				}
			}
			catch (PingException)
			{
				// This catches exceptions like "No such host is known"
				return false;
			}
		}

		// Save access token securely
		private void SaveAccessToken(string token) => SaveToken(token, "AccessToken");

		// Load access token securely
		private string LoadAccessToken() => LoadToken("AccessToken");

		// Save refresh token securely
		private void SaveRefreshToken(string token) => SaveToken(token, "RefreshToken");

		// Load refresh token securely
		private string LoadRefreshToken() => LoadToken("RefreshToken");

		// Save refresh token securely
		private void SaveRefreshTokenId(string token) => SaveToken(token, "RefreshTokenId");

		// Load refresh token securely
		private string LoadRefreshTokenId() => LoadToken("RefreshTokenId");
	}
}