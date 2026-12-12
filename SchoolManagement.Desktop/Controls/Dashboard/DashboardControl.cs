
using SchoolManagement.Application.Dashboard.Interfaces;
using SchoolManagement.Application.Enrollments.Interfaces;
using System.Drawing;
using System.Reflection;
using System.Drawing.Drawing2D;
using SchoolManagement.Desktop.Design;
using System.Windows.Forms;

namespace SchoolManagement.Desktop.Controls.Dashboard;

public sealed class DashboardControl : UserControl
{
    private readonly IDashboardService _dashboardService;
    private readonly IEnrollmentService? _enrollmentService;
    private readonly Panel enrollmentChart = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    private readonly DateOnly firstMonth = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
    private int[]? monthlyCounts;
    private string chartMessage = "Loading enrollment history...";

    private readonly Label lblStudents = new();
    private readonly Label lblTeachers = new();
    private readonly Label lblClasses = new();
    private readonly Label lblEnrollments = new();

    private readonly Label lblStatus = new();

    public DashboardControl(
        IDashboardService dashboardService, (string Title, string Icon, Action Open)[]? shortcuts = null, IEnrollmentService? enrollmentService = null)
    {
        _dashboardService = dashboardService;
        _enrollmentService = enrollmentService;

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(245, 247, 251);

        BuildLayout(shortcuts ?? Array.Empty<(string Title, string Icon, Action Open)>());

        Load += DashboardControl_Load;
    }

