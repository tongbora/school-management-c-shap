using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SchoolManagement.Application.DTOs.Administration;
using SchoolManagement.Application.Interfaces;

namespace SchoolManagement.Desktop.Controls.Administration;

// Code-only UserControl: use Add > Class in Visual Studio.
// Navigation remains MainForm.NavigateTo("Users & Permissions", new UserAdministrationControl(service)).
public sealed class UserAdministrationControl : UserControl
{
    private static readonly Color Navy = Color.FromArgb(24, 52, 86);
    private static readonly Color Blue = Color.FromArgb(37, 99, 235);
    private static readonly Color PageBg = Color.FromArgb(245, 247, 251);
    private static readonly Color Border = Color.FromArgb(222, 228, 237);
    private static readonly Color Subtle = Color.FromArgb(100, 116, 139);

    private readonly IUserAdministrationService _service;
    private readonly DataGridView _users = NewGrid();
    private readonly CheckedListBox _createRoles = NewChecks();
    private readonly CheckedListBox _selectedUserRoles = NewChecks();
    private readonly CheckedListBox _permissions = NewChecks();
    private readonly ComboBox _roleSelector = new() { DropDownStyle = ComboBoxStyle.DropDownList, Height = 32 };
    private readonly TextBox _fullName = NewInput();
    private readonly TextBox _username = NewInput();
    private readonly TextBox _email = NewInput();
    private readonly TextBox _password = NewInput();
    private readonly TextBox _confirmPassword = NewInput();
    private readonly TextBox _search = NewInput();
    private readonly Label _status = new() { AutoSize = true, ForeColor = Subtle };
    private readonly Label _selectedUserLabel = new() { AutoSize = true, ForeColor = Navy, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
    private readonly Button _createButton = NewButton("Create user");
    private readonly Button _saveUserRoles = NewButton("Save roles");
    private readonly Button _toggleUser = NewButton("Disable user", false);
    private readonly Button _createRoleButton = NewButton("Create role");
    private readonly Button _saveRolePermissions = NewButton("Save permissions");
    private readonly BindingSource _usersSource = new();
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };

    private bool _busy;
    private bool _loading;
    private List<AdminUserDto> _allUsers = [];
    private List<AdminRoleDto> _roles = [];
    private List<AdminPermissionDto> _permissionRows = [];
    private int? _selectedUserId;
    private bool _selectedUserActive;

    public UserAdministrationControl(IUserAdministrationService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        Dock = DockStyle.Fill;
        BackColor = PageBg;
        Font = new Font("Segoe UI", 10);
        _password.UseSystemPasswordChar = true;
        _confirmPassword.UseSystemPasswordChar = true;
        BuildUi();

        Load += async (_, _) => await RunAsync(LoadAllAsync);
        _search.TextChanged += (_, _) => FilterUsers();
        _users.SelectionChanged += async (_, _) =>
        {
            if (!_loading) await RunAsync(LoadSelectedUserAsync);
        };
        _roleSelector.SelectedIndexChanged += async (_, _) =>
        {
            if (!_loading) await RunAsync(LoadRolePermissionsAsync);
        };
        _createButton.Click += async (_, _) => await RunAsync(CreateUserAsync);
        _saveUserRoles.Click += async (_, _) => await RunAsync(SaveUserRolesAsync);
        _toggleUser.Click += async (_, _) => await RunAsync(ToggleUserAsync);
        _createRoleButton.Click += async (_, _) => await RunAsync(CreateRoleAsync);
        _saveRolePermissions.Click += async (_, _) => await RunAsync(SaveRolePermissionsAsync);
    }

