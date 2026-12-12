using SchoolManagement.Infrastructure.Services;
using SchoolManagement.Desktop.Reporting;
using SchoolManagement.Desktop.Security;

using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SchoolManagement.Desktop.Design;

// =========================================
// Application service interfaces
// =========================================

using SchoolManagement.Application.Academics.Interfaces;
using SchoolManagement.Application.Attendance.Interfaces;
using SchoolManagement.Application.Dashboard.Interfaces;
using SchoolManagement.Application.Enrollments.Interfaces;
using SchoolManagement.Application.Examinations.Interfaces;
using SchoolManagement.Application.Finance.Interfaces;
using SchoolManagement.Application.Interfaces;
using SchoolManagement.Application.Students.Interfaces;
using SchoolManagement.Application.Teachers.Interfaces;

// =========================================
// Desktop controls
// =========================================

using SchoolManagement.Desktop.Controls.Academics;
using SchoolManagement.Desktop.Controls.Attendance;
using SchoolManagement.Desktop.Controls.Dashboard;
using SchoolManagement.Desktop.Controls.Enrollments;
using SchoolManagement.Desktop.Controls.Examinations;
using SchoolManagement.Desktop.Controls.Finance;
using SchoolManagement.Desktop.Controls.Administration;
using SchoolManagement.Desktop.Controls.Students;
using SchoolManagement.Desktop.Controls.Teachers;

namespace SchoolManagement.Desktop;

public partial class MainForm : Form
{
    // =========================================
    // Application services
    // =========================================

    private readonly CurrentSchoolUser _session;
    private readonly AcademicReportingService _academicReporting;
    private readonly IDashboardService _dashboardService;
    private readonly IStudentService _studentService;
    private readonly IEnrollmentService _enrollmentService;
    private readonly ITeacherService _teacherService;

    private readonly IAcademicYearService _academicYearService;
    private readonly IDepartmentService _departmentService;
    private readonly ISubjectService _subjectService;
    private readonly IRoomService _roomService;
    private readonly IClassService _classService;
    private readonly IClassSubjectService _classSubjectService;

    private readonly IAttendanceService _attendanceService;
    private readonly IExamService _examService;
    private readonly IGradeService _gradeService;
    private readonly IFinanceService _financeService;
    private readonly IUserAdministrationService _userAdministrationService;

    // =========================================
    // Main layout controls
    // =========================================

    private readonly Panel sidebar = new();
    private readonly Panel header = new();
    private readonly Panel contentPanel = new();

    private readonly Label pageTitle = new();
    private readonly Label profileLabel = new();
    private readonly Label sidebarProfile = new();
    private readonly Label dashboardSubtitle = new();
    private readonly Dictionary<string, Button> navigationButtons = new();

    public bool LogoutRequested { get; private set; }

    private void RequestLogout()
    {
        if (MessageBox.Show(this,
                "Are you sure you want to log out of the system?",
                "Confirm Logout", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
            != DialogResult.Yes)
            return;

        LogoutRequested = true;
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel)
            LogoutRequested = false;
    }

    public void SetDisplayName(string? name)
    {
        profileLabel.Text = string.IsNullOrWhiteSpace(name) ? "Signed in" : name;
        sidebarProfile.Text = profileLabel.Text + "\nSigned in";
    }

    private void SelectMenu(string title)
    {
        foreach (var item in navigationButtons)
            item.Value.BackColor = item.Key == title ? SchoolTheme.Blue : SchoolTheme.Navy;
    }

    // =========================================
    // Constructor
    // =========================================

    public MainForm(
        IDashboardService dashboardService,
        IStudentService studentService,
        IEnrollmentService enrollmentService,
        ITeacherService teacherService,
        IAcademicYearService academicYearService,
        IDepartmentService departmentService,
        ISubjectService subjectService,
        IRoomService roomService,
        IClassService classService,
        IClassSubjectService classSubjectService,
        IAttendanceService attendanceService,
        IExamService examService,
        IGradeService gradeService,
        IFinanceService financeService,
        IUserAdministrationService userAdministrationService,
        CurrentSchoolUser session, AcademicReportingService academicReporting)
    {
        InitializeComponent();
        _session = session;
        _academicReporting = academicReporting;

        // Dashboard
        _dashboardService = dashboardService;

        // Students
        _studentService = studentService;

        // Enrollments
        _enrollmentService = enrollmentService;

        // Teachers
        _teacherService = teacherService;

        // Academics
        _academicYearService = academicYearService;
        _departmentService = departmentService;
        _subjectService = subjectService;
        _roomService = roomService;
        _classService = classService;
        _classSubjectService = classSubjectService;

        // Attendance
        _attendanceService = attendanceService;

        // Examinations
        _examService = examService;
        _gradeService = gradeService;

        // Finance
        _financeService = financeService;

        // Users & Permissions
        _userAdministrationService = userAdministrationService;

        // =========================================
        // Main form configuration
        // =========================================

        Text = "School Management System";

        WindowState = FormWindowState.Maximized;
        StartPosition = FormStartPosition.CenterScreen;

        MinimumSize = new Size(1000, 650);

        BuildLayout();
        OpenFirstAllowedPage();
    }

