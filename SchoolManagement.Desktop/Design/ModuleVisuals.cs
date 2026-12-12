using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SchoolManagement.Desktop.Design;

// Scoped to the seven management modules. No service or data mutations.
internal static class ModuleVisuals
{
    internal static string Subtitle(string key) => key switch
    {
        "Enrollments" => "Manage student enrollments and status",
        "Teachers" => "Manage teacher information and records",
        "Academics" => "Manage classes, subjects and academic information",
        "Attendance" => "Record and manage student attendance",
        "Examinations" => "Manage examinations, scores and student results",
        "Student Results" => "Calculate examination averages, GPA and ranking",
        "Teacher Accounts" => "Link teacher profiles to login accounts",
        "Finance" => "Manage fees, payments and financial records",
        _ => "Manage system users, roles and access permissions"
    };

    internal static Control Host(Control content)
    {
        var host = new Panel { Dock = DockStyle.Fill, BackColor = SchoolTheme.Canvas, Padding = new Padding(24, 8, 24, 16) };
        host.Controls.Add(content);
        return host;
    }

    internal static void Refine(Control root)
    {
        // Snapshot first: search fields are reparented without replacing the original controls.
        var children = root.Controls.Cast<Control>().ToArray();
        foreach (var child in children) Refine(child);
        if (root is FlowLayoutPanel flow && flow.Controls.OfType<Button>().Any())
            Toolbar(flow);
        else if (root is DataGridView grid)
        {
            grid.BackgroundColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(232, 239, 250);
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.RowTemplate.Height = Math.Max(44, grid.RowTemplate.Height);
            grid.BorderStyle = BorderStyle.None;
            grid.DefaultCellStyle.Padding = new Padding(8, 0, 6, 0);
            if (grid.ColumnHeadersHeightSizeMode != DataGridViewColumnHeadersHeightSizeMode.AutoSize)
                grid.ColumnHeadersHeight = Math.Max(46, grid.ColumnHeadersHeight);
        }
        else if (root is TabControl tabs)
        {
            tabs.Padding = new Point(16, 8);
            // Draw after the shared theme's handler; keep native selection and keyboard behavior.
            tabs.DrawItem += (_, e) =>
            {
                if (e.Index < 0 || e.Index >= tabs.TabCount) return;
                bool selected = e.Index == tabs.SelectedIndex;
                var rect = Rectangle.Inflate(e.Bounds, -2, -2);
                if (rect.Width < 8 || rect.Height < 8) return;
                using var background = new SolidBrush(SchoolTheme.Canvas);
                e.Graphics.FillRectangle(background, e.Bounds);
                using var path = Rounded(rect, 8);
                using var brush = new SolidBrush(selected ? SchoolTheme.Blue : Color.FromArgb(235, 241, 250));
                var old = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillPath(brush, path);
                e.Graphics.SmoothingMode = old;
                TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, tabs.Font, rect,
                    selected ? Color.White : SchoolTheme.Navy,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                if ((e.State & DrawItemState.Focus) != 0) e.DrawFocusRectangle();
            };
        }
    }