    private void BuildUi()
    {
        // MainForm already supplies the page title in its top header; avoid a duplicate title.
        var outer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 4, 0, 0),
            BackColor = PageBg,
            ColumnCount = 1,
            RowCount = 3
        };
        outer.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        outer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        outer.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));

        var intro = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        intro.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        intro.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        intro.Controls.Add(new Label
        {
            Text = "Account administration",
            Dock = DockStyle.Fill,
            ForeColor = Subtle,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 10)
        }, 0, 0);
        var refresh = NewButton("Refresh", false);
        refresh.Dock = DockStyle.Right;
        refresh.Width = 105;
        refresh.Click += async (_, _) => await RunAsync(LoadAllAsync);
        intro.Controls.Add(refresh, 1, 0);
        outer.Controls.Add(intro, 0, 0);

        _tabs.Font = new Font("Segoe UI", 10);
        _tabs.Padding = new Point(14, 7);
        var usersTab = new TabPage("Users") { BackColor = PageBg, Padding = new Padding(8) };
        var permissionsTab = new TabPage("Roles & Permissions") { BackColor = PageBg, Padding = new Padding(8) };
        _tabs.TabPages.AddRange([usersTab, permissionsTab]);
        outer.Controls.Add(_tabs, 0, 1);

        _status.Text = "Ready";
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        outer.Controls.Add(_status, 0, 2);
        Controls.Add(outer);

        BuildUsersTab(usersTab);
        BuildPermissionsTab(permissionsTab);
    }

    private void BuildUsersTab(TabPage page)
    {
        var columns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        page.Controls.Add(columns);

        var listCard = Card();
        listCard.Margin = new Padding(0, 0, 12, 0);
        columns.Controls.Add(listCard, 0, 0);

        var listLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        listLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        listLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        listLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        listCard.Controls.Add(listLayout);
        var listHeading = new Panel { Dock = DockStyle.Fill };
        var addUser = NewButton("Add user"); addUser.Dock = DockStyle.Right; addUser.Width = 115;
        listHeading.Controls.Add(Header("User accounts")); listHeading.Controls.Add(addUser);
        listLayout.Controls.Add(listHeading, 0, 0);
        _search.PlaceholderText = "Search by name, username or email";
        _search.Dock = DockStyle.Fill;
        _search.Margin = new Padding(0, 5, 0, 10);
        var searchHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(239, 244, 251), Padding = new Padding(8), Margin = new Padding(0, 3, 0, 8) };
        var searchIcon = new PictureBox { Dock = DockStyle.Left, Width = 28, SizeMode = PictureBoxSizeMode.CenterImage, Image = SchoolManagement.Desktop.Design.SchoolTheme.Icon("Search", Subtle, 20) };
        searchIcon.Disposed += (_, _) => searchIcon.Image?.Dispose();
        _search.Dock = DockStyle.Top;
        searchHost.Controls.Add(_search);
        searchHost.Controls.Add(searchIcon);
        SchoolManagement.Desktop.Design.SchoolTheme.Round(searchHost, 8);
        listLayout.Controls.Add(searchHost, 0, 1);
        _users.DataSource = _usersSource;
        listLayout.Controls.Add(_users, 0, 2);

        var editorCard = Card();
        columns.Controls.Add(editorCard, 1, 0);
        var editorTabs = new TabControl { Dock = DockStyle.Fill, Font = Font };
        editorCard.Controls.Add(editorTabs);
        var createTab = new TabPage("Create user") { BackColor = Color.White, Padding = new Padding(10) };
        var editTab = new TabPage("Selected user") { BackColor = Color.White, Padding = new Padding(10) };
        editorTabs.TabPages.AddRange([createTab, editTab]);
        addUser.Click += (_, _) => { editorTabs.SelectedTab = createTab; _fullName.Focus(); };

        var createScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
        createTab.Controls.Add(createScroll);
        var form = FormTable();
        createScroll.Controls.Add(form);
        AddField(form, "Full name", _fullName);
        AddField(form, "Username", _username);
        AddField(form, "Email (optional)", _email);
        AddField(form, "Initial password (min. 12 characters)", _password);
        AddField(form, "Confirm password", _confirmPassword);
        AddField(form, "Assign role(s) *", _createRoles, 130);
        AddAction(form, _createButton);

        var editScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
        editTab.Controls.Add(editScroll);
        var editForm = FormTable();
        editScroll.Controls.Add(editForm);
        AddHeading(editForm, _selectedUserLabel);
        AddField(editForm, "Assigned role(s)", _selectedUserRoles, 190);
        AddAction(editForm, _saveUserRoles);
        AddAction(editForm, _toggleUser);
    }

    private void BuildPermissionsTab(TabPage page)
    {
        var card = Card();
        page.Controls.Add(card);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        card.Controls.Add(layout);
        layout.Controls.Add(Header("Role permissions"), 0, 0);

        var selectorRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        selectorRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290));
        selectorRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var selectorBox = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
        selectorBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        selectorBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        selectorBox.Controls.Add(FieldLabel("Select role"), 0, 0);
        _roleSelector.Dock = DockStyle.Fill;
        selectorBox.Controls.Add(_roleSelector, 0, 1);
        selectorRow.Controls.Add(selectorBox, 0, 0);
        selectorRow.Controls.Add(new Label
        {
            Text = "Permissions are granted to roles. Users inherit permissions from their assigned roles.",
            ForeColor = Subtle,
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 5, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft
        }, 1, 0);
        layout.Controls.Add(selectorRow, 0, 1);

        _permissions.Dock = DockStyle.Fill;
        layout.Controls.Add(_permissions, 0, 2);
        var actions = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            WrapContents = false,
            Padding = new Padding(0, 10, 0, 0)
        };
        _saveRolePermissions.Size = new Size(175, 38);
        actions.Controls.Add(_saveRolePermissions);
        _createRoleButton.Size = new Size(145, 38);
        actions.Controls.Add(_createRoleButton);
        layout.Controls.Add(actions, 0, 3);
    }

    private static Panel Card() => new()
    {
        Dock = DockStyle.Fill,
        BackColor = Color.White,
        Padding = new Padding(16),
        BorderStyle = BorderStyle.None
    };

    private static Label Header(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        ForeColor = Navy,
        Font = new Font("Segoe UI", 13, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleLeft
    };

    private static TextBox NewInput() => new()
    {
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 10),
        Margin = new Padding(0, 3, 0, 5)
    };

    private static Button NewButton(string caption, bool primary = true) => new()
    {
        Text = caption,
        Size = new Size(160, 38),
        FlatStyle = FlatStyle.Flat,
        BackColor = primary ? Blue : Color.FromArgb(238, 242, 247),
        ForeColor = primary ? Color.White : Navy,
        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
        Cursor = Cursors.Hand,
        Margin = new Padding(0, 4, 0, 4)
    };

    private static CheckedListBox NewChecks() => new()
    {
        CheckOnClick = true,
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 10),
        IntegralHeight = false,
        BackColor = Color.White
    };

    private static DataGridView NewGrid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            GridColor = Border,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            EnableHeadersVisualStyles = false,
            RowTemplate = { Height = 38 },
            ColumnHeadersHeight = 44,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        };
        g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 242, 247);
        g.ColumnHeadersDefaultCellStyle.ForeColor = Navy;
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        g.DefaultCellStyle.BackColor = Color.White;
        g.DefaultCellStyle.ForeColor = Color.FromArgb(40, 52, 66);
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 235, 249);
        g.DefaultCellStyle.SelectionForeColor = Navy;
        g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 254);
        return g;
    }

    private static TableLayoutPanel FormTable() => new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        ColumnCount = 1,
        BackColor = Color.White,
        Padding = new Padding(0, 0, 10, 10)
    };

    private static Label FieldLabel(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        ForeColor = Navy,
        Font = new Font("Segoe UI", 9.5f),
        TextAlign = ContentAlignment.BottomLeft
    };

    private static void AddField(TableLayoutPanel panel, string text, Control control, int height = 34)
    {
        int index = panel.RowCount++;
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        panel.Controls.Add(FieldLabel(text), 0, index);
        index = panel.RowCount++;
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, height + 13));
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(0, 3, 0, 10);
        panel.Controls.Add(control, 0, index);
    }

    private static void AddHeading(TableLayoutPanel panel, Control label)
    {
        int index = panel.RowCount++;
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        label.Dock = DockStyle.Fill;
        panel.Controls.Add(label, 0, index);
    }

    private static void AddAction(TableLayoutPanel panel, Button button)
    {
        int index = panel.RowCount++;
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));
        button.Dock = DockStyle.Top;
        button.Height = 38;
        panel.Controls.Add(button, 0, index);
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (_busy || IsDisposed) return;
        _busy = true;
        _status.Text = "Working...";
        SetButtonsEnabled(false);
        try
        {
            await action();
            if (!IsDisposed) _status.Text = "Ready";
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                _status.Text = "Operation failed — see message";
                MessageBox.Show(this, ex.Message, "Users & Permissions", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        finally
        {
            _busy = false;
            if (!IsDisposed) SetButtonsEnabled(true);
        }
    }

    private void SetButtonsEnabled(bool enabled)
    {
        _createButton.Enabled = enabled;
        _createRoleButton.Enabled = enabled;
        _users.Enabled = enabled;
        _roleSelector.Enabled = enabled;
        _search.Enabled = enabled;
        _saveUserRoles.Enabled = enabled && _selectedUserId.HasValue;
        _toggleUser.Enabled = enabled && _selectedUserId.HasValue;
        bool administrator = _roleSelector.SelectedItem is AdminRoleDto r &&
            r.RoleName.Equals("Administrator", StringComparison.OrdinalIgnoreCase);
        _saveRolePermissions.Enabled = enabled && _roleSelector.SelectedItem is AdminRoleDto && !administrator;
        _permissions.Enabled = enabled && !administrator;
    }

    private async Task LoadAllAsync()
    {
        _loading = true;
        try
        {
            _roles = (await _service.GetRolesAsync()).ToList();
            _permissionRows = (await _service.GetPermissionsAsync()).ToList();
            _roleSelector.DisplayMember = nameof(AdminRoleDto.RoleName);
            _roleSelector.ValueMember = nameof(AdminRoleDto.RoleId);
            _roleSelector.DataSource = _roles.ToList();
            _createRoles.DisplayMember = nameof(AdminRoleDto.RoleName);
            _selectedUserRoles.DisplayMember = nameof(AdminRoleDto.RoleName);
            _createRoles.Items.Clear();
            _selectedUserRoles.Items.Clear();
            foreach (var role in _roles.Where(r => r.IsActive))
            {
                _createRoles.Items.Add(role);
                _selectedUserRoles.Items.Add(role);
            }
            await ReloadUsersAsync();
        }
        finally { _loading = false; }
        await LoadSelectedUserAsync();
        await LoadRolePermissionsAsync();
    }

    private async Task ReloadUsersAsync()
    {
        _allUsers = (await _service.GetUsersAsync()).ToList();
        FilterUsers();
        if (!_loading) await LoadSelectedUserAsync();
    }

    private void FilterUsers()
    {
        var query = _search.Text.Trim();
        var matches = string.IsNullOrEmpty(query) ? _allUsers : _allUsers.Where(u =>
            u.FullName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            u.Username.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            (u.Email?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        _loading = true;
        try
        {
            _usersSource.DataSource = matches.ToList();
            if (_users.Columns[nameof(AdminUserDto.UserId)] is { } id) id.Visible = false;
            if (_users.Columns[nameof(AdminUserDto.MustChangePassword)] is { } must) must.Visible = false;
            if (_users.Columns[nameof(AdminUserDto.FullName)] is { } name) name.HeaderText = "Full name";
            if (_users.Columns[nameof(AdminUserDto.IsActive)] is { } active) active.HeaderText = "Active";
            _users.ClearSelection();
            _users.CurrentCell = null;
            _selectedUserId = null;
            _selectedUserLabel.Text = "Select a user from the table";
            _toggleUser.Text = "Enable / Disable user";
        }
        finally { _loading = false; }
        SetButtonsEnabled(!_busy);
    }

    private async Task LoadSelectedUserAsync()
    {
        if (_users.CurrentRow?.DataBoundItem is not AdminUserDto selected) return;
        _selectedUserId = selected.UserId;
        _selectedUserActive = selected.IsActive;
        _selectedUserLabel.Text = $"{selected.FullName}  (@{selected.Username})";
        _toggleUser.Text = selected.IsActive ? "Disable account" : "Enable account";
        var roleIds = (await _service.GetUserRoleIdsAsync(selected.UserId)).ToHashSet();
        for (int i = 0; i < _selectedUserRoles.Items.Count; i++)
        {
            var role = (AdminRoleDto)_selectedUserRoles.Items[i];
            _selectedUserRoles.SetItemChecked(i, roleIds.Contains(role.RoleId));
        }
        SetButtonsEnabled(!_busy);
    }

    private async Task LoadRolePermissionsAsync()
    {
        if (_roleSelector.SelectedItem is not AdminRoleDto role) return;
        var assigned = (await _service.GetRolePermissionIdsAsync(role.RoleId)).ToHashSet();
        _permissions.Items.Clear();
        foreach (var permission in _permissionRows)
            _permissions.Items.Add(new PermissionDisplay(permission), assigned.Contains(permission.PermissionId));
        SetButtonsEnabled(!_busy);
    }

    private sealed record PermissionDisplay(AdminPermissionDto Value)
    {
        public override string ToString() => $"{Value.ModuleName} / {Value.PermissionName} ({Value.PermissionKey})";
    }

    private static int[] CheckedRoles(CheckedListBox box) =>
        box.CheckedItems.Cast<AdminRoleDto>().Select(r => r.RoleId).ToArray();

    private async Task CreateRoleAsync()
    {
        using var dialog = new Form
        {
            Text = "Create Role & Assign Permissions",
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(660, 580),
            MinimumSize = new Size(520, 460),
            MaximizeBox = false, MinimizeBox = false,
            BackColor = Color.White, Font = new Font("Segoe UI", 10)
        };
        var name = NewInput(); name.MaxLength = 100;
        var description = NewInput(); description.MaxLength = 500;
        var checks = NewChecks();
        foreach (var permission in _permissionRows)
            checks.Items.Add(new PermissionDisplay(permission), false);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, Padding = new Padding(20) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int h in new[] { 44, 24, 36, 24, 36, 30 }) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.Controls.Add(Header("Create a new role"), 0, 0);
        layout.Controls.Add(FieldLabel("Role name *"), 0, 1);
        name.Dock = DockStyle.Fill; layout.Controls.Add(name, 0, 2);
        layout.Controls.Add(FieldLabel("Description (optional)"), 0, 3);
        description.Dock = DockStyle.Fill; layout.Controls.Add(description, 0, 4);
        layout.Controls.Add(FieldLabel("Assign permissions (check all required permissions)"), 0, 5);
        checks.Dock = DockStyle.Fill; layout.Controls.Add(checks, 0, 6);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
        var save = NewButton("Save role"); save.Size = new Size(140, 38);
        var cancel = NewButton("Cancel", false); cancel.Size = new Size(100, 38); cancel.DialogResult = DialogResult.Cancel;
        actions.Controls.Add(save); actions.Controls.Add(cancel); layout.Controls.Add(actions, 0, 7);
        dialog.Controls.Add(layout); dialog.AcceptButton = save; dialog.CancelButton = cancel;
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(name.Text)) { MessageBox.Show(dialog, "Enter a role name."); return; }
            if (checks.CheckedItems.Count == 0 && MessageBox.Show(dialog, "Create a role with no permissions?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            dialog.DialogResult = DialogResult.OK;
        };
        SchoolManagement.Desktop.Design.SchoolTheme.Apply(dialog);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        var ids = checks.CheckedItems.Cast<PermissionDisplay>().Select(p => p.Value.PermissionId).ToArray();
        int newId = await _service.CreateRoleAsync(new CreateAdminRoleRequest(name.Text, description.Text, ids));
        await LoadAllAsync();
        _loading = true;
        try { _roleSelector.SelectedValue = newId; }
        finally { _loading = false; }
        await LoadRolePermissionsAsync();
        MessageBox.Show(this, "Role created and permissions assigned. The role is now available when creating users.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task CreateUserAsync()
    {
        if (_password.Text != _confirmPassword.Text) throw new ArgumentException("Passwords do not match.");
        var request = new CreateAdminUserRequest(
            _fullName.Text, _username.Text, _email.Text, _password.Text, CheckedRoles(_createRoles));
        if (request.RoleIds.Count == 0) throw new ArgumentException("Select at least one role before creating the user.");
        await _service.CreateUserAsync(request);
        _fullName.Clear(); _username.Clear(); _email.Clear(); _password.Clear(); _confirmPassword.Clear();
        for (int i = 0; i < _createRoles.Items.Count; i++) _createRoles.SetItemChecked(i, false);
        await ReloadUsersAsync();
        MessageBox.Show(this,
            "User created with the selected roles. The user can now sign in with the initial password.",
            "User created", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task SaveUserRolesAsync()
    {
        if (_selectedUserId is null) throw new InvalidOperationException("Select a user first.");
        await _service.SetUserRolesAsync(_selectedUserId.Value, CheckedRoles(_selectedUserRoles));
        await ReloadUsersAsync();
        MessageBox.Show(this, "User roles updated.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task ToggleUserAsync()
    {
        if (_selectedUserId is null) throw new InvalidOperationException("Select a user first.");
        bool enabled = !_selectedUserActive;
        if (MessageBox.Show(this, $"{(enabled ? "Enable" : "Disable")} this account?", "Confirm",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await _service.SetUserActiveAsync(_selectedUserId.Value, enabled);
        await ReloadUsersAsync();
        MessageBox.Show(this, enabled ? "Account enabled." : "Account disabled.");
    }

    private async Task SaveRolePermissionsAsync()
    {
        if (_roleSelector.SelectedItem is not AdminRoleDto role) return;
        var permissionIds = _permissions.CheckedItems.Cast<PermissionDisplay>()
            .Select(p => p.Value.PermissionId).ToArray();
        await _service.SetRolePermissionsAsync(role.RoleId, permissionIds);
        MessageBox.Show(this, "Role permissions updated.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
