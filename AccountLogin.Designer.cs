
using Timer = System.Windows.Forms.Timer;

namespace FrutaDivinaAuthEngine
{
    partial class AccountLogin
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AccountLogin));
            lblHeading = new Label();
            lblUsername = new Label();
            lblPassword = new Label();
            tbUsername = new TextBox();
            tbPassword = new TextBox();
            btnLogin = new Button();
            pictureBox1 = new PictureBox();
            cbKeepSession = new CheckBox();
            panel1 = new Panel();
            linkForgotPassword = new LinkLabel();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            panel1.SuspendLayout();
            SuspendLayout();
            // 
            // lblHeading
            // 
            lblHeading.BackColor = Color.AntiqueWhite;
            lblHeading.Font = new Font("Lucida Sans", 11.25F, FontStyle.Bold, GraphicsUnit.Point, 0);
            lblHeading.Location = new Point(0, 115);
            lblHeading.Name = "lblHeading";
            lblHeading.Size = new Size(304, 26);
            lblHeading.TabIndex = 0;
            lblHeading.Text = "Login to Your Portal Account";
            lblHeading.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblUsername
            // 
            lblUsername.AutoSize = true;
            lblUsername.Location = new Point(15, 29);
            lblUsername.Name = "lblUsername";
            lblUsername.Size = new Size(44, 15);
            lblUsername.TabIndex = 1;
            lblUsername.Text = "E-mail:";
            // 
            // lblPassword
            // 
            lblPassword.AutoSize = true;
            lblPassword.Location = new Point(15, 75);
            lblPassword.Name = "lblPassword";
            lblPassword.Size = new Size(60, 15);
            lblPassword.TabIndex = 2;
            lblPassword.Text = "Password:";
            // 
            // tbUsername
            // 
            tbUsername.Location = new Point(81, 26);
            tbUsername.Name = "tbUsername";
            tbUsername.Size = new Size(206, 23);
            tbUsername.TabIndex = 0;
            // 
            // tbPassword
            // 
            tbPassword.Location = new Point(81, 69);
            tbPassword.Name = "tbPassword";
            tbPassword.PasswordChar = '*';
            tbPassword.Size = new Size(206, 23);
            tbPassword.TabIndex = 1;
            // 
            // btnLogin
            // 
            btnLogin.BackColor = SystemColors.MenuHighlight;
            btnLogin.Cursor = Cursors.Hand;
            btnLogin.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, 0);
            btnLogin.ForeColor = SystemColors.ButtonHighlight;
            btnLogin.Location = new Point(15, 149);
            btnLogin.Name = "btnLogin";
            btnLogin.Size = new Size(272, 34);
            btnLogin.TabIndex = 3;
            btnLogin.Text = "LOGIN";
            btnLogin.UseVisualStyleBackColor = false;
            btnLogin.Click += btnLogin_Click;
            btnLogin.MouseEnter += BtnLogin_MouseEnter;
            btnLogin.MouseLeave += BtnLogin_MouseLeave;
            // 
            // pictureBox1
            // 
            pictureBox1.BackColor = Color.White;
            pictureBox1.Image = (Image)resources.GetObject("pictureBox1.Image");
            pictureBox1.Location = new Point(50, 12);
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(199, 82);
            pictureBox1.TabIndex = 49;
            pictureBox1.TabStop = false;
            // 
            // cbKeepSession
            // 
            cbKeepSession.AutoSize = true;
            cbKeepSession.Checked = true;
            cbKeepSession.CheckState = CheckState.Checked;
            cbKeepSession.Cursor = Cursors.Hand;
            cbKeepSession.Location = new Point(15, 112);
            cbKeepSession.Name = "cbKeepSession";
            cbKeepSession.Size = new Size(120, 19);
            cbKeepSession.TabIndex = 2;
            cbKeepSession.Text = "Keep session alive";
            cbKeepSession.UseVisualStyleBackColor = true;
            // 
            // panel1
            // 
            panel1.BackColor = Color.Azure;
            panel1.Controls.Add(linkForgotPassword);
            panel1.Controls.Add(lblUsername);
            panel1.Controls.Add(cbKeepSession);
            panel1.Controls.Add(btnLogin);
            panel1.Controls.Add(lblPassword);
            panel1.Controls.Add(tbUsername);
            panel1.Controls.Add(tbPassword);
            panel1.Location = new Point(-1, 143);
            panel1.Name = "panel1";
            panel1.Size = new Size(305, 189);
            panel1.TabIndex = 50;
            // 
            // linkForgotPassword
            // 
            linkForgotPassword.AutoSize = true;
            linkForgotPassword.Location = new Point(164, 112);
            linkForgotPassword.Name = "linkForgotPassword";
            linkForgotPassword.Size = new Size(127, 15);
            linkForgotPassword.TabIndex = 4;
            linkForgotPassword.TabStop = true;
            linkForgotPassword.Text = "Forgot your password?";
            linkForgotPassword.LinkClicked += linkForgotPassword_LinkClicked;
            // 
            // AccountLogin
            // 
            AcceptButton = btnLogin;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            ClientSize = new Size(302, 332);
            Controls.Add(panel1);
            Controls.Add(pictureBox1);
            Controls.Add(lblHeading);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            Icon = (Icon)resources.GetObject("$this.Icon");
            MaximizeBox = false;
            Name = "AccountLogin";
            Text = "Fruta Divina Lda - Login";
            Load += AccountLogin_Load;
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            panel1.ResumeLayout(false);
            panel1.PerformLayout();
            ResumeLayout(false);
        }

        private void BtnLogin_MouseEnter(object sender, EventArgs e)
        {
            int maxTimerTicks = 3;

            // Save the original color of the button if not already saved
            if (originalColor == Color.Empty)
            {
                originalColor = btnLogin.BackColor;
            }

            // Set up a timer for the animation effect
            animationTimer = new Timer();
            animationTimer.Interval = 20; // Interval in milliseconds for smooth animation
            animationTimer.Tick += (s, args) =>
            {
                // Gradually change the button's background color to a lighter color
                btnLogin.BackColor = ControlPaint.Light(btnLogin.BackColor, 0.2f);

                if(maxTimerTicks == 0)
                {
                    // Stop the timer if the desired color is reached
                    animationTimer.Stop();
                }

                maxTimerTicks--;
            };
            animationTimer.Start();
        }

        private void BtnLogin_MouseLeave(object sender, EventArgs e)
        {
            // Stop any ongoing animation
            animationTimer?.Stop();

            // Restore the button to its original color immediately
            btnLogin.BackColor = originalColor;
        }

        #endregion

        private Label lblHeading;
        private Label lblUsername;
        private Label lblPassword;
        private TextBox tbUsername;
        private TextBox tbPassword;
        private Button btnLogin;
        private PictureBox pictureBox1;
        private CheckBox cbKeepSession;
        private Panel panel1;
        private Timer animationTimer;
        private Color originalColor;
        private LinkLabel linkForgotPassword;
    }
}