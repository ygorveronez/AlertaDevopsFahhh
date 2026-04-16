using System.Diagnostics;
using System.IO;
using System.Media;
using AlertaDevopsFahhhh.Frm.Services;

namespace AlertaDevopsFahhhh.Frm
{
    public partial class Form1 : Form
    {
        private const string UnassignedLabel = "(Sem responsável)";

        private AppSettings _settings = new();
        private HashSet<int> _knownIds = new();
        private bool _firstRun = true;
        private List<string> _boardTypes = new();
        private List<TeamArea> _teamAreas = new();

        private readonly InteractiveAuthProvider _interactive = new();

        public Form1()
        {
            InitializeComponent();
            LoadSettingsIntoUi();
            FormClosing += (_, _) => SaveUiIntoSettings();
            Shown += async (_, _) => await TryRestoreSessionAsync();
        }

        private void LoadSettingsIntoUi()
        {
            _settings = AppSettings.Load();
            if (!string.IsNullOrWhiteSpace(_settings.Organization))
            {
                cboOrg.Items.Add(_settings.Organization);
                cboOrg.SelectedIndex = 0;
            }
            if (!string.IsNullOrWhiteSpace(_settings.Project))
            {
                cboProject.Items.Add(_settings.Project);
                cboProject.SelectedIndex = 0;
            }
            cboTeam.Text = _settings.Team;
            cboBoard.Text = _settings.Board;
            // columns will be populated when the board is selected; at that point we re-check from _settings.Columns
            cboItemType.Text = _settings.WorkItemType;
            nudInterval.Value = Math.Clamp(_settings.IntervalMinutes, (int)nudInterval.Minimum, (int)nudInterval.Maximum);
        }

        private void SaveUiIntoSettings()
        {
            _settings.Organization = cboOrg.Text.Trim();
            _settings.Project = cboProject.Text.Trim();
            _settings.Team = cboTeam.Text.Trim();
            _settings.Board = cboBoard.Text.Trim();
            _settings.Columns = clbColumns.CheckedItems.Cast<object>().Select(o => o.ToString() ?? "").Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            _settings.Assignees = clbAssignees.CheckedItems.Cast<object>().Select(o => o.ToString() ?? "").Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
            _settings.BoardColumn = ""; // legacy field no longer used
            _settings.WorkItemType = cboItemType.Text.Trim();
            _settings.IntervalMinutes = (int)nudInterval.Value;
            _settings.Save();
        }

        private async Task TryRestoreSessionAsync()
        {
            try
            {
                await _interactive.TryRestoreSessionAsync();
                if (_interactive.IsSignedIn)
                {
                    lblAuthUser.Text = _interactive.DisplayName + " (sessão restaurada)";
                    lblAuthUser.ForeColor = Color.FromArgb(16, 124, 16);
                    btnLogin.Text = "Trocar conta";
                    btnLogout.Enabled = true;
                }
            }
            catch { }
        }