    private static GraphicsPath Rounded(Rectangle r, int radius)
    {
        int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right-d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right-d, r.Bottom-d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom-d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static void Toolbar(FlowLayoutPanel flow)
    {
        // Restrict to horizontal listing/filter bars; leave dialog/action footers alone.
        if (flow.FlowDirection != FlowDirection.LeftToRight ||
            !flow.Controls.Cast<Control>().Any(c => c is TextBox or ComboBox or DateTimePicker)) return;
        flow.SuspendLayout();
        flow.BackColor = Color.White;
        flow.Padding = new Padding(6, 4, 6, 4);
        flow.WrapContents = false;
        flow.AutoScroll = true;
        if (flow.Parent is TableLayoutPanel table)
        {
            int row = table.GetRow(flow);
            if (row >= 0 && row < table.RowStyles.Count && table.RowStyles[row].SizeType == SizeType.Absolute)
                table.RowStyles[row].Height = Math.Max(76, table.RowStyles[row].Height);
        }
        var buttons = flow.Controls.OfType<Button>().ToArray();
        foreach (var button in buttons)
        {
            button.Height = 40;
            button.Margin = new Padding(3, 3, 3, 3);
            void Style()
            {
                if (button.IsDisposed) return;
                bool danger = new[] { "Deactivate", "Withdraw", "Delete", "Remove", "Reset Password", "Disable" }
                    .Any(x => button.Text.TrimStart().StartsWith(x, StringComparison.OrdinalIgnoreCase));
                button.BackColor = danger ? Color.FromArgb(220, 38, 38) : SchoolTheme.Blue;
                button.ForeColor = Color.White;
                button.FlatAppearance.MouseOverBackColor = danger ? Color.FromArgb(185, 28, 28) : Color.FromArgb(29, 78, 216);
                // Reserve room for the existing icon, if any, and the complete current caption.
                int width = TextRenderer.MeasureText(button.Text, button.Font).Width + (button.Image == null ? 22 : 42);
                button.Width = Math.Max(button.Width, width);
            }
            Style();
            button.TextChanged += (_, _) => Style();
        }
        foreach (var filter in flow.Controls.Cast<Control>().Where(c => c is ComboBox or DateTimePicker))
            filter.Margin = new Padding(5, 9, 5, 3);
        var search = flow.Controls.OfType<TextBox>().FirstOrDefault(x => !x.Multiline && !string.IsNullOrWhiteSpace(x.PlaceholderText));
        if (search != null)
        {
            int index = flow.Controls.GetChildIndex(search);
            var shell = new Panel { Width = Math.Max(240, search.Width), Height = 40, Margin = new Padding(3, 3, 6, 3), BackColor = Color.FromArgb(239, 244, 251), Padding = new Padding(8, 0, 8, 0), TabStop = false };
            var icon = new PictureBox { Dock = DockStyle.Left, Width = 26, SizeMode = PictureBoxSizeMode.CenterImage, Image = SchoolTheme.Icon("Search", SchoolTheme.Muted, 20), TabStop = false };
            icon.Disposed += (_, _) => icon.Image?.Dispose();
            var input = new Panel { Dock = DockStyle.Fill, BackColor = shell.BackColor };
            flow.Controls.Remove(search);
            input.Controls.Add(search);
            search.Dock = DockStyle.None;
            search.BorderStyle = BorderStyle.None;
            search.BackColor = shell.BackColor;
            search.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            void Align() => search.SetBounds(3, Math.Max(0, (input.ClientSize.Height-search.Height)/2), Math.Max(1, input.ClientSize.Width-6), search.Height);
            input.Resize += (_, _) => Align();
            shell.Controls.Add(input); shell.Controls.Add(icon);
            shell.TabIndex = search.TabIndex;
            flow.Controls.Add(shell); flow.Controls.SetChildIndex(shell, index);
            // ControlAdded may apply the shared theme; restore borderless search styling.
            search.BorderStyle = BorderStyle.None; search.BackColor = shell.BackColor;
            SchoolTheme.Round(shell, 8);
            void Fit()
            {
                if (shell.IsDisposed) return;
                int other = flow.Controls.Cast<Control>().Where(c => c != shell).Sum(c => c.Width+c.Margin.Horizontal);
                shell.Width = Math.Max(220, Math.Min(560, flow.ClientSize.Width-flow.Padding.Horizontal-other-shell.Margin.Horizontal-8));
                Align();
            }
            flow.SizeChanged += (_, _) => Fit(); Fit();
        }
        SchoolTheme.Round(flow, 8);
        flow.ResumeLayout(true);
    }

    internal static Control ListSummary(DataGridView grid, string entity, string key)
    {
        string field = key == "Teachers" ? "Gender" : "Status";
        var categories = key == "Teachers" ? new[] { "Male", "Female" } : new[] { "Active", "Completed", "Withdrawn" };
        var cards = SummaryCards(new[] { "Displayed " + entity }.Concat(categories).ToArray(), out var values);
        void Refresh()
        {
            if (cards.IsDisposed || grid.IsDisposed || grid.DataSource == null) return;
            var column = grid.Columns.Cast<DataGridViewColumn>().FirstOrDefault(c => string.Equals(c.DataPropertyName, field, StringComparison.OrdinalIgnoreCase));
            var rows = grid.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow && r.Visible).ToArray();
            values[0].Text = rows.Length.ToString("N0");
            for (int i = 0; i < categories.Length; i++)
                values[i+1].Text = column == null ? "—" : rows.Count(r => string.Equals(Convert.ToString(r.Cells[column.Index].Value), categories[i], StringComparison.OrdinalIgnoreCase)).ToString("N0");
        }
        grid.DataBindingComplete += (_, _) => Refresh();
        cards.HandleCreated += (_, _) => Refresh();
        return cards;
    }

