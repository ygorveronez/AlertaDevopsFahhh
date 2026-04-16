using System.Diagnostics;
using System.IO;
using AlertaDevopsFahhhh.Frm.Services;

namespace AlertaDevopsFahhhh.Frm;

public class NotificationForm : Form
{
    private readonly List<WorkItemInfo> _items;

    public NotificationForm(IEnumerable<WorkItemInfo> newItems, string columnName)
    {
        _items = newItems.ToList();

        Text = "🔔 Novo item em " + columnName;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        TopMost = true;
        ShowInTaskbar = true;
        Size = new Size(720, 640);
        BackColor = Color.White;

        var header = new Label
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Color.FromArgb(196, 30, 58),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 14F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Text = $"{_items.Count} item(ns) em \"{columnName}\""
        };

        var memePath = Path.Combine(AppContext.BaseDirectory, "Media", "fahhh-meme-fahhhh.png");
        var meme = new PictureBox
        {
            Dock = DockStyle.Top,
            Height = 220,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Black
        };
        try
        {
            if (File.Exists(memePath))
                meme.Image = Image.FromFile(memePath);
        }
        catch { }

        var list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            Font = new Font("Segoe UI", 10F)
        };
        list.Columns.Add("ID", 70);
        list.Columns.Add("Tipo", 80);
        list.Columns.Add("Coluna", 130);
        list.Columns.Add("Título", 280);
        list.Columns.Add("Responsável", 110);

        foreach (var it in _items)
        {
            var lvi = new ListViewItem(it.Id.ToString());
            lvi.SubItems.Add(it.Type);
            lvi.SubItems.Add(it.BoardColumn);
            lvi.SubItems.Add(it.Title);
            lvi.SubItems.Add(it.AssignedTo);
            lvi.Tag = it.Url;
            list.Items.Add(lvi);
        }
        list.DoubleClick += (_, _) =>
        {
            if (list.SelectedItems.Count > 0 && list.SelectedItems[0].Tag is string url)
                OpenUrl(url);
        };

        var panel = new Panel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(10) };
        var btnOpenAll = new Button
        {
            Text = "Abrir todos no DevOps",
            Dock = DockStyle.Left,
            Width = 180,
            Height = 34,
            BackColor = Color.FromArgb(0, 120, 212),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnOpenAll.Click += (_, _) =>
        {
            foreach (var it in _items) OpenUrl(it.Url);
        };

        var btnClose = new Button
        {
            Text = "OK",
            Dock = DockStyle.Right,
            Width = 100,
            Height = 34,
            DialogResult = DialogResult.OK
        };
        btnClose.Click += (_, _) => Close();

        panel.Controls.Add(btnClose);
        panel.Controls.Add(btnOpenAll);

        Controls.Add(list);
        Controls.Add(panel);
        Controls.Add(meme);
        Controls.Add(header);

        AcceptButton = btnClose;
    }

    private static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch { }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();
        BringToFront();
    }
}
