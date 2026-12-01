using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.CompilerServices;

namespace SchoolManagement.Desktop.Design;

internal static class SchoolTheme
{
    internal static readonly Color Navy = Color.FromArgb(16,44,73);
    internal static readonly Color Blue = Color.FromArgb(37,99,235);
    internal static readonly Color Ink = Color.FromArgb(22,39,66);
    internal static readonly Color Muted = Color.FromArgb(91,110,135);
    internal static readonly Color Canvas = Color.FromArgb(243,246,252);
    private static readonly ConditionalWeakTable<Control, object> Styled = new();
    private static readonly Dictionary<string, string> Glyphs = new()
    {
        ["Add"] = "\uE710", ["Edit"] = "\uE70F", ["Refresh"] = "\uE72C", ["Deactivate"] = "\uE711", ["Transfer"] = "\uE8AB", ["Complete"] = "\uE73E", ["Withdraw"] = "\uE711", ["Search"] = "\uE721", ["Save"] = "\uE74E", ["Cancel"] = "\uE711", ["Dashboard"] = "\uE80F", ["Students"] = "\uE716", ["Enrollments"] = "\uE73A",
        ["Teachers"] = "\uE77B", ["Academics"] = "\uE82D", ["Attendance"] = "\uE787",
        ["Examinations"] = "\uE8A5", ["Finance"] = "\uE8C7", ["Users & Permissions"] = "\uE72E"
    };
    internal static Bitmap Icon(string key, Color color, int size = 22)
    {
        var bitmap = new Bitmap(size, size);
        using var graphics = Graphics.FromImage(bitmap);
        using var font = new Font("Segoe MDL2 Assets", size * .76f, FontStyle.Regular, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(color);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        graphics.DrawString(Glyphs.TryGetValue(key, out var glyph) ? glyph : "\uE8A5", font, brush, new RectangleF(0,0,size,size), format);
        return bitmap;
    }
    internal static void Round(Control control, int radius = 12)
    {
        void Update()
        {
            if (control.Width < 2 || control.Height < 2) return;
            int d = Math.Min(radius * 2, Math.Min(control.Width, control.Height));
            using var path = new GraphicsPath();
            path.AddArc(0,0,d,d,180,90);
            path.AddArc(control.Width-d,0,d,d,270,90);
            path.AddArc(control.Width-d,control.Height-d,d,d,0,90);
            path.AddArc(0,control.Height-d,d,d,90,90);
            path.CloseFigure();
            var previous = control.Region;
            control.Region = new Region(path);
            previous?.Dispose();
        }
        control.SizeChanged += (_,_) => Update();
        Update();
    }
    // Presentation only: preserve binding, event handlers, accessibility, and layout sizes.
    internal static void Apply(Control control)
    {
        if (Styled.TryGetValue(control, out _)) return;
        Styled.Add(control, new object());
        if (control is DataGridView grid)
        {
            grid.BackgroundColor = Color.White;
            grid.GridColor = Color.FromArgb(229,235,244);
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 10);
            grid.DefaultCellStyle.ForeColor = Ink;
            grid.DefaultCellStyle.Padding = new Padding(8, 0, 6, 0);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 6, 0);
            grid.RowTemplate.Height = Math.Max(42, grid.RowTemplate.Height);
            grid.DefaultCellStyle.BackColor = Color.White;
            if (grid.ColumnHeadersHeightSizeMode != DataGridViewColumnHeadersHeightSizeMode.AutoSize)
                grid.ColumnHeadersHeight = Math.Max(46, grid.ColumnHeadersHeight);
            grid.CellPainting += PaintStatus;
            grid.Margin = new Padding(0, 5, 0, 0);
            grid.DataBindingComplete += (_, _) => {
                if (grid.IsDisposed || grid.AutoSizeRowsMode != DataGridViewAutoSizeRowsMode.None) return;
                foreach (DataGridViewRow row in grid.Rows)
                    if (!row.IsNewRow && row.Height < 44) row.Height = 44;
            };
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(232,239,249);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Navy;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(219,232,250);
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Navy;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219,232,250);
            grid.DefaultCellStyle.SelectionForeColor = Ink;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(247,250,255);
            // Do not change column types, sorting, editability or row selection.
        }
        else if (control is Button button)
        {
            // Preserve explicit destructive colors and primary/secondary distinction.
            bool danger = button.Text.StartsWith("Deactivate", StringComparison.OrdinalIgnoreCase) || button.Text.StartsWith("Withdraw", StringComparison.OrdinalIgnoreCase) || button.Text.StartsWith("Delete", StringComparison.OrdinalIgnoreCase) || button.ForeColor == Color.White && button.BackColor.R > 130 && button.BackColor.G < 110;
            bool primary = button.ForeColor.ToArgb() == Color.White.ToArgb() && !danger;
            button.UseVisualStyleBackColor = false;
            if (danger) { button.BackColor = Color.FromArgb(220,38,38); button.ForeColor = Color.White; }
            button.FlatStyle = FlatStyle.Flat;
            if (!danger) { button.BackColor = primary ? Blue : Color.FromArgb(235,241,250); button.ForeColor = primary ? Color.White : Navy; }
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = danger ? Color.FromArgb(185,28,28) : primary ? Color.FromArgb(29,78,216) : Color.FromArgb(216,229,249);
            button.Cursor = Cursors.Hand;
            Round(button, 8);
            string key = button.Text.Trim().Split(' ')[0];
            if (key is "Enroll" or "Create" or "New") key = "Add";
            if (button.Image == null && Glyphs.ContainsKey(key) && button.Width >= 74)
            {
                button.Image = Icon(key, button.ForeColor, 16);
                button.ImageAlign = ContentAlignment.MiddleLeft;
                button.TextImageRelation = TextImageRelation.ImageBeforeText;
                button.Disposed += (_, _) => button.Image?.Dispose();
            }
        }
        else if (control is TextBoxBase input)
        {
            input.BorderStyle = BorderStyle.FixedSingle;
            input.ForeColor = Ink;
            if (!input.ReadOnly) input.BackColor = Color.FromArgb(249,251,255);
        }
        else if (control is ComboBox combo) combo.FlatStyle = FlatStyle.Flat;
        else if (control is TabControl tabs)
        {
            tabs.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            tabs.Padding = new Point(16, 8);
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.DrawItem += (_, e) =>
            {
                if (e.Index < 0 || e.Index >= tabs.TabCount) return;
                bool selected = tabs.SelectedIndex == e.Index;
                using var bg = new SolidBrush(selected ? Blue : Color.FromArgb(235,241,250));
                e.Graphics.FillRectangle(bg, e.Bounds);
                TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, tabs.Font, e.Bounds,
                    selected ? Color.White : Navy, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            tabs.SelectedIndexChanged += (_, _) => tabs.Invalidate();
        }
        else if (control is FlowLayoutPanel flow && flow.Controls.OfType<Button>().Any() && flow.Controls.OfType<TextBox>().Any())
        {
            flow.BackColor = Color.White;
            Round(flow, 8);
        }
        else if (control is TabPage) control.BackColor = Color.White;
        else if (control is UserControl) control.BackColor = Canvas;
        foreach (Control child in control.Controls) Apply(child);
        control.ControlAdded += (_,e) => { if (e.Control is not null) Apply(e.Control); };
    }
    private static void PaintStatus(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (sender is not DataGridView grid || e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics == null || e.CellStyle == null) return;
        var col = grid.Columns[e.ColumnIndex];
        if (!grid.Rows[e.RowIndex].Cells[e.ColumnIndex].ReadOnly || col is not DataGridViewTextBoxColumn) return;
        var name = col.DataPropertyName + " " + col.HeaderText;
        if (!name.Contains("Status", StringComparison.OrdinalIgnoreCase) && !name.Contains("Gender", StringComparison.OrdinalIgnoreCase)) return;
        string value = Convert.ToString(e.FormattedValue) ?? "";
        Color ink, bg;
        switch (value.ToLowerInvariant())
        {
            case "active": case "paid": case "present": case "completed":
                ink = Color.FromArgb(16,110,65); bg = Color.FromArgb(220,248,232); break;
            case "inactive": case "overdue": case "absent": case "withdrawn":
                ink = Color.FromArgb(175,40,49); bg = Color.FromArgb(255,230,232); break;
            case "male":
                ink = Color.FromArgb(29,78,216); bg = Color.FromArgb(225,238,255); break;
            case "female":
                ink = Color.FromArgb(157,45,105); bg = Color.FromArgb(252,231,243); break;
            case "pending": case "partial": case "late": case "unpaid": case "scheduled":
                ink = Color.FromArgb(155,85,12); bg = Color.FromArgb(255,239,210); break;
            default: return;
        }
        int w = Math.Min(e.CellBounds.Width - 12, TextRenderer.MeasureText(value, e.CellStyle.Font ?? grid.Font).Width + 24);
        if (w < 24 || e.CellBounds.Height < 28) return;
        e.Paint(e.CellBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
        var rect = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + (e.CellBounds.Height - 26)/2, w, 26);
        using var path = new GraphicsPath();
        int d = Math.Min(26,w);
        path.AddArc(rect.X,rect.Y,d,26,90,180);
        path.AddArc(rect.Right-d,rect.Y,d,26,270,180); path.CloseFigure();
        using var brush = new SolidBrush(bg);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.FillPath(brush,path);
        TextRenderer.DrawText(e.Graphics,value,e.CellStyle.Font ?? grid.Font,rect,ink,TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        e.Handled = true;
    }
}
