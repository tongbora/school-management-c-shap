
using SchoolManagement.Application.Authentication.DTOs;
using SchoolManagement.Application.Authentication.Interfaces;
using System.Drawing;
using System.Windows.Forms;

namespace SchoolManagement.Desktop.Forms.Auth;

public sealed class LoginForm : Form
{
    private readonly IAuthService _authService;

    private readonly TextBox txtUsername = new();
    private readonly TextBox txtPassword = new();
    private readonly Label lblError = new();
    private readonly Button btnLogin = new();

    private bool _isSubmitting;

    public LoginResult? AuthenticatedUser { get; private set; }

    public LoginForm(IAuthService authService)
    {
        _authService = authService
            ?? throw new ArgumentNullException(nameof(authService));

        Text = "School Management - Login";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(780, 535);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.White;

        var title = new Label
        {
            Text = "Welcome back",
            Font = new Font("Segoe UI", 17F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 58, 95),
            Location = new Point(320, 35),
            Size = new Size(420, 50),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var usernameLabel = new Label
        {
            Text = "Username",
            Location = new Point(330, 125),
            AutoSize = true
        };

        txtUsername.Location = new Point(342, 158);
        txtUsername.Size = new Size(396, 30);
        txtUsername.MaxLength = 100;

        var passwordLabel = new Label
        {
            Text = "Password",
            Location = new Point(330, 220),
            AutoSize = true
        };

        txtPassword.Location = new Point(342, 253);
        txtPassword.Size = new Size(396, 30);
        txtPassword.UseSystemPasswordChar = true;

        var showPassword = new CheckBox
        {
            Text = "Show password",
            Location = new Point(330, 310),
            AutoSize = true
        };

        showPassword.CheckedChanged += (_, _) =>
        {
            txtPassword.UseSystemPasswordChar =
                !showPassword.Checked;
        };

        lblError.Location = new Point(330, 345);
        lblError.Size = new Size(420, 54);
        lblError.ForeColor = Color.Firebrick;

        btnLogin.Text = "Login";
        btnLogin.Location = new Point(330, 411);
        btnLogin.Size = new Size(420, 48);
        btnLogin.BackColor = Color.FromArgb(37, 99, 235);
        btnLogin.ForeColor = Color.White;
        btnLogin.FlatStyle = FlatStyle.Flat;
        btnLogin.FlatAppearance.BorderSize = 0;

        btnLogin.Click += BtnLogin_Click;

        Controls.AddRange(new Control[]
        {
            title,
            usernameLabel,
            txtUsername,
            passwordLabel,
            txtPassword,
            showPassword,
            lblError,
            btnLogin
        });

        Controls.Add(new Label { Text = "Sign in to access your school workspace.", Location = new Point(330, 88), Size = new Size(420, 25), ForeColor = AuthVisuals.Muted });
        usernameLabel.ForeColor = AuthVisuals.Ink;
        passwordLabel.ForeColor = AuthVisuals.Ink;
        showPassword.ForeColor = AuthVisuals.Muted;
        AuthVisuals.AddBrand(this, ClientSize.Height);
        AuthVisuals.StyleField(this, txtUsername, "Enter username");
        AuthVisuals.StyleField(this, txtPassword, "Enter password");
        AuthVisuals.StyleButton(btnLogin);
        var forgot = new LinkLabel { Text = "Forgot password?", Location = new Point(590, 310), AutoSize = true, LinkColor = AuthVisuals.Blue };
        var register = new LinkLabel { Text = "Don't have an account? Register", Location = new Point(420, 480), AutoSize = true, LinkColor = AuthVisuals.Blue };
        forgot.LinkClicked += (_, _) => { if (!_isSubmitting) { using var form = new AccountRecoveryForm(_authService, false); form.ShowDialog(this); } };
        register.LinkClicked += (_, _) => { if (!_isSubmitting) { using var form = new AccountRecoveryForm(_authService, true); form.ShowDialog(this); } };
        Controls.Add(forgot);
        Controls.Add(register);
        AcceptButton = btnLogin;
    }

    private async void BtnLogin_Click(object? sender, EventArgs e)
    {
        if (_isSubmitting)
            return;

        lblError.Text = "";

        string username = txtUsername.Text.Trim();
        string password = txtPassword.Text;

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            lblError.Text = "Enter username and password.";
            return;
        }

        _isSubmitting = true;
        btnLogin.Enabled = false;

        try
        {
            var request = new LoginRequest(username, password);

            var result = await _authService.LoginAsync(request);

            if (!result.IsSuccess)
            {
                lblError.Text =
                    result.ErrorMessage ?? "Login failed.";
                return;
            }

            AuthenticatedUser = result;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception)
        {
            lblError.Text =
                "Unable to sign in. Please try again.";
        }
        finally
        {
            txtPassword.Clear();
            _isSubmitting = false;
            btnLogin.Enabled = true;
        }
    }
}