        private IAuthProvider? BuildAuthProvider(bool silent = false)
        {
            if (!_interactive.IsSignedIn)
            {
                if (!silent) MessageBox.Show(this, "Clique em 'Login no DevOps' primeiro.",
                    "Auth", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }
            return _interactive;
        }

        private async void BtnLogin_Click(object? sender, EventArgs e)
        {
            btnLogin.Enabled = false;
            lblAuthUser.Text = "Abrindo navegador...";
            lblAuthUser.ForeColor = Color.DimGray;
            try
            {
                await _interactive.SignInInteractiveAsync(Handle);
                lblAuthUser.Text = _interactive.DisplayName;
                lblAuthUser.ForeColor = Color.FromArgb(16, 124, 16);
                btnLogin.Text = "Trocar conta";
                btnLogout.Enabled = true;
                // auto carrega as orgs
                await LoadOrgsAsync();
            }
            catch (Exception ex)
            {
                lblAuthUser.Text = "Falha no login.";
                lblAuthUser.ForeColor = Color.FromArgb(196, 30, 58);
                MessageBox.Show(this,
                    "Não foi possível autenticar: " + ex.Message,
                    "Login falhou", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { btnLogin.Enabled = true; }
        }

        private async void BtnLogout_Click(object? sender, EventArgs e)
        {
            try { await _interactive.SignOutAsync(); } catch { }
            lblAuthUser.Text = "Não autenticado.";
            lblAuthUser.ForeColor = Color.DimGray;
            btnLogin.Text = "Login no DevOps";
            btnLogout.Enabled = false;
        }

        private async void BtnLoadOrgs_Click(object? sender, EventArgs e) => await LoadOrgsAsync();

        private async Task LoadOrgsAsync()
        {
            var auth = BuildAuthProvider();
            if (auth == null) return;

            btnLoadOrgs.Enabled = false;
            lblStatus.Text = "Carregando organizações...";
            try
            {
                using var client = new DevOpsClient(auth);
                var orgs = await client.GetOrganizationsAsync();
                var current = cboOrg.Text;
                cboOrg.Items.Clear();
                cboOrg.Items.AddRange(orgs.Cast<object>().ToArray());
                if (!string.IsNullOrWhiteSpace(current) && orgs.Contains(current, StringComparer.OrdinalIgnoreCase))
                    cboOrg.SelectedItem = orgs.First(o => string.Equals(o, current, StringComparison.OrdinalIgnoreCase));
                else if (orgs.Count == 1)
                    cboOrg.SelectedIndex = 0;

                lblStatus.Text = $"{orgs.Count} organização(ões) encontrada(s).";
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Erro: " + ex.Message;
                MessageBox.Show(this, ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { btnLoadOrgs.Enabled = true; }
        }

        private async void BtnLoadProjects_Click(object? sender, EventArgs e) => await LoadProjectsAsync();

        private async Task AutoLoadProjectsAsync()
        {
            if (cboOrg.SelectedIndex < 0 || string.IsNullOrWhiteSpace(cboOrg.Text)) return;
            await LoadProjectsAsync();
        }

        private async Task LoadProjectsAsync()
        {
            if (string.IsNullOrWhiteSpace(cboOrg.Text))
            {
                MessageBox.Show(this, "Selecione a organização.", "Projetos",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var auth = BuildAuthProvider();
            if (auth == null) return;

            btnLoadProjects.Enabled = false;
            lblStatus.Text = "Carregando projetos...";
            try
            {
                using var client = new DevOpsClient(auth);
                var projects = await client.GetProjectsAsync(cboOrg.Text);
                var current = cboProject.Text;
                cboProject.Items.Clear();
                cboProject.Items.AddRange(projects.Cast<object>().ToArray());
                if (!string.IsNullOrWhiteSpace(current) && projects.Contains(current, StringComparer.OrdinalIgnoreCase))
                    cboProject.SelectedItem = projects.First(p => string.Equals(p, current, StringComparison.OrdinalIgnoreCase));
                else if (projects.Count == 1)
                    cboProject.SelectedIndex = 0;

                lblStatus.Text = $"{projects.Count} projeto(s) encontrado(s).";
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Erro: " + ex.Message;
                MessageBox.Show(this, ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { btnLoadProjects.Enabled = true; }
        }

        private async void BtnLoadTeams_Click(object? sender, EventArgs e) => await LoadTeamsAsync();

        private async Task AutoLoadTeamsAsync()
        {
            if (cboProject.SelectedIndex < 0 || string.IsNullOrWhiteSpace(cboProject.Text)) return;
            await LoadTeamsAsync();
        }

        private async Task LoadTeamsAsync()
        {
            if (string.IsNullOrWhiteSpace(cboOrg.Text) || string.IsNullOrWhiteSpace(cboProject.Text))
            {
                MessageBox.Show(this, "Selecione organização e projeto.", "Squads",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var auth = BuildAuthProvider();
            if (auth == null) return;

            btnLoadTeams.Enabled = false;
            lblStatus.Text = "Carregando squads...";
            try
            {
                using var client = new DevOpsClient(auth);
                var teams = await client.GetTeamsAsync(cboOrg.Text, cboProject.Text);
                var current = cboTeam.Text;
                cboTeam.Items.Clear();
                cboTeam.Items.AddRange(teams.Cast<object>().ToArray());
                if (!string.IsNullOrWhiteSpace(current) && teams.Contains(current, StringComparer.OrdinalIgnoreCase))
                    cboTeam.SelectedItem = teams.First(t => string.Equals(t, current, StringComparison.OrdinalIgnoreCase));
                else if (teams.Count == 1)
                    cboTeam.SelectedIndex = 0;

                lblStatus.Text = $"{teams.Count} squad(s) encontrado(s).";
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Erro: " + ex.Message;
                MessageBox.Show(this, ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { btnLoadTeams.Enabled = true; }
        }

        private async void BtnLoadBoards_Click(object? sender, EventArgs e) => await LoadBoardsAsync();

        private async Task OnTeamSelectedAsync()
        {
            if (cboTeam.SelectedIndex < 0 || string.IsNullOrWhiteSpace(cboTeam.Text)) return;
            await LoadTeamAreasAsync();
            await LoadTeamMembersAsync();
            await LoadBoardsAsync();
        }

        private async Task LoadTeamMembersAsync()
        {
            clbAssignees.Items.Clear();
            if (string.IsNullOrWhiteSpace(cboOrg.Text) || string.IsNullOrWhiteSpace(cboProject.Text) || string.IsNullOrWhiteSpace(cboTeam.Text))
                return;
            var auth = BuildAuthProvider(silent: true);
            if (auth == null) return;
            try
            {
                using var client = new DevOpsClient(auth);
                var members = await client.GetTeamMembersAsync(cboOrg.Text, cboProject.Text, cboTeam.Text);

                clbAssignees.Items.Add(UnassignedLabel,
                    _settings.Assignees.Contains(UnassignedLabel, StringComparer.OrdinalIgnoreCase));
                foreach (var name in members)
                {
                    var preChecked = _settings.Assignees.Contains(name, StringComparer.OrdinalIgnoreCase);
                    clbAssignees.Items.Add(name, preChecked);
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Erro ao carregar membros do team: " + ex.Message;
            }
        }

        private void SetAllAssigneesChecked(bool checkedState)
        {
            for (int i = 0; i < clbAssignees.Items.Count; i++)
                clbAssignees.SetItemChecked(i, checkedState);
        }

        private async Task LoadTeamAreasAsync()
        {
            _teamAreas.Clear();
            if (string.IsNullOrWhiteSpace(cboOrg.Text) || string.IsNullOrWhiteSpace(cboProject.Text) || string.IsNullOrWhiteSpace(cboTeam.Text))
                return;
            var auth = BuildAuthProvider(silent: true);
            if (auth == null) return;
            try
            {
                using var client = new DevOpsClient(auth);
                _teamAreas = await client.GetTeamAreasAsync(cboOrg.Text, cboProject.Text, cboTeam.Text);
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Erro ao ler áreas do team: " + ex.Message;
            }
        }

        private async Task LoadBoardsAsync()
        {
            if (string.IsNullOrWhiteSpace(cboOrg.Text) || string.IsNullOrWhiteSpace(cboProject.Text) || string.IsNullOrWhiteSpace(cboTeam.Text))
                return;
            var auth = BuildAuthProvider(silent: true);
            if (auth == null) return;

            btnLoadBoards.Enabled = false;
            lblStatus.Text = "Carregando boards...";
            try
            {
                using var client = new DevOpsClient(auth);
                var boards = await client.GetBoardsAsync(cboOrg.Text, cboProject.Text, cboTeam.Text);
                var current = cboBoard.Text;
                cboBoard.Items.Clear();
                cboBoard.Items.AddRange(boards.Cast<object>().ToArray());
                if (!string.IsNullOrWhiteSpace(current) && boards.Contains(current, StringComparer.OrdinalIgnoreCase))
                    cboBoard.SelectedItem = boards.First(b => string.Equals(b, current, StringComparison.OrdinalIgnoreCase));
                else if (boards.Count == 1)
                    cboBoard.SelectedIndex = 0;

                lblStatus.Text = $"{boards.Count} board(s) encontrado(s).";
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Erro: " + ex.Message;
            }
            finally { btnLoadBoards.Enabled = true; }
        }

        private async Task OnBoardSelectedAsync()
        {
            _boardTypes.Clear();
            clbColumns.Items.Clear();
            if (string.IsNullOrWhiteSpace(cboBoard.Text)) return;
            var auth = BuildAuthProvider(silent: true);
            if (auth == null) return;
            try
            {
                using var client = new DevOpsClient(auth);
                var details = await client.GetBoardDetailsAsync(cboOrg.Text, cboProject.Text, cboTeam.Text, cboBoard.Text);
                _boardTypes = details.WorkItemTypes;

                foreach (var col in details.Columns)
                {
                    var preChecked = _settings.Columns.Contains(col, StringComparer.OrdinalIgnoreCase);
                    clbColumns.Items.Add(col, preChecked);
                }

                lblStatus.Text = details.Columns.Count > 0
                    ? $"Board '{cboBoard.Text}': {details.Columns.Count} coluna(s). Tipos: {string.Join(", ", _boardTypes)}"
                    : $"Board '{cboBoard.Text}' selecionado (sem colunas detectadas).";
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Erro ao ler board: " + ex.Message;
            }
        }

        private void SetAllColumnsChecked(bool checkedState)
        {
            for (int i = 0; i < clbColumns.Items.Count; i++)
                clbColumns.SetItemChecked(i, checkedState);
        }

        private async void BtnStart_Click(object? sender, EventArgs e)
        {
            if (!ValidateAllFields()) return;
            SaveUiIntoSettings();

            _firstRun = true;
            _knownIds.Clear();

            btnStart.Enabled = false;
            btnStop.Enabled = true;
            ToggleConfigEnabled(false);

            pollTimer.Interval = (int)nudInterval.Value * 60 * 1000;
            pollTimer.Start();

            await CheckOnceAsync(announceFirstRun: false);

            if (chkStartMinimized.Checked)
                WindowState = FormWindowState.Minimized;
        }

        private void BtnStop_Click(object? sender, EventArgs e)
        {
            pollTimer.Stop();
            btnStart.Enabled = true;
            btnStop.Enabled = false;
            ToggleConfigEnabled(true);
            lblStatus.Text = "Parado.";
        }

        private async void PollTimer_Tick(object? sender, EventArgs e)
            => await CheckOnceAsync(announceFirstRun: false);

        private async Task CheckOnceAsync(bool announceFirstRun)
        {
            if (!ValidateAllFields(silent: true)) return;

            var auth = BuildAuthProvider(silent: true);
            if (auth == null) return;

            btnCheckNow.Enabled = false;
            try
            {
                using var client = new DevOpsClient(auth);
                // Manual override (Tipo) wins; otherwise use types from the selected Board
                IEnumerable<string>? types = null;
                if (!string.IsNullOrWhiteSpace(cboItemType.Text))
                    types = new[] { cboItemType.Text.Trim() };
                else if (_boardTypes.Count > 0)
                    types = _boardTypes;

                // Also make sure areas are loaded (first run after settings restore)
                if (_teamAreas.Count == 0)
                    await LoadTeamAreasAsync();

                var columns = clbColumns.CheckedItems.Cast<object>().Select(o => o.ToString() ?? "").Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
                var items = await client.GetItemsInBoardColumnsAsync(
                    cboOrg.Text, cboProject.Text, cboTeam.Text, columns, types, _teamAreas);

                items = ApplyAssigneeFilter(items);

                RenderItems(items);

                var currentIds = items.Select(i => i.Id).ToHashSet();
                var newItems = items.Where(i => !_knownIds.Contains(i.Id)).ToList();

                if (_firstRun)
                {
                    _firstRun = false;
                    _knownIds = currentIds;
                    var colsDesc = string.Join(", ", columns);
                    lblStatus.Text = $"{items.Count} item(ns) agora em [{colsDesc}]. Monitorando... ({DateTime.Now:HH:mm:ss})";
                    if (announceFirstRun && items.Count > 0)
                        ShowNotification(items, columns);
                    return;
                }

                _knownIds = currentIds;

                if (newItems.Count > 0)
                    ShowNotification(newItems, columns);

                lblStatus.Text = $"{items.Count} item(ns) nas colunas monitoradas. {newItems.Count} novo(s). Último check: {DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Erro no check ({DateTime.Now:HH:mm:ss}): {ex.Message}";
            }
            finally { btnCheckNow.Enabled = true; }
        }

        private List<WorkItemInfo> ApplyAssigneeFilter(List<WorkItemInfo> items)
        {
            var total = clbAssignees.Items.Count;
            var checkedCount = clbAssignees.CheckedItems.Count;
            // Nothing checked OR all checked → no filter
            if (checkedCount == 0 || checkedCount == total) return items;

            var checks = clbAssignees.CheckedItems.Cast<object>().Select(o => o.ToString() ?? "").ToList();
            var includeUnassigned = checks.Contains(UnassignedLabel, StringComparer.OrdinalIgnoreCase);
            var specific = checks
                .Where(c => !string.Equals(c, UnassignedLabel, StringComparison.OrdinalIgnoreCase))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            return items.Where(i =>
                (includeUnassigned && string.IsNullOrWhiteSpace(i.AssignedTo))
                || specific.Contains(i.AssignedTo)
            ).ToList();
        }

        private void RenderItems(List<WorkItemInfo> items)
        {
            lvItems.BeginUpdate();
            lvItems.Items.Clear();
            foreach (var it in items)
            {
                var lvi = new ListViewItem(it.Id.ToString());
                lvi.SubItems.Add(it.Type);
                lvi.SubItems.Add(it.BoardColumn);
                lvi.SubItems.Add(it.Title);
                lvi.SubItems.Add(it.AssignedTo);
                lvi.Tag = it.Url;
                lvItems.Items.Add(lvi);
            }
            lvItems.EndUpdate();
        }

        private void ShowNotification(List<WorkItemInfo> items, List<string> columns)
        {
            PlayAlertSound();

            var label = columns.Count == 1 ? columns[0] : string.Join(", ", columns);
            if (notifyIcon.Visible)
            {
                var titles = string.Join("\n", items.Take(3).Select(i => $"#{i.Id} {i.Title}"));
                notifyIcon.ShowBalloonTip(5000, $"{items.Count} novo(s) em [{label}]",
                    titles, ToolTipIcon.Info);
            }

            using var popup = new NotificationForm(items, label);
            popup.ShowDialog(this);
        }

        private static System.Windows.Media.MediaPlayer? _mp3Player;

        private static void PlayAlertSound()
        {
            try
            {
                var mp3 = Path.Combine(AppContext.BaseDirectory, "Media", "fahhhhhhhhhhhhhh.mp3");
                if (File.Exists(mp3))
                {
                    _mp3Player ??= new System.Windows.Media.MediaPlayer();
                    _mp3Player.Open(new Uri(mp3, UriKind.Absolute));
                    _mp3Player.Position = TimeSpan.Zero;
                    _mp3Player.Play();
                    return;
                }
            }
            catch { }
            try { SystemSounds.Exclamation.Play(); } catch { }
        }

        private void LvItems_DoubleClick(object? sender, EventArgs e)
        {
            if (lvItems.SelectedItems.Count == 0) return;
            if (lvItems.SelectedItems[0].Tag is string url)
            {
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
                catch { }
            }
        }

        private void ToggleConfigEnabled(bool enabled)
        {
            btnLogin.Enabled = enabled;
            btnLogout.Enabled = enabled && _interactive.IsSignedIn;
            cboOrg.Enabled = enabled;
            btnLoadOrgs.Enabled = enabled;
            cboProject.Enabled = enabled;
            btnLoadProjects.Enabled = enabled;
            cboTeam.Enabled = enabled;
            btnLoadTeams.Enabled = enabled;
            cboBoard.Enabled = enabled;
            btnLoadBoards.Enabled = enabled;
            clbColumns.Enabled = enabled;
            btnColumnsAll.Enabled = enabled;
            btnColumnsNone.Enabled = enabled;
            clbAssignees.Enabled = enabled;
            btnAssigneesAll.Enabled = enabled;
            btnAssigneesNone.Enabled = enabled;
            cboItemType.Enabled = enabled;
            nudInterval.Enabled = enabled;
        }

        private bool ValidateAllFields(bool silent = false)
        {
            if (!_interactive.IsSignedIn)
            {
                if (!silent) Warn("Faça login no DevOps primeiro.");
                return false;
            }
            if (string.IsNullOrWhiteSpace(cboOrg.Text)) { if (!silent) Warn("Selecione a organização."); return false; }
            if (string.IsNullOrWhiteSpace(cboProject.Text)) { if (!silent) Warn("Selecione o projeto."); return false; }
            if (string.IsNullOrWhiteSpace(cboTeam.Text)) { if (!silent) Warn("Selecione o squad/team."); return false; }
            if (clbColumns.CheckedItems.Count == 0) { if (!silent) Warn("Marque ao menos uma coluna para monitorar."); return false; }
            return true;
        }

        private void Warn(string msg)
            => MessageBox.Show(this, msg, "Campo obrigatório", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