    internal static Control SummaryCards(string[] titles, out Label[] values)
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = titles.Length, RowCount = 1, Margin = new Padding(0,0,0,10), BackColor = SchoolTheme.Canvas };
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        values = new Label[titles.Length];
        for (int i = 0; i < titles.Length; i++)
        {
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f/titles.Length));
            string title = titles[i];
            var (accent, bg, glyph) = title switch
            {
                "Active" or "Present" or "Paid" => (Color.FromArgb(16,135,78), Color.FromArgb(231,249,239), "Complete"),
                "Absent" or "Withdrawn" or "Outstanding" => (Color.FromArgb(201,42,57), Color.FromArgb(255,235,239), "Deactivate"),
                "Completed" or "Excused" => (Color.FromArgb(115,64,204), Color.FromArgb(239,234,255), "Complete"),
                "Female" => (Color.FromArgb(190,38,111), Color.FromArgb(253,235,244), "Teachers"),
                "Late" => (Color.FromArgb(180,94,18), Color.FromArgb(255,241,220), "Attendance"),
                "Assigned fees" => (SchoolTheme.Blue, Color.FromArgb(231,240,255), "Finance"),
                "Male" => (SchoolTheme.Blue, Color.FromArgb(231,240,255), "Teachers"),
                _ => (SchoolTheme.Blue, Color.FromArgb(231,240,255), "Students")
            };
            var card = new Panel { Dock = DockStyle.Fill, BackColor = bg, Margin = new Padding(i==0?0:5,0,i==titles.Length-1?0:5,0), Padding = new Padding(12, 9, 10, 9) };
            var mark = new PictureBox { Dock = DockStyle.Left, Width = 46, SizeMode = PictureBoxSizeMode.CenterImage, Image = CircleIcon(glyph, accent) };
            mark.Disposed += (_, _) => mark.Image?.Dispose();
            var text = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8,0,0,0), BackColor = bg };
            var name = new Label { Dock = DockStyle.Top, Height = 24, Text = title, ForeColor = SchoolTheme.Ink, Font = new Font("Segoe UI", 10, FontStyle.Bold), AutoEllipsis = true };
            var value = new Label { Dock = DockStyle.Fill, Text = "—", Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = accent, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            values[i] = value;
            text.Controls.Add(value); text.Controls.Add(name);
            card.Controls.Add(text); card.Controls.Add(mark);
            SchoolTheme.Round(card, 12);
            row.Controls.Add(card,i,0);
        }
        return row;
    }

    private static Bitmap CircleIcon(string key, Color accent)
    {
        var image = new Bitmap(42,42);
        using var g = Graphics.FromImage(image);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(accent);
        g.FillEllipse(brush, 1, 1, 40, 40);
        using var icon = SchoolTheme.Icon(key, Color.White, 25);
        g.DrawImageUnscaled(icon, 8, 8);
        return image;
    }
}
