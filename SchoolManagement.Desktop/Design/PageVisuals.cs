using System.Drawing.Drawing2D;
using System.Reflection;

namespace SchoolManagement.Desktop.Design;

internal static class PageVisuals
{
    internal static Panel Banner(string title, string subtitle, string icon)
    {
        var panel = new Panel { BackColor = SchoolTheme.Navy, Padding = new Padding(20, 12, 20, 12) };
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SchoolManagement.SchoolBanner");
        if (stream != null)
        {
            using var image = Image.FromStream(stream);
            panel.BackgroundImage = new Bitmap(image);
            panel.BackgroundImageLayout = ImageLayout.Stretch;
            panel.Disposed += (_, _) => panel.BackgroundImage?.Dispose();
        }
        var titleLabel = new Label { Text = title, ForeColor = Color.White, BackColor = Color.Transparent, Font = new Font("Segoe UI", 20, FontStyle.Bold), AutoEllipsis = true, Dock = DockStyle.Top, Height = 43 };
        var description = new Label { Text = subtitle, ForeColor = Color.White, BackColor = Color.Transparent, Font = new Font("Segoe UI", 10), Dock = DockStyle.Fill, AutoEllipsis = true };
        var text = new Panel { Dock = DockStyle.Left, Width = 460, BackColor = Color.Transparent };
        text.Controls.Add(description); text.Controls.Add(titleLabel);
        var symbol = new PictureBox { Dock = DockStyle.Left, Width = 65, BackColor = Color.Transparent, SizeMode = PictureBoxSizeMode.CenterImage, Image = SchoolTheme.Icon(icon, Color.White, 42) };
        symbol.Disposed += (_, _) => symbol.Image?.Dispose();
        panel.Controls.Add(text); panel.Controls.Add(symbol);
        SchoolTheme.Round(panel, 14);
        return panel;
    }

    internal static Control ModulePage(Control content, string title, string key)
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(20, 16, 20, 12), BackColor = SchoolTheme.Canvas };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        string subtitle = key switch {
            "Students" => "Manage student information and records",
            "Enrollments" => "Manage student enrollments and class assignments",
            "Teachers" => "Manage teacher information and records",
            "Academics" => "Manage academic years, classes and subjects",
            "Attendance" => "Record and review student attendance",
            "Examinations" => "Manage examinations and grades",
            "Finance" => "Manage fees and payments",
            _ => "Manage users and access permissions"
        };
        var banner = new Panel { BackColor = SchoolTheme.Canvas, Padding = new Padding(8, 0, 8, 0) };
        var mark = new PictureBox { Dock = DockStyle.Left, Width = 56, SizeMode = PictureBoxSizeMode.CenterImage, Image = SchoolTheme.Icon(key, SchoolTheme.Blue, 34) };
        mark.Disposed += (_, _) => mark.Image?.Dispose();
        var description = new Label { Text = subtitle, Dock = DockStyle.Fill, ForeColor = SchoolTheme.Muted, Font = new Font("Segoe UI", 11), TextAlign = ContentAlignment.MiddleLeft };
        banner.Controls.Add(description); banner.Controls.Add(mark);
        banner.Dock = DockStyle.Fill; banner.Margin = new Padding(0,0,0,12);
        root.Controls.Add(banner,0,0);
        content.Dock = DockStyle.Fill; content.Margin = Padding.Empty;
        root.Controls.Add(content,0,1);
        return root;
    }

    // Summaries reflect the current list, not unfiltered database totals.
    internal static Control ListSummary(DataGridView grid, string entity, string icon)
    {
        string field = icon == "Teachers" ? "Gender" : "Status";
        string[] categories = icon switch
        {
            "Teachers" => new[] { "Male", "Female" },
            "Enrollments" => new[] { "Active", "Completed", "Withdrawn" },
            _ => new[] { "Active", "Inactive" }
        };
        var titles = new[] { "Displayed " + entity }.Concat(categories).ToArray();
        var cards = SummaryCards(titles, out var values);
        void Refresh()
        {
            if (cards.IsDisposed || grid.IsDisposed || grid.DataSource == null) return;
            var column = grid.Columns.Cast<DataGridViewColumn>().FirstOrDefault(c => string.Equals(c.DataPropertyName, field, StringComparison.OrdinalIgnoreCase));
            var visible = grid.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow && r.Visible).ToArray();
            values[0].Text = visible.Length.ToString("N0");
            for (int i = 0; i < categories.Length; i++)
                values[i+1].Text = column == null ? "—" : visible.Count(r => string.Equals(Convert.ToString(r.Cells[column.Index].Value), categories[i], StringComparison.OrdinalIgnoreCase)).ToString("N0");
        }
        grid.DataBindingComplete += (_, _) => Refresh();
        cards.HandleCreated += (_, _) => Refresh();
        return cards;
    }

    internal static Control SummaryCards(string[] titles, out Label[] values)
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = titles.Length, RowCount = 1, Margin = new Padding(0,0,0,8), BackColor = SchoolTheme.Canvas };
        values = new Label[titles.Length];
        var accents = new[] { SchoolTheme.Blue, Color.FromArgb(16,135,78), Color.FromArgb(180,48,66), Color.FromArgb(116,68,200), Color.FromArgb(190,100,24) };
        var backgrounds = new[] { Color.FromArgb(226,240,255), Color.FromArgb(225,248,236), Color.FromArgb(255,232,235), Color.FromArgb(237,232,255), Color.FromArgb(255,239,225) };
        for (int i = 0; i < titles.Length; i++)
        {
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / titles.Length));
            int colorIndex = titles[i] is "Withdrawn" or "Inactive" or "Absent" or "Outstanding" ? 2 : titles[i] is "Completed" or "Excused" ? 3 : i % accents.Length;
            var card = new Panel { Dock = DockStyle.Fill, Margin = new Padding(i == 0 ? 0 : 6,0,i == titles.Length-1 ? 0 : 6,0), BackColor = backgrounds[colorIndex], Padding = new Padding(14,8,14,8) };
            var label = new Label { Text = titles[i], Dock = DockStyle.Top, Height = 23, ForeColor = SchoolTheme.Ink, Font = new Font("Segoe UI",10,FontStyle.Bold), AutoEllipsis = true };
            var value = new Label { Text = "—", Dock = DockStyle.Fill, ForeColor = accents[colorIndex], Font = new Font("Segoe UI",19,FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            values[i] = value;
            var picture = new PictureBox { Dock = DockStyle.Right, Width = 34, SizeMode = PictureBoxSizeMode.CenterImage, Image = SchoolTheme.Icon(i == 0 ? "Students" : colorIndex == 2 ? "Deactivate" : "Complete", accents[colorIndex], 28) };
            picture.Disposed += (_,_) => picture.Image?.Dispose();
            card.Controls.Add(value); card.Controls.Add(picture); card.Controls.Add(label); SchoolTheme.Round(card,12);
            row.Controls.Add(card,i,0);
        }
        return row;
    }
}
