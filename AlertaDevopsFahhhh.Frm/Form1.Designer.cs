namespace AlertaDevopsFahhhh.Frm
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private Button btnLogin = null!;
        private Button btnLogout = null!;
        private Label lblAuthUser = null!;

        private ComboBox cboOrg = null!;
        private Button btnLoadOrgs = null!;
        private ComboBox cboProject = null!;
        private Button btnLoadProjects = null!;
        private ComboBox cboTeam = null!;
        private Button btnLoadTeams = null!;
        private ComboBox cboBoard = null!;
        private Button btnLoadBoards = null!;

        private CheckedListBox clbColumns = null!;
        private Button btnColumnsAll = null!;
        private Button btnColumnsNone = null!;
        private CheckedListBox clbAssignees = null!;
        private Button btnAssigneesAll = null!;
        private Button btnAssigneesNone = null!;
        private ComboBox cboItemType = null!;
        private NumericUpDown nudInterval = null!;

        private Button btnStart = null!;
        private Button btnStop = null!;
        private Button btnCheckNow = null!;

        private Label lblStatus = null!;
        private ListView lvItems = null!;
        private System.Windows.Forms.Timer pollTimer = null!;
        private CheckBox chkStartMinimized = null!;
        private NotifyIcon notifyIcon = null!;

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(900, 890);
            Text = "Alerta DevOps — Aguardando Merge";
            Font = new Font("Segoe UI", 9F);
            MinimumSize = new Size(820, 830);
            ShowIcon = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(12)
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            root.Controls.Add(BuildAuthGroup(), 0, 0);
            root.Controls.Add(BuildMonitoringGroup(), 0, 1);
            root.Controls.Add(BuildActionsPanel(), 0, 2);
            root.Controls.Add(BuildStatusGroup(), 0, 3);

            Controls.Add(root);

            pollTimer = new System.Windows.Forms.Timer(components);
            pollTimer.Tick += PollTimer_Tick;

            notifyIcon = new NotifyIcon(components)
            {
                Icon = Icon ?? SystemIcons.Information,
                Text = "Alerta DevOps",
                Visible = false
            };
            notifyIcon.DoubleClick += (_, _) => { Show(); WindowState = FormWindowState.Normal; BringToFront(); };

            Resize += (_, _) =>
            {
                if (WindowState == FormWindowState.Minimized && chkStartMinimized.Checked)
                {
                    Hide();
                    notifyIcon.Visible = true;
                }
            };
        }

        private GroupBox BuildAuthGroup()
        {
            var gb = new GroupBox { Text = "Autenticação", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10) };
            var tl = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 4, AutoSize = true };
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));

            btnLogin = MakeButton("Login no DevOps", Color.FromArgb(0, 120, 212), Color.White);
            btnLogin.Click += BtnLogin_Click;

            btnLogout = MakeButton("Logout", Color.FromArgb(90, 90, 90), Color.White);
            btnLogout.Click += BtnLogout_Click;
            btnLogout.Enabled = false;

            lblAuthUser = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "Não autenticado.",
                Font = new Font("Segoe UI", 9F, FontStyle.Italic),
                ForeColor = Color.DimGray
            };

            tl.Controls.Add(new Label { Text = "Conta:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            tl.Controls.Add(lblAuthUser, 1, 0);
            tl.Controls.Add(btnLogin, 2, 0);
            tl.Controls.Add(btnLogout, 3, 0);

            tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            gb.Controls.Add(tl);
            return gb;
        }

        private GroupBox BuildMonitoringGroup()
        {
            var gb = new GroupBox { Text = "Monitoramento", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10) };
            var tl = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 4, AutoSize = true };
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            tl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));

            cboOrg = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
            cboOrg.SelectedIndexChanged += async (_, _) => await AutoLoadProjectsAsync();
            btnLoadOrgs = MakeButton("Carregar Orgs", Color.FromArgb(90, 90, 90), Color.White);
            btnLoadOrgs.Click += BtnLoadOrgs_Click;

            cboProject = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
            cboProject.SelectedIndexChanged += async (_, _) => await AutoLoadTeamsAsync();
            btnLoadProjects = MakeButton("Carregar Projetos", Color.FromArgb(90, 90, 90), Color.White);
            btnLoadProjects.Click += BtnLoadProjects_Click;

            cboTeam = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
            cboTeam.SelectedIndexChanged += async (_, _) => await OnTeamSelectedAsync();
            btnLoadTeams = MakeButton("Carregar Teams", Color.FromArgb(90, 90, 90), Color.White);
            btnLoadTeams.Click += BtnLoadTeams_Click;

            cboBoard = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
            cboBoard.SelectedIndexChanged += async (_, _) => await OnBoardSelectedAsync();
            btnLoadBoards = MakeButton("Carregar Boards", Color.FromArgb(90, 90, 90), Color.White);
            btnLoadBoards.Click += BtnLoadBoards_Click;

            clbColumns = new CheckedListBox
            {
                Dock = DockStyle.Fill,
                CheckOnClick = true,
                IntegralHeight = false,
                BorderStyle = BorderStyle.FixedSingle
            };
            btnColumnsAll = MakeButton("Todas", Color.FromArgb(90, 90, 90), Color.White);
            btnColumnsAll.Click += (_, _) => SetAllColumnsChecked(true);
            btnColumnsNone = MakeButton("Nenhuma", Color.FromArgb(90, 90, 90), Color.White);
            btnColumnsNone.Click += (_, _) => SetAllColumnsChecked(false);

            clbAssignees = new CheckedListBox
            {
                Dock = DockStyle.Fill,
                CheckOnClick = true,
                IntegralHeight = false,
                BorderStyle = BorderStyle.FixedSingle
            };
            btnAssigneesAll = MakeButton("Todos", Color.FromArgb(90, 90, 90), Color.White);
            btnAssigneesAll.Click += (_, _) => SetAllAssigneesChecked(true);
            btnAssigneesNone = MakeButton("Nenhum", Color.FromArgb(90, 90, 90), Color.White);
            btnAssigneesNone.Click += (_, _) => SetAllAssigneesChecked(false);

            cboItemType = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
            cboItemType.Items.AddRange(new object[] { "", "Bug", "User Story", "Task", "Feature" });

            nudInterval = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 1, Maximum = 1440, Value = 5 };

            int r = 0;
            tl.Controls.Add(new Label { Text = "Organização:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, r);
            tl.Controls.Add(cboOrg, 1, r);
            tl.SetColumnSpan(cboOrg, 2);
            tl.Controls.Add(btnLoadOrgs, 3, r);
            r++;

            tl.Controls.Add(new Label { Text = "Projeto:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, r);
            tl.Controls.Add(cboProject, 1, r);
            tl.SetColumnSpan(cboProject, 2);
            tl.Controls.Add(btnLoadProjects, 3, r);
            r++;

            tl.Controls.Add(new Label { Text = "Team:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, r);
            tl.Controls.Add(cboTeam, 1, r);
            tl.SetColumnSpan(cboTeam, 2);
            tl.Controls.Add(btnLoadTeams, 3, r);
            r++;

            tl.Controls.Add(new Label { Text = "Board (Squad):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, r);
            tl.Controls.Add(cboBoard, 1, r);
            tl.SetColumnSpan(cboBoard, 2);
            tl.Controls.Add(btnLoadBoards, 3, r);
            r++;

            // "Colunas:" label at top-left; CheckedListBox spans cols 1-2; right column holds the two helper buttons stacked
            tl.Controls.Add(new Label { Text = "Colunas:", Dock = DockStyle.Top, TextAlign = ContentAlignment.TopLeft, AutoSize = false, Height = 20 }, 0, r);
            tl.Controls.Add(clbColumns, 1, r);
            tl.SetColumnSpan(clbColumns, 2);
            var colsBtnStack = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                Dock = DockStyle.Fill,
                WrapContents = false,
                Padding = new Padding(0)
            };
            btnColumnsAll.Width = 155; btnColumnsAll.Margin = new Padding(0, 0, 0, 4);
            btnColumnsNone.Width = 155; btnColumnsNone.Margin = new Padding(0, 0, 0, 0);
            colsBtnStack.Controls.Add(btnColumnsAll);
            colsBtnStack.Controls.Add(btnColumnsNone);
            tl.Controls.Add(colsBtnStack, 3, r);
            r++;

            tl.Controls.Add(new Label { Text = "Responsáveis:", Dock = DockStyle.Top, TextAlign = ContentAlignment.TopLeft, AutoSize = false, Height = 20 }, 0, r);
            tl.Controls.Add(clbAssignees, 1, r);
            tl.SetColumnSpan(clbAssignees, 2);
            var assigneesBtnStack = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                Dock = DockStyle.Fill,
                WrapContents = false,
                Padding = new Padding(0)
            };
            btnAssigneesAll.Width = 155; btnAssigneesAll.Margin = new Padding(0, 0, 0, 4);
            btnAssigneesNone.Width = 155; btnAssigneesNone.Margin = new Padding(0, 0, 0, 0);
            assigneesBtnStack.Controls.Add(btnAssigneesAll);
            assigneesBtnStack.Controls.Add(btnAssigneesNone);
            tl.Controls.Add(assigneesBtnStack, 3, r);
            r++;

            tl.Controls.Add(new Label { Text = "Intervalo (min):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, r);
            tl.Controls.Add(nudInterval, 1, r);
            tl.Controls.Add(new Label { Text = "Tipo (opc.):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight }, 2, r);
            tl.Controls.Add(cboItemType, 3, r);
            r++;

            chkStartMinimized = new CheckBox { Text = "Minimizar para bandeja ao iniciar", Dock = DockStyle.Fill, AutoSize = true };
            tl.Controls.Add(chkStartMinimized, 1, r);
            tl.SetColumnSpan(chkStartMinimized, 3);
            r++;

            tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); // Org
            tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); // Project
            tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); // Team
            tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); // Board
            tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 130)); // Columns
            tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 130)); // Assignees
            tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); // Interval + Type
            tl.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); // Minimized checkbox

            gb.Controls.Add(tl);
            return gb;
        }

        private Panel BuildActionsPanel()
        {
            var p = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 6, 0, 6) };

            btnStart = MakeButton("▶  Iniciar Monitoramento", Color.FromArgb(16, 124, 16), Color.White);
            btnStart.Width = 220; btnStart.Height = 34; btnStart.Left = 0; btnStart.Top = 6;
            btnStart.Click += BtnStart_Click;

            btnStop = MakeButton("■  Parar", Color.FromArgb(196, 30, 58), Color.White);
            btnStop.Width = 120; btnStop.Height = 34; btnStop.Left = 230; btnStop.Top = 6;
            btnStop.Enabled = false;
            btnStop.Click += BtnStop_Click;

            btnCheckNow = MakeButton("↻  Checar agora", Color.FromArgb(90, 90, 90), Color.White);
            btnCheckNow.Width = 160; btnCheckNow.Height = 34; btnCheckNow.Left = 360; btnCheckNow.Top = 6;
            btnCheckNow.Click += async (_, _) => await CheckOnceAsync(announceFirstRun: true);

            p.Controls.Add(btnStart);
            p.Controls.Add(btnStop);
            p.Controls.Add(btnCheckNow);
            return p;
        }

        private GroupBox BuildStatusGroup()
        {
            var gb = new GroupBox { Text = "Itens na coluna", Dock = DockStyle.Fill, Padding = new Padding(10) };

            lblStatus = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "Parado.",
                Font = new Font("Segoe UI", 9F, FontStyle.Italic)
            };

            lvItems = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true
            };
            lvItems.Columns.Add("ID", 70);
            lvItems.Columns.Add("Tipo", 90);
            lvItems.Columns.Add("Coluna", 150);
            lvItems.Columns.Add("Título", 380);
            lvItems.Columns.Add("Responsável", 180);
            lvItems.DoubleClick += LvItems_DoubleClick;

            gb.Controls.Add(lvItems);
            gb.Controls.Add(lblStatus);
            return gb;
        }

        private static Button MakeButton(string text, Color bg, Color fg)
        {
            return new Button
            {
                Text = text,
                BackColor = bg,
                ForeColor = fg,
                FlatStyle = FlatStyle.Flat,
                Height = 30,
                UseVisualStyleBackColor = false
            };
        }
    }
}