    // =========================================
    // Build application layout
    // =========================================

    private void BuildLayout()
    {
        SuspendLayout();

        Controls.Clear();

        // =========================================
        // Sidebar
        // =========================================

        sidebar.Dock = DockStyle.Left;
        sidebar.Width = 230;

        sidebar.BackColor =
            SchoolTheme.Navy;

        // =========================================
        // Header
        // =========================================

        header.Dock = DockStyle.Top;
        header.Height = 82;
        header.BackColor = SchoolTheme.Canvas;

        pageTitle.Text = "Dashboard";

        pageTitle.Font = new Font(
            "Segoe UI",
            18,
            FontStyle.Bold);

        pageTitle.ForeColor =
            Color.FromArgb(30, 58, 95);

        pageTitle.Dock = DockStyle.Fill;

        pageTitle.Padding =
            new Padding(24, 15, 0, 0);

        var heading = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24,10,0,6) };
        pageTitle.Dock = DockStyle.Top;
        pageTitle.Height = 37;
        pageTitle.Padding = Padding.Empty;
        dashboardSubtitle.Text = "Overview of your school management system";
        dashboardSubtitle.Dock = DockStyle.Fill;
        dashboardSubtitle.ForeColor = SchoolTheme.Muted;
        dashboardSubtitle.Font = new Font("Segoe UI",10);
        heading.Controls.Add(dashboardSubtitle); heading.Controls.Add(pageTitle);
        var profile = new Panel { Dock = DockStyle.Right, Width = 202, BackColor = Color.White, Padding = new Padding(8) };
        profileLabel.Dock = DockStyle.Fill;
        profileLabel.TextAlign = ContentAlignment.MiddleLeft;
        profileLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        profileLabel.ForeColor = SchoolTheme.Navy;
        profileLabel.Text = "Signed in";
        profileLabel.AutoEllipsis = true;
        var profileIcon = new PictureBox { Dock = DockStyle.Left, Width = 46, SizeMode = PictureBoxSizeMode.CenterImage, Image = SchoolTheme.Icon("Teachers", SchoolTheme.Blue, 34) };
        profileIcon.Disposed += (_, _) => profileIcon.Image?.Dispose();
        var profileMenu = new ContextMenuStrip
        {
            Font = new Font("Segoe UI", 10),
            BackColor = Color.White,
            ForeColor = SchoolTheme.Ink,
            ShowImageMargin = true
        };
        var logoutIcon = SchoolTheme.Icon("Deactivate", Color.Firebrick, 18);
        var logoutItem = new ToolStripMenuItem("Logout", logoutIcon)
        {
            ForeColor = Color.Firebrick
        };
        logoutItem.Click += (_, _) => RequestLogout();
        profileMenu.Items.Add(logoutItem);
        Disposed += (_, _) =>
        {
            profileMenu.Dispose();
            logoutIcon.Dispose();
        };

        var dropdownButton = new Button
        {
            Text = "▾",
            Dock = DockStyle.Right,
            Width = 30,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = SchoolTheme.Navy,
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            Cursor = Cursors.Hand,
            AccessibleName = "Open account menu",
            TabStop = true
        };
        dropdownButton.FlatAppearance.BorderSize = 0;
        dropdownButton.FlatAppearance.MouseOverBackColor = SchoolTheme.Canvas;

        void OpenProfileMenu(object? sender, EventArgs e)
        {
            profileMenu.Show(profile, new Point(0, profile.Height));
        }

        profile.Cursor = Cursors.Hand;
        profileLabel.Cursor = Cursors.Hand;
        profileIcon.Cursor = Cursors.Hand;
        profile.Click += OpenProfileMenu;
        profileLabel.Click += OpenProfileMenu;
        profileIcon.Click += OpenProfileMenu;
        dropdownButton.Click += OpenProfileMenu;
        profile.Controls.Add(profileLabel);
        profile.Controls.Add(dropdownButton);
        profile.Controls.Add(profileIcon);
        SchoolTheme.Round(profile,12);
        var profileHost = new Panel { Dock = DockStyle.Right, Width = 226, Padding = new Padding(8,12,16,12) };
        profile.Dock = DockStyle.Fill; profileHost.Controls.Add(profile);
        header.Controls.Add(heading); header.Controls.Add(profileHost);

        // =========================================
        // Content area
        // =========================================

        contentPanel.Dock = DockStyle.Fill;

        contentPanel.BackColor =
            SchoolTheme.Canvas;

        // =========================================
        // Sidebar menu
        // =========================================

        var menu = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,

            FlowDirection =
                FlowDirection.TopDown,

            WrapContents = false,
            AutoScroll = true,

            Padding = new Padding(
                10, 12, 10, 10)
        };

        var logo = new Label
        {
            Text = "SCHOOL\nMANAGEMENT SYSTEM",

            ForeColor = Color.White,

            Font = new Font(
                "Segoe UI",
                15,
                FontStyle.Bold),

            Width = 200,
            Height = 66,

            TextAlign =
                ContentAlignment.MiddleCenter
        };

        var brandIcon = new PictureBox { Image = SchoolTheme.Icon("Academics", Color.FromArgb(245,206,117), 42), SizeMode = PictureBoxSizeMode.CenterImage, Width = 200, Height = 48 };
        brandIcon.Disposed += (_,_) => brandIcon.Image?.Dispose();
        menu.Controls.Add(brandIcon);
        menu.Controls.Add(logo);

        // =========================================
        // Enabled modules
        // =========================================

        AddMenuButton(
            menu,
            "Dashboard",
            true,
            ShowDashboard);

        AddMenuButton(
            menu,
            "Students",
            true,
            ShowStudents);

        AddMenuButton(
            menu,
            "Enrollments",
            true,
            ShowEnrollments);

        AddMenuButton(
            menu,
            "Teachers",
            true,
            ShowTeachers);

        AddMenuButton(
            menu,
            "Academics",
            true,
            ShowAcademics);

        AddMenuButton(
            menu,
            "Attendance",
            true,
            ShowAttendance);

        AddMenuButton(
            menu,
            "Examinations",
            true,
            ShowExaminations);

        AddMenuButton(menu, "Student Results", true, ShowResults);
        AddMenuButton(menu, "Teacher Accounts", true, ShowTeacherAccounts);

        AddMenuButton(
            menu,
            "Finance",
            true,
            ShowFinance);

        AddMenuButton(
            menu,
            "Users & Permissions",
            true,
            ShowUserAdministration);

        // =========================================
        // Add sidebar
        // =========================================

        var account = new Panel { Dock = DockStyle.Bottom, Height = 65, BackColor = Color.FromArgb(12,37,63), Padding = new Padding(12,7,8,7) };
        sidebarProfile.Text = "Signed in";
        sidebarProfile.Dock = DockStyle.Fill;
        sidebarProfile.ForeColor = Color.White;
        sidebarProfile.Font = new Font("Segoe UI",10,FontStyle.Bold);
        sidebarProfile.TextAlign = ContentAlignment.MiddleLeft;
        sidebarProfile.AutoEllipsis = true;
        var accountIcon = new PictureBox { Dock = DockStyle.Left, Width = 42, SizeMode = PictureBoxSizeMode.CenterImage, Image = SchoolTheme.Icon("Teachers",Color.White,28) };
        accountIcon.Disposed += (_,_) => accountIcon.Image?.Dispose();
        account.Controls.Add(sidebarProfile); account.Controls.Add(accountIcon);
        sidebar.Controls.Add(menu); sidebar.Controls.Add(account);

        // =========================================
        // Add layout panels
        // =========================================

        Controls.Add(contentPanel);
        Controls.Add(header);
        Controls.Add(sidebar);

        ResumeLayout(true);
    }

    // =========================================
    // Sidebar menu button helper
    // =========================================

    private bool CanOpen(string key) => key switch
    {
        "Dashboard" => _session.HasAny("dashboard.view"),
        "Students" => _session.HasAny("students.view", "students.create", "students.edit", "students.deactivate"),
        "Teachers" => _session.HasAny("teachers.view", "teachers.manage"),
        "Enrollments" => _session.HasAny("enrollments.view", "enrollments.manage"),
        "Student Results" => _session.HasAny("grades.view", "grades.manage"),
        "Teacher Accounts" => _session.IsAdministrator,
        "Academics" => _session.HasAny("academics.view", "academics.manage", "classes.view", "classes.manage"),
        "Attendance" => _session.HasAny("attendance.view", "attendance.manage"),
        "Examinations" => _session.HasAny("grades.view", "grades.manage"),
        "Finance" => _session.HasAny("fees.view", "fees.manage", "payments.receive"),
        "Users & Permissions" => _session.HasAny("users.manage") && _session.HasAny("roles.manage"),
        _ => false
    };

    private void OpenFirstAllowedPage()
    {
        var pages = new (string Key, Action Open)[] {
            ("Dashboard", ShowDashboard), ("Students", ShowStudents), ("Enrollments", ShowEnrollments),
            ("Teachers", ShowTeachers), ("Academics", ShowAcademics), ("Attendance", ShowAttendance),
            ("Examinations", ShowExaminations), ("Student Results", ShowResults), ("Teacher Accounts", ShowTeacherAccounts), ("Finance", ShowFinance), ("Users & Permissions", ShowUserAdministration)
        };
        foreach (var page in pages)
            if (CanOpen(page.Key)) { page.Open(); return; }
        pageTitle.Text = "No module access";
        dashboardSubtitle.Text = "Ask your administrator to assign access permissions.";
        dashboardSubtitle.Visible = true;
    }

    private void AddMenuButton(
        FlowLayoutPanel menu,
        string title,
        bool enabled,
        Action? onClick)
    {
        if (!CanOpen(title)) return;
        var button = new Button
        {
            Text = title,

            Width = 200,
            Height = 40,

            Margin =
                new Padding(0, 4, 0, 4),

            FlatStyle = FlatStyle.Flat,

            TextAlign =
                ContentAlignment.MiddleLeft,

            Padding =
                new Padding(15, 0, 0, 0),

            BackColor =
                SchoolTheme.Navy,

            ForeColor = Color.White,

            Cursor = enabled
                ? Cursors.Hand
                : Cursors.Default,

            Enabled = enabled
        };

        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(32,74,116);
        button.Font = new Font("Segoe UI", 11, FontStyle.Regular);
        button.Image = SchoolTheme.Icon(title, Color.White);
        button.ImageAlign = ContentAlignment.MiddleLeft;
        button.TextImageRelation = TextImageRelation.ImageBeforeText;
        button.Text = "  " + title;
        button.UseMnemonic = false;
        button.Disposed += (_,_) => button.Image?.Dispose();
        SchoolTheme.Round(button, 8);
        navigationButtons[title] = button;

        if (onClick is not null)
        {
            button.Click += (_, _) =>
                onClick();
        }

        menu.Controls.Add(button);
    }

    // =========================================
    // Shared navigation helper
    // =========================================

    private void NavigateTo(
        string title,
        Control nextControl)
    {
        pageTitle.Text = nextControl is StudentListControl ? "Students" : title;
        dashboardSubtitle.Text = nextControl is StudentListControl
            ? "Manage student information and records"
            : "Overview of your school management system";
        dashboardSubtitle.Visible = title == "Dashboard" || nextControl is StudentListControl;
        var menuKey = title switch
        {
            "Student Management" => "Students",
            "Student Enrollment Management" => "Enrollments",
            "Teacher Management" => "Teachers",
            "Academics Management" => "Academics",
            "Attendance Management" => "Attendance",
            "Examinations Management" => "Examinations",
            "Finance Management" => "Finance",
            _ => title
        };
        bool redesignModule = nextControl is not DashboardControl and not StudentListControl;
        if (redesignModule)
        {
            pageTitle.Text = menuKey;
            dashboardSubtitle.Text = ModuleVisuals.Subtitle(menuKey);
            dashboardSubtitle.Visible = true;
        }
        SelectMenu(menuKey);

        contentPanel.SuspendLayout();

        try
        {
            // Remove and dispose previous module.
            foreach (Control oldControl in
                contentPanel.Controls
                    .Cast<Control>()
                    .ToArray())
            {
                contentPanel.Controls.Remove(
                    oldControl);

                oldControl.Dispose();
            }

            nextControl.Dock = DockStyle.Fill;
            if (nextControl is not DashboardControl) SchoolTheme.Apply(nextControl);

            if (redesignModule)
                ModuleVisuals.Refine(nextControl);
            contentPanel.Controls.Add(ReportToolbar.Wrap(redesignModule ? ModuleVisuals.Host(nextControl) : nextControl, menuKey, () => profileLabel.Text));
        }
        finally
        {
            contentPanel.ResumeLayout(true);
        }
    }

    // =========================================
    // Dashboard
    // =========================================

    private void ShowDashboard()
    {
        if (!CanOpen("Dashboard")) { MessageBox.Show(this, "Access denied."); return; }
        NavigateTo(
            "Dashboard",
            new DashboardControl(
                _dashboardService, new (string Title, string Icon, Action Open)[]
                {
                    ("Students", "Students", ShowStudents),
                    ("Enrollments", "Enrollments", ShowEnrollments),
                    ("Teachers", "Teachers", ShowTeachers),
                    ("Record Attendance", "Attendance", ShowAttendance)
                }.Where(x => CanOpen(x.Title == "Record Attendance" ? "Attendance" : x.Title)).ToArray(), CanOpen("Enrollments") ? _enrollmentService : null));
    }

    // =========================================
    // Student Management
    // =========================================

    private void ShowStudents()
    {
        if (!CanOpen("Students")) { MessageBox.Show(this, "Access denied."); return; }
        NavigateTo(
            "Student Management",
            new StudentListControl(
                _studentService));
    }

    // =========================================
    // Enrollment Management
    // =========================================

    private void ShowEnrollments()
    {
        if (!CanOpen("Enrollments")) { MessageBox.Show(this, "Access denied."); return; }
        NavigateTo(
            "Student Enrollment Management",
            new EnrollmentListControl(
                _enrollmentService, _session.HasAny("enrollments.manage")));
    }

    // =========================================
    // Teacher Management
    // =========================================

    private void ShowTeachers()
    {
        if (!CanOpen("Teachers")) { MessageBox.Show(this, "Access denied."); return; }
        NavigateTo(
            "Teacher Management",
            new TeacherListControl(
                _teacherService));
    }

    // =========================================
    // Academics Management
    // =========================================

    private void ShowAcademics()
    {
        if (!CanOpen("Academics")) { MessageBox.Show(this, "Access denied."); return; }
        NavigateTo(
            "Academics Management",
            new AcademicsHomeControl(
                _academicYearService,
                _departmentService,
                _subjectService,
                _roomService,
                _classService,
                _classSubjectService));
    }

    // =========================================
    // Attendance Management
    // =========================================

    private void ShowAttendance()
    {
        if (!CanOpen("Attendance")) { MessageBox.Show(this, "Access denied."); return; }
        NavigateTo(
            "Attendance Management",
            new AttendanceManagementControl(
                _attendanceService));
    }

    // =========================================
    // Examinations Management
    // =========================================

    private void ShowExaminations()
    {
        if (!CanOpen("Examinations")) { MessageBox.Show(this, "Access denied."); return; }
        NavigateTo(
            "Examinations Management",
            new ExaminationHomeControl(
                _examService,
                _gradeService,
                _academicYearService, !_session.IsTeacherOnly));
    }

    // =========================================
    // Finance Management
    // =========================================

    private void ShowResults(){if(CanOpen("Student Results")) NavigateTo("Student Results",new AcademicReportingControl(_academicReporting,false));}
    private void ShowTeacherAccounts(){if(CanOpen("Teacher Accounts")) NavigateTo("Teacher Accounts",new AcademicReportingControl(_academicReporting,true));}

    private void ShowFinance()
    {
        if (!CanOpen("Finance")) { MessageBox.Show(this, "Access denied."); return; }
        NavigateTo(
            "Finance Management",
            new FinanceHomeControl(
                _financeService));
    }

    // =========================================
    // User Administration
    // =========================================

    private void ShowUserAdministration()
    {
        if (!CanOpen("Users & Permissions")) { MessageBox.Show(this, "Access denied."); return; }
        NavigateTo(
            "Users & Permissions",
            new UserAdministrationControl(
                _userAdministrationService));
    }

    // =========================================
    // Designer event handler
    // =========================================

    private void MainForm_Load(
        object? sender,
        EventArgs e)
    {
    }
}
