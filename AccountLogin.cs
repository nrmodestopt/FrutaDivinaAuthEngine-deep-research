using FrutaDivinaAuthEngine.IO;
using System.Diagnostics;
using System.Windows.Forms;

namespace FrutaDivinaAuthEngine
{
    public partial class AccountLogin : Form
    {
        private readonly AuthManager _authManager;

        public AccountLogin(AuthManager authManager)
        {
            InitializeComponent();

            _authManager = authManager;
        }

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            string username = tbUsername.Text.Trim();
            string password = tbPassword.Text.Trim();

            // Validate if the username or password fields are empty
            if (string.IsNullOrEmpty(username))
            {
                MessageBox.Show("Username cannot be empty.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                tbUsername.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Password cannot be empty.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                tbPassword.Focus();
                return;
            }

            // Validate if the username is a valid email
            if (!IsValidEmail(username))
            {
                MessageBox.Show("Please enter a valid email address.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                tbUsername.Focus();
                return;
            }

            // Disable the login button while the request is in progress
            btnLogin.Enabled = false;
            Cursor = Cursors.WaitCursor;

            try
            {
                // Use AuthManager to perform the login operation
                bool isAuthenticated = await _authManager.LoginAsync(username, password, cbKeepSession.Checked);

                if (isAuthenticated)
                {
                    // Save user e-mail address
                    SaveUserSettings();

                    // Authentication successful, close login form and return OK result
                    DialogResult = DialogResult.OK;
                    Close();
                }
            }
            catch (Exception ex)
            {
                // Handle any unexpected errors during the login process
                MessageBox.Show($"An error occurred while attempting to log in: {ex.Message}",
                                "Login Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Re-enable the login button and reset the cursor
                btnLogin.Enabled = true;
                Cursor = Cursors.Default;
            }
        }

        // Helper method to validate email format
        private bool IsValidEmail(string email)
        {
            try
            {
                var mailAddress = new System.Net.Mail.MailAddress(email);
                return mailAddress.Address == email;
            }
            catch
            {
                return false;
            }
        }

        private void AccountLogin_Load(object sender, EventArgs e)
        {
            LoadUserSettings();
        }

        private void LoadUserSettings()
        {
            // Define the INI file path
            string iniPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "FrutaDivinaAuthEngine", "settings.ini");

            var iniFile = new IniFile(iniPath);

            // Read the email from the INI file
            string savedEmail = iniFile.Read("Login", "Email");

            if (!string.IsNullOrEmpty(savedEmail))
            {
                tbUsername.Text = savedEmail;

                // Use BeginInvoke to focus on tbPassword after the form has loaded
                this.BeginInvoke((Action)(() => tbPassword.Focus()));
            }
        }

        private void SaveUserSettings()
        {
            // Define the INI file path
            string iniPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "FrutaDivinaAuthEngine", "settings.ini");

            var iniFile = new IniFile(iniPath);

            // Ensure the directory exists
            Directory.CreateDirectory(Path.GetDirectoryName(iniPath));

            // Save the email to the INI file
            iniFile.Write("Login", "Email", tbUsername.Text);
        }

        private void linkForgotPassword_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            // Change the color of the link text by setting LinkVisited
            // to true.
            linkForgotPassword.LinkVisited = true;
            //Call the Process.Start method to open the default browser
            //with a URL:
            ProcessStartInfo sInfo = new ProcessStartInfo("https://portal.frutadivina.pt/Identity/Account/ForgotPassword");
            sInfo.UseShellExecute = true;
            Process.Start(sInfo);
        }
    }
}
