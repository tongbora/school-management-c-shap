using System;
using System.Collections.Generic;
using System.Text;
using System.Drawing.Drawing2D;
using SchoolManagement.Desktop.Design;


using SchoolManagement.Application.Students.DTOs;
using SchoolManagement.Application.Students.Interfaces;
using System.Drawing;
using System.Windows.Forms;

namespace SchoolManagement.Desktop.Controls.Students;

public sealed class StudentListControl : UserControl
{
    private readonly IStudentService _studentService;

    private readonly DataGridView dgvStudents = new();
    private readonly TextBox txtSearch = new();
    private readonly Button btnAdd = new();
    private readonly Button btnEdit = new();
    private readonly Button btnDeactivate = new();
    private readonly Button btnRefresh = new();
    private readonly Label lblStatus = new();

    private readonly Label[] summaryValues = { new(), new(), new() };
    private readonly Dictionary<string, Bitmap> avatars = new();
    private readonly Bitmap defaultAvatar = SchoolTheme.Icon("Teachers", SchoolTheme.Blue, 30);

    public StudentListControl(IStudentService studentService)
    {
        _studentService = studentService;

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 251);
        Font = new Font("Segoe UI", 10);

        BuildLayout();
        Disposer();


        Load += StudentListControl_Load;
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(24, 8, 24, 16),
            ColumnCount = 1, RowCount = 3, BackColor = SchoolTheme.Canvas
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var summaries = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0,0,0,12) };
        summaries.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        string[] titles = { "Displayed Students", "Active", "Inactive" };
        string[] icons = { "Students", "Complete", "Deactivate" };
        Color[] accents = { SchoolTheme.Blue, Color.FromArgb(22,163,74), Color.FromArgb(220,38,38) };
        Color[] backgrounds = { Color.FromArgb(231,240,255), Color.FromArgb(232,249,239), Color.FromArgb(255,235,239) };
        for (int i = 0; i < 3; i++)
        {
            summaries.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f/3));
            var card = new Panel { Dock = DockStyle.Fill, Margin = new Padding(i == 0 ? 0 : 6, 0, i == 2 ? 0 : 6, 0), Padding = new Padding(16,12,12,12), BackColor = backgrounds[i] };
            var iconHost = new Panel { Dock = DockStyle.Left, Width = 62, BackColor = backgrounds[i] };
            var circle = new PictureBox { Size = new Size(48,48), Location = new Point(0,10), BackColor = accents[i], SizeMode = PictureBoxSizeMode.CenterImage, Image = SchoolTheme.Icon(icons[i],Color.White,34) };
            SchoolTheme.Round(circle,24);
            circle.Disposed += (_,_) => circle.Image?.Dispose();
            iconHost.Controls.Add(circle);
            var title = new Label { Text = titles[i], Dock = DockStyle.Top, Height = 25, Font = new Font("Segoe UI",11,FontStyle.Bold), ForeColor = SchoolTheme.Ink, AutoEllipsis = true };
            var value = summaryValues[i];
            value.Text = "—"; value.Dock = DockStyle.Fill; value.Font = new Font("Segoe UI",23,FontStyle.Bold); value.ForeColor = SchoolTheme.Ink;
            var text = new Panel { Dock = DockStyle.Fill };
            text.Controls.Add(value); text.Controls.Add(title);
            card.Controls.Add(text); card.Controls.Add(iconHost);
            SchoolTheme.Round(card,12); summaries.Controls.Add(card,i,0);
        }

        var toolbar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0,0,0,12), BackColor = SchoolTheme.Canvas };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,420));
        var search = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0,4,8,4), BackColor = Color.White, Padding = new Padding(10,0,8,0) };
        SchoolTheme.Round(search,9);
        var searchIcon = new PictureBox { Dock = DockStyle.Left, Width = 28, SizeMode = PictureBoxSizeMode.CenterImage, Image = SchoolTheme.Icon("Search",SchoolTheme.Muted,21) };
        searchIcon.Disposed += (_,_) => searchIcon.Image?.Dispose();
        txtSearch.Font = new Font("Segoe UI",11);
        txtSearch.PlaceholderText = "Search code or name...";
        // Use layout rows instead of resize-time coordinates to keep the input centered.
        var inputHost = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = Color.White,
            ColumnCount = 1, RowCount = 3, Margin = Padding.Empty,
            Padding = new Padding(4, 0, 4, 0)
        };
        inputHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        inputHost.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        inputHost.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inputHost.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        txtSearch.BorderStyle = BorderStyle.None;
        txtSearch.BackColor = Color.White;
        txtSearch.AutoSize = true;
        txtSearch.Margin = Padding.Empty;
        txtSearch.Dock = DockStyle.Fill;
        inputHost.Controls.Add(txtSearch, 0, 1);
        searchIcon.Cursor = Cursors.IBeam;
        searchIcon.Click += (_, _) => txtSearch.Focus();
        search.Click += (_, _) => txtSearch.Focus();
        search.Controls.Add(inputHost); search.Controls.Add(searchIcon);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty, Padding = new Padding(0,4,0,0), BackColor = SchoolTheme.Canvas };
        ConfigureButton(btnAdd,"Add Student",120);
        ConfigureButton(btnEdit,"Edit",76);
        ConfigureButton(btnDeactivate,"Deactivate",116);
        ConfigureButton(btnRefresh,"Refresh",96);
        actions.Controls.AddRange(new Control[] {btnAdd,btnEdit,btnDeactivate,btnRefresh});
        toolbar.Controls.Add(search,0,0); toolbar.Controls.Add(actions,1,0);

        ConfigureGrid();
        var tableCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1), Margin = Padding.Empty };
        SchoolTheme.Round(tableCard,12);
        lblStatus.Text = "Ready"; lblStatus.Dock = DockStyle.Bottom; lblStatus.Height = 42;
        lblStatus.TextAlign = ContentAlignment.MiddleLeft; lblStatus.Padding = new Padding(14,0,0,0); lblStatus.ForeColor = SchoolTheme.Muted;
        tableCard.Controls.Add(dgvStudents); tableCard.Controls.Add(lblStatus);
        root.Controls.Add(summaries,0,0); root.Controls.Add(toolbar,0,1); root.Controls.Add(tableCard,0,2);
        Controls.Add(root);
        SchoolTheme.Apply(this);
        txtSearch.BorderStyle = BorderStyle.None; txtSearch.BackColor = Color.White;

        btnAdd.Click += BtnAdd_Click;
        btnEdit.Click += BtnEdit_Click;
        btnDeactivate.Click += BtnDeactivate_Click;
        btnRefresh.Click += async (_, _) => await LoadStudentsAsync();


        _searchTimer.Tick += async (_, _) =>
        {
            _searchTimer.Stop();
            await LoadStudentsAsync();
        };

        txtSearch.TextChanged += (_, _) =>
        {
            _searchTimer.Stop();
            _searchTimer.Start();
        };


        dgvStudents.CellDoubleClick += (_, _) =>
        {
            EditSelectedStudent();
        };
    }

    private static void ConfigureButton(
        Button button,
        string text,
        int width)
    {
        button.Text = text;
        button.Size = new Size(width, 40);
        button.Margin = new Padding(0, 0, 3, 0);
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = Color.FromArgb(37, 99, 235);
        button.ForeColor = Color.White;
        button.FlatAppearance.BorderSize = 0;
        button.Cursor = Cursors.Hand;
    }

    private void ConfigureGrid()
    {
        dgvStudents.Dock = DockStyle.Fill;
        dgvStudents.BackgroundColor = Color.White;
        dgvStudents.BorderStyle = BorderStyle.None;

        dgvStudents.AllowUserToAddRows = false;
        dgvStudents.AllowUserToDeleteRows = false;
        dgvStudents.ReadOnly = true;

        dgvStudents.MultiSelect = false;
        dgvStudents.SelectionMode =
            DataGridViewSelectionMode.FullRowSelect;

        dgvStudents.AutoGenerateColumns = false;
        dgvStudents.AutoSizeColumnsMode =
            DataGridViewAutoSizeColumnsMode.Fill;

        dgvStudents.RowHeadersVisible = false;
        dgvStudents.RowTemplate.Height = 35;

        dgvStudents.ColumnHeadersHeight = 42;
        dgvStudents.ColumnHeadersHeightSizeMode =
            DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

        dgvStudents.EnableHeadersVisualStyles = false;
        dgvStudents.ColumnHeadersDefaultCellStyle.BackColor =
            Color.FromArgb(30, 58, 95);
        dgvStudents.ColumnHeadersDefaultCellStyle.ForeColor =
            Color.White;

        AddColumn("Student Code", "StudentCode");
        dgvStudents.Columns["StudentCode"].FillWeight = 125;
        dgvStudents.Columns["StudentCode"].MinimumWidth = 180;
        dgvStudents.Columns["StudentCode"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
        dgvStudents.Columns["StudentCode"].Width = 180;
        dgvStudents.CellPainting += PaintStudentCode;
        AddColumn("Full Name", "FullName");
        AddColumn("Gender", "Gender");
        AddColumn("Date of Birth", "DateOfBirth");
        AddColumn("Phone", "Phone");
        AddColumn("Email", "Email");
        AddColumn("Status", "Status");
        dgvStudents.Columns["FullName"].FillWeight = 180;
        dgvStudents.Columns["Gender"].FillWeight = 75;
        dgvStudents.Columns["Status"].FillWeight = 75;
        dgvStudents.Columns["Email"].FillWeight = 105;
    }

    // Paint a small local photo or a neutral avatar without changing the bound code.
    private void PaintStudentCode(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics == null || e.CellStyle == null ||
            dgvStudents.Columns[e.ColumnIndex].Name != "StudentCode" || e.CellBounds.Width < 75) return;
        if (dgvStudents.Rows[e.RowIndex].DataBoundItem is not StudentDto student) return;
        e.Paint(e.CellBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
        const int size = 30;
        var rect = new Rectangle(e.CellBounds.X+8,e.CellBounds.Y+(e.CellBounds.Height-size)/2,size,size);
        Image avatar = defaultAvatar;
        if (!string.IsNullOrWhiteSpace(student.PhotoPath) && avatars.TryGetValue(student.PhotoPath, out var photo)) avatar = photo;
        var state = e.Graphics.Save();
        try
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = new GraphicsPath(); path.AddEllipse(rect);
            e.Graphics.SetClip(path, CombineMode.Intersect);
            using var bg = new SolidBrush(Color.FromArgb(225,238,255));
            e.Graphics.FillEllipse(bg,rect);
            e.Graphics.DrawImage(avatar,rect);
        }
        finally { e.Graphics.Restore(state); }
        var textBounds = new Rectangle(rect.Right+7,e.CellBounds.Y,Math.Max(1,e.CellBounds.Right-rect.Right-12),e.CellBounds.Height);
        TextRenderer.DrawText(e.Graphics,Convert.ToString(e.FormattedValue) ?? "",e.CellStyle.Font ?? dgvStudents.Font,textBounds,SchoolTheme.Ink,TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        e.Handled = true;
    }

    private void ClearAvatars()
    {
        foreach (var photo in avatars.Values) photo.Dispose();
        avatars.Clear();
    }

    private void LoadAvatars(IEnumerable<StudentDto> students)
    {
        ClearAvatars();
        foreach (var student in students)
        {
            var name = student.PhotoPath;
            if (string.IsNullOrWhiteSpace(name) || avatars.ContainsKey(name)) continue;
            try
            {
                using var image = StudentPhotoStorage.LoadPhoto(name);
                if (image == null) continue;
                int edge = Math.Min(image.Width,image.Height);
                var thumbnail = new Bitmap(30,30);
                using (var g = Graphics.FromImage(thumbnail))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(image,new Rectangle(0,0,30,30),new Rectangle((image.Width-edge)/2,(image.Height-edge)/2,edge,edge),GraphicsUnit.Pixel);
                }
                avatars.Add(name,thumbnail);
            }
            catch (Exception) { /* Missing or invalid local photo: use neutral avatar. */ }
        }
    }

    private void AddColumn(string header, string property)
    {
        dgvStudents.Columns.Add(
            new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                DataPropertyName = property,
                Name = property
            });
    }

    private async void StudentListControl_Load(
        object? sender, EventArgs e)
    {
        await LoadStudentsAsync();
    }


    private int _searchVersion = 0;

    private async Task LoadStudentsAsync()
    {
        int currentVersion = ++_searchVersion;
        string keyword = txtSearch.Text.Trim();

        lblStatus.Text = "Searching...";

        try
        {
            var students = await _studentService
                .GetStudentsAsync(keyword);

            if (IsDisposed || currentVersion != _searchVersion)
                return;

            var rows = students.ToList();
            LoadAvatars(rows);
            dgvStudents.DataSource = rows;
            summaryValues[0].Text = rows.Count.ToString("N0");
            summaryValues[1].Text = rows.Count(x => string.Equals(x.Status,"Active",StringComparison.OrdinalIgnoreCase)).ToString("N0");
            summaryValues[2].Text = rows.Count(x => string.Equals(x.Status,"Inactive",StringComparison.OrdinalIgnoreCase)).ToString("N0");

            lblStatus.Text =
                $"Total displayed students: {students.Count}";
        }
        catch (Exception)
        {
            if (!IsDisposed && currentVersion == _searchVersion)
            {
                lblStatus.Text = "Unable to load students.";
            }
        }
    }


    private StudentDto? GetSelectedStudent()
    {
        return dgvStudents.CurrentRow?.DataBoundItem
            as StudentDto;
    }

    private async void BtnAdd_Click(object? sender, EventArgs e)
    {
        using var form = new StudentEditForm(_studentService);

        SchoolManagement.Desktop.Design.SchoolTheme.Apply(form);

        if (form.ShowDialog(FindForm()) == DialogResult.OK)
            await LoadStudentsAsync();
    }

    private void BtnEdit_Click(object? sender, EventArgs e)
    {
        EditSelectedStudent();
    }

    private void EditSelectedStudent()
    {
        var selected = GetSelectedStudent();

        if (selected is null)
        {
            MessageBox.Show(
                "Please select a student.");
            return;
        }

        using var form = new StudentEditForm(
            _studentService,
            selected.StudentId);

        SchoolManagement.Desktop.Design.SchoolTheme.Apply(form);

        if (form.ShowDialog(FindForm()) == DialogResult.OK)
            _ = LoadStudentsAsync();
    }

    private async void BtnDeactivate_Click(
        object? sender,
        EventArgs e)
    {
        var selected = GetSelectedStudent();

        if (selected is null)
        {
            MessageBox.Show(
                "Please select a student.");
            return;
        }

        if (selected.Status == "Inactive")
        {
            MessageBox.Show(
                "This student is already inactive.");
            return;
        }

        var confirmation = MessageBox.Show(
            $"Deactivate student {selected.FullName}?",
            "Confirm Deactivation",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirmation != DialogResult.Yes)
            return;

        btnDeactivate.Enabled = false;

        try
        {
            await _studentService.DeactivateAsync(
                selected.StudentId);

            await LoadStudentsAsync();
        }
        catch (Exception)
        {
            MessageBox.Show(
                "Unable to deactivate the student.",
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            btnDeactivate.Enabled = true;
        }
    }


    private readonly System.Windows.Forms.Timer _searchTimer = new()
    {
        Interval = 300
    };


    private void Disposer()
    {
        Disposed += (_, _) =>
        {
            _searchTimer.Stop();
            _searchTimer.Dispose();
            ClearAvatars();
            defaultAvatar.Dispose();
        };
    }

}
