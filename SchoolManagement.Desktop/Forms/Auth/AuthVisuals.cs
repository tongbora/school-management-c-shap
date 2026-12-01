using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SchoolManagement.Desktop.Forms.Auth;

internal static class AuthVisuals
{
    internal static readonly Color Navy = Color.FromArgb(16, 44, 73);
    internal static readonly Color Blue = Color.FromArgb(37, 99, 235);
    internal static readonly Color Ink = Color.FromArgb(24, 43, 70);
    internal static readonly Color Muted = Color.FromArgb(87, 105, 129);

    internal static void AddBrand(Form form, int height)
    {
        var panel = new Panel { Location = new Point(0, 0), Size = new Size(280, height), BackColor = Navy, TabStop = false };
        panel.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var background = new LinearGradientBrush(panel.ClientRectangle, Navy, Color.FromArgb(22, 68, 115), 65f);
            e.Graphics.FillRectangle(background, panel.ClientRectangle);
            using var circle = new SolidBrush(Color.FromArgb(35, 255, 255, 255));
            e.Graphics.FillEllipse(circle, 25, 45, 230, 230);
            e.Graphics.FillEllipse(circle, -95, height - 170, 250, 250);
            using var pen = new Pen(Color.FromArgb(248, 211, 124), 3f) { LineJoin = LineJoin.Round };
            e.Graphics.DrawLines(pen, new Point[] { new(100, 100), new(120, 94), new(140, 104), new(160, 94), new(180, 100), new(180, 147), new(160, 141), new(140, 151), new(120, 141), new(100, 147), new(100, 100) });
            e.Graphics.DrawLine(pen, 140, 104, 140, 151);
        };
        panel.Controls.Add(new Label { Text = "SCHOOL\nMANAGEMENT", Location = new Point(20, 178), Size = new Size(240, 76), Font = new Font("Segoe UI", 20F, FontStyle.Bold), ForeColor = Color.White, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleCenter });
        panel.Controls.Add(new Label { Text = "Manage your school with confidence.", Location = new Point(28, 262), Size = new Size(224, 65), Font = new Font("Segoe UI", 11F), ForeColor = Color.FromArgb(202, 220, 241), BackColor = Color.Transparent, TextAlign = ContentAlignment.TopCenter });
        form.Controls.Add(panel);
        panel.SendToBack();
    }

    internal static void StyleField(Form form, TextBox field, string placeholder)
    {
        field.BorderStyle = BorderStyle.None;
        field.BackColor = Color.FromArgb(245, 248, 253);
        field.ForeColor = Ink;
        field.Font = new Font("Segoe UI", 12F);
        field.PlaceholderText = placeholder;
        var bounds = new Rectangle(field.Left - 12, field.Top - 8, field.Width + 24, field.Height + 16);
        var surround = new Panel { Bounds = bounds, BackColor = field.BackColor, TabStop = false };
        surround.Paint += (_, e) => { using var pen = new Pen(field.Focused ? Blue : Color.FromArgb(211, 222, 237)); e.Graphics.DrawRectangle(pen, 0, 0, surround.Width - 1, surround.Height - 1); };
        field.Enter += (_, _) => surround.Invalidate();
        field.Leave += (_, _) => surround.Invalidate();
        form.Controls.Add(surround);
        surround.SendToBack();
        field.BringToFront();
    }

    internal static void StyleButton(Button button)
    {
        button.BackColor = Blue;
        button.ForeColor = Color.White;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(29, 78, 216);
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(30, 64, 175);
        button.Cursor = Cursors.Hand;
        button.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        button.UseVisualStyleBackColor = false;
    }
}
