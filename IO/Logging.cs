namespace FrutaDivinaAuthEngine.IO
{
	public class Logging
	{
		public static void LogError(string appContext, string message)
		{
			var logFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FrutaDivinaAuthEngine", "error_log.txt");

			try
			{
				string logMessage = $"{Environment.NewLine}" +
					$"{DateTime.Now} [{appContext}]:" +
					$"{Environment.NewLine}" +
					$"{message}" +
					$"{Environment.NewLine}";

				File.AppendAllText(logFilePath, logMessage);
			}
			catch (Exception ex)
			{
				// Log to alternative locations if needed
			}
		}
	}
}
