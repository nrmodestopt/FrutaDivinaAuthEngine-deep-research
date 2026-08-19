namespace FrutaDivinaAuthEngine.GUI
{
	public static class AuthEngineMessageBox
    {
        private static string SystemIdentifier = "FrutaDivina AuthEngine"; // Identifier for the system

        public static DialogResult Show(string message, string caption = "Information", MessageBoxButtons buttons = MessageBoxButtons.OK, MessageBoxIcon icon = MessageBoxIcon.Information)
        {
            // Modify the message to include system identification details
            string fullMessage = $"{message}\n\n[{SystemIdentifier}]";

            return MessageBox.Show(fullMessage, caption, buttons, icon);
        }

        public static DialogResult ShowError(string message)
        {
            return Show(message, $"{SystemIdentifier} - Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static DialogResult ShowWarning(string message)
        {
            return Show(message, $"{SystemIdentifier} - Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static DialogResult ShowInfo(string message)
        {
            return Show(message, $"{SystemIdentifier} - Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