    private void BuildLayout((string Title, string Icon, Action Open)[] shortcuts)
    {
        BackColor = SchoolTheme.Canvas;
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = SchoolTheme.Canvas };
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, Height = 680, Padding = new Padding(20, 8, 20, 12), ColumnCount = 4, RowCount = 4 };
        for (int i = 0; i < 4; i++) layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 205));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 108));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        var banner = new Panel { Dock = DockStyle.Fill, Margin = new Padding(6), BackColor = SchoolTheme.Navy };
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SchoolManagement.SchoolBanner"))
        {
            if (stream != null)
            {
                using var source = Image.FromStream(stream);
                banner.BackgroundImage = new Bitmap(source);
            }
        }
        // Draw a proportional crop, never stretch the school photograph.
        var photo = banner.BackgroundImage;
        banner.BackgroundImage = null;
        banner.Disposed += (_, _) => photo?.Dispose();
        banner.Paint += (_, e) =>
        {
            if (photo == null || banner.Width <= 0 || banner.Height <= 0) return;
            float scale = Math.Max((float)banner.Width / photo.Width, (float)banner.Height / photo.Height);
            float w = photo.Width * scale, h = photo.Height * scale;
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(photo, (banner.Width-w)/2, (banner.Height-h)*0.35f, w, h);
        };
        banner.Resize += (_, _) => banner.Invalidate();
        SchoolTheme.Round(banner, 14);
        layout.Controls.Add(banner, 0, 0); layout.SetColumnSpan(banner, 4);
        layout.Controls.Add(CreateStatCard("Total Students", "Students", lblStudents, Color.FromArgb(226,240,255), SchoolTheme.Blue),0,1);
        layout.Controls.Add(CreateStatCard("Total Teachers", "Teachers", lblTeachers, Color.FromArgb(225,248,236), Color.FromArgb(15,135,77)),1,1);
        layout.Controls.Add(CreateStatCard("Total Classes", "Academics", lblClasses, Color.FromArgb(237,232,255), Color.FromArgb(109,60,215)),2,1);
        layout.Controls.Add(CreateStatCard("Total Enrollments", "Enrollments", lblEnrollments, Color.FromArgb(255,239,225), Color.FromArgb(203,83,16)),3,1);
        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 61));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39));
        var overview = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(6), Padding = new Padding(16) };
        SchoolTheme.Round(overview);
        var overviewTitle = new Label { Text = "Enrollments Overview", Dock = DockStyle.Top, Height = 32, ForeColor = SchoolTheme.Ink, Font = new Font("Segoe UI",13,FontStyle.Bold) };
        var period = new Label { Text = "New enrollment records · Last 6 months", Dock = DockStyle.Top, Height = 24, ForeColor = SchoolTheme.Muted, Font = new Font("Segoe UI",9) };
        enrollmentChart.Paint += PaintEnrollmentChart;
        enrollmentChart.Resize += (_, _) => enrollmentChart.Invalidate();
        overview.Controls.Add(enrollmentChart); overview.Controls.Add(period); overview.Controls.Add(overviewTitle);
        bottom.Controls.Add(overview, 0, 0);
        var quick = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(6), Padding = new Padding(14) };
        SchoolTheme.Round(quick);
        var quickTitle = new Label { Text = "Quick Actions", Dock = DockStyle.Top, Height = 34, Font = new Font("Segoe UI",13,FontStyle.Bold), ForeColor = SchoolTheme.Ink };
        var tiles = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        for (int i=0;i<2;i++) { tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50)); tiles.RowStyles.Add(new RowStyle(SizeType.Percent,50)); }
        var colors = new[] { Color.FromArgb(3,112,222), Color.FromArgb(22,145,68), Color.FromArgb(124,76,219), Color.FromArgb(230,113,12) };
        int index=0;
        foreach(var shortcut in shortcuts.Take(4))
        {
            var color = colors[index];
            var button = new Button { Text=shortcut.Title, Dock=DockStyle.Fill, Margin=new Padding(5), FlatStyle=FlatStyle.Flat, BackColor=color, ForeColor=Color.White, Font=new Font("Segoe UI",10,FontStyle.Bold), TextImageRelation=TextImageRelation.ImageAboveText, Image=SchoolTheme.Icon(shortcut.Icon,Color.White,30), Cursor=Cursors.Hand, UseVisualStyleBackColor=false };
            button.FlatAppearance.BorderSize=0;
            button.FlatAppearance.MouseOverBackColor=ControlPaint.Dark(color,0.12f);
            button.Click += (_,_) => shortcut.Open();
            button.Disposed += (_,_) => button.Image?.Dispose();
            SchoolTheme.Round(button,10);
            tiles.Controls.Add(button,index%2,index/2); index++;
        }
        quick.Controls.Add(tiles); quick.Controls.Add(quickTitle);
        bottom.Controls.Add(quick,1,0);
        layout.Controls.Add(bottom,0,2); layout.SetColumnSpan(bottom,4);
        lblStatus.Text="Loading dashboard..."; lblStatus.Dock=DockStyle.Fill; lblStatus.ForeColor=SchoolTheme.Muted; lblStatus.Padding=new Padding(8,0,0,0);
        layout.Controls.Add(lblStatus,0,3); layout.SetColumnSpan(lblStatus,4);
        scroll.Controls.Add(layout); Controls.Add(scroll);
        void ResizeLayout() => layout.Height = Math.Max(630, scroll.ClientSize.Height);
        scroll.Resize += (_,_) => ResizeLayout(); ResizeLayout();
    }

    private void PaintEnrollmentChart(object? sender, PaintEventArgs e)
    {
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var font=new Font("Segoe UI",9);
        using var ink=new SolidBrush(SchoolTheme.Muted);
        if (monthlyCounts == null)
        {
            TextRenderer.DrawText(g, chartMessage, font, enrollmentChart.ClientRectangle, SchoolTheme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }
        int width=enrollmentChart.ClientSize.Width, height=enrollmentChart.ClientSize.Height;
        if(width<160 || height<90) return;
        float left=42, top=18, bottom=height-30, right=width-12;
        int max=Math.Max(1,monthlyCounts.Max());
        int step=Math.Max(1,(int)Math.Ceiling(max/4.0));
        double ceiling=4.0*step;
        using var gridPen=new Pen(Color.FromArgb(229,235,244));
        for(int i=0;i<=4;i++)
        {
            float y=bottom-(bottom-top)*i/4f;
            g.DrawLine(gridPen,left,y,right,y);
            g.DrawString((i*step).ToString(),font,ink,2,y-7);
        }
        float slot=(right-left)/6;
        for(int i=0;i<6;i++)
        {
            float h=(float)((bottom-top)*monthlyCounts[i]/ceiling), w=Math.Min(48,slot*0.52f), x=left+slot*(i+0.5f)-w/2;
            if(h>0)
            {
                var rect=new RectangleF(x,bottom-h,w,h);
                using var fill=new LinearGradientBrush(rect,Color.FromArgb(66,153,255),SchoolTheme.Blue,LinearGradientMode.Vertical);
                g.FillRectangle(fill,rect);
            }
            var value=monthlyCounts[i].ToString();
            TextRenderer.DrawText(g,value,font,new Rectangle((int)(left+i*slot),(int)(bottom-h-18),(int)slot,18),SchoolTheme.Ink,TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g,firstMonth.AddMonths(i).ToString("MMM yy"),font,new Rectangle((int)(left+i*slot),(int)bottom+5,(int)slot,22),SchoolTheme.Muted,TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private static Panel CreateStatCard(string title,string icon,Label valueLabel,Color background,Color accent)
    {
        var card=new Panel { Dock=DockStyle.Fill, Margin=new Padding(6), Padding=new Padding(10), BackColor=background };
        var picture=new PictureBox { Dock=DockStyle.Left, Width=48, SizeMode=PictureBoxSizeMode.CenterImage, Image=SchoolTheme.Icon(icon,accent,40) };
        picture.Disposed += (_,_) => picture.Image?.Dispose();
        var text=new Panel { Dock=DockStyle.Fill, Padding=new Padding(6,0,0,0) };
        var titleLabel=new Label { Text=title,Dock=DockStyle.Top,Height=28,Font=new Font("Segoe UI",10,FontStyle.Bold),ForeColor=SchoolTheme.Ink,AutoEllipsis=true };
        valueLabel.Text="—"; valueLabel.Dock=DockStyle.Fill; valueLabel.Font=new Font("Segoe UI",25,FontStyle.Bold); valueLabel.ForeColor=SchoolTheme.Ink; valueLabel.TextAlign=ContentAlignment.MiddleLeft;
        text.Controls.Add(valueLabel); text.Controls.Add(titleLabel);
        card.Controls.Add(text); card.Controls.Add(picture);
        SchoolTheme.Round(card,12); return card;
    }

    private async void DashboardControl_Load(
        object? sender,
        EventArgs e)
    {
        try
        {
            var summary =
                await _dashboardService.GetSummaryAsync();

            if (IsDisposed)
                return;

            lblStudents.Text =
                summary.TotalStudents.ToString("N0");

            lblTeachers.Text =
                summary.TotalTeachers.ToString("N0");

            lblClasses.Text =
                summary.TotalClasses.ToString("N0");

            lblEnrollments.Text =
                summary.TotalEnrollments.ToString("N0");

            lblStatus.Text = "Dashboard loaded successfully.";
        }
        catch (Exception)
        {
            if (!IsDisposed) lblStatus.Text = "Unable to load dashboard statistics.";
        }
        if (IsDisposed) return;
        try
        {
            if (_enrollmentService == null)
                chartMessage = "Enrollment history is unavailable.";
            else
            {
                var records = await _enrollmentService.GetAllAsync();
                if (IsDisposed) return;
                monthlyCounts = Enumerable.Range(0,6).Select(i => records.Count(r => r.EnrollmentDate >= firstMonth.AddMonths(i) && r.EnrollmentDate < firstMonth.AddMonths(i+1))).ToArray();
            }
        }
        catch (Exception) { chartMessage = "Unable to load enrollment history."; }
        if (!IsDisposed) enrollmentChart.Invalidate();
    }
    internal SchoolManagement.Desktop.Reporting.ReportToolbar.Report ExportSummary() => new("Dashboard summary",new[]{"Metric","Value"},new object?[][]{new object?[]{"Students",lblStudents.Text},new object?[]{"Teachers",lblTeachers.Text},new object?[]{"Classes",lblClasses.Text},new object?[]{"Enrollments",lblEnrollments.Text}});
}
