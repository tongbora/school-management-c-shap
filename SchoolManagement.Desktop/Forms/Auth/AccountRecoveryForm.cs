using SchoolManagement.Application.Authentication.Interfaces;
using System.Drawing;
using System.Windows.Forms;

namespace SchoolManagement.Desktop.Forms.Auth;

internal sealed class AccountRecoveryForm : Form
{
    public AccountRecoveryForm(IAuthService auth, bool register)
    {
        Text = register ? "Register account" : "Forgot password";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(780, register ? 680 : 620);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.White;
        AuthVisuals.AddBrand(this, ClientSize.Height);
        Controls.Add(new Label { Text = Text, Location = new Point(330, 25), Size = new Size(420, 42), Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = AuthVisuals.Ink });
        Controls.Add(new Label { Text = register ? "New accounts require administrator approval." : "Use your saved recovery code. No email is sent.", Location = new Point(330, 72), Size = new Size(420, 45), ForeColor = AuthVisuals.Muted });
        int y = 125;
        TextBox Field(string title, int max, bool secret = false)
        {
            Controls.Add(new Label { Text = title, Location = new Point(330, y), AutoSize = true, ForeColor = AuthVisuals.Ink });
            var field = new TextBox { Location = new Point(342, y+30), Size = new Size(396, 30), MaxLength = max, UseSystemPasswordChar = secret };
            Controls.Add(field); AuthVisuals.StyleField(this, field, title); y += 80; return field;
        }
        var name = register ? Field("Full name", 150) : null;
        var username = Field("Username", 100);
        var email = register ? Field("Email", 150) : null;
        var code = register ? null : Field("Recovery code", 48, true);
        var password = Field("New password (12–128 characters)", 128, true);
        var confirm = Field("Confirm password", 128, true);
        var submit = new Button { Text = register ? "Register" : "Reset password", Location = new Point(330, y+4), Size = new Size(420, 44) };
        AuthVisuals.StyleButton(submit); Controls.Add(submit);
        var back = new LinkLabel { Text = "Back to login", Location = new Point(330, y+58), AutoSize = true, LinkColor = AuthVisuals.Blue };
        back.LinkClicked += (_, _) => Close(); Controls.Add(back);
        if (!register) Controls.Add(new Label { Text = "No recovery code? Contact your administrator.", Location = new Point(330, y+84), Size = new Size(420, 30), ForeColor = AuthVisuals.Muted });
        AcceptButton = submit;
        bool busy = false;
        FormClosing += (_, e) => { if (busy) e.Cancel = true; };
        submit.Click += async (_, _) =>
        {
            if (busy) return;
            if (password.Text != confirm.Text) { MessageBox.Show(this, "Passwords do not match."); return; }
            busy = true; submit.Enabled = false; back.Enabled = false;
            bool done = false;
            try
            {
                if (register)
                {
                    string recovery = await auth.RegisterAsync(name!.Text, username.Text, email!.Text, password.Text);
                    using var dialog = new Form { Text = "Save your one-time recovery code", StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(540, 170), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false };
                    dialog.Controls.Add(new Label { Text = "Registration submitted. Save this code securely before closing.\nYour administrator must activate your account and assign a role.", Location = new Point(16, 12), Size = new Size(510, 48) });
                    dialog.Controls.Add(new TextBox { Text = recovery, ReadOnly = true, Location = new Point(16, 70), Width = 505 });
                    var ok = new Button { Text = "I saved the code", Location = new Point(350, 110), Size = new Size(170, 35), DialogResult = DialogResult.OK }; dialog.Controls.Add(ok); dialog.AcceptButton = ok; dialog.ShowDialog(this);
                    done = true;
                }
                else if (await auth.ResetWithRecoveryCodeAsync(username.Text, code!.Text, password.Text))
                { MessageBox.Show(this, "Password reset. Your recovery code has been consumed. Contact your administrator for future recovery."); done = true; }
                else MessageBox.Show(this, "Unable to reset password. Check your recovery code or contact your administrator.");
            }
            catch (ArgumentException ex) { MessageBox.Show(this, ex.Message); }
            catch (Exception) { MessageBox.Show(this, "Unable to complete the request. Please contact your administrator."); }
            finally { busy = false; submit.Enabled = true; back.Enabled = true; password.Clear(); confirm.Clear(); }
            if (done) Close();
        };
    }
}
