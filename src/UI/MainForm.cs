using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WiFiManager
{
    public sealed class MainForm : Form
    {
        // ---- Palette PHTech.it (navy + azzurro accento) ----------------------
        private static readonly Color CBg      = Color.FromArgb(242, 244, 247);  // grigio chiaro sezioni
        private static readonly Color CHeader  = Color.FromArgb(11, 42, 74);     // navy hero
        private static readonly Color CNavy    = Color.FromArgb(8, 31, 56);      // navy scuro
        private static readonly Color CText    = Color.FromArgb(26, 34, 48);     // testo scuro
        private static readonly Color CSub     = Color.FromArgb(183, 199, 216);  // testo chiaro su navy
        private static readonly Color CBlue    = Color.FromArgb(28, 164, 226);   // azzurro accento PHTech
        private static readonly Color CGreen   = Color.FromArgb(46, 160, 67);    // semantico: successo
        private static readonly Color CRed     = Color.FromArgb(224, 49, 49);    // semantico: errore
        private static readonly Color CAmber   = Color.FromArgb(240, 170, 60);   // semantico: avviso
        private static readonly Color CGray    = Color.FromArgb(107, 114, 128);  // testo muted
        private static readonly Color CRowAlt  = Color.FromArgb(247, 249, 252);

        // ---- Controlli -------------------------------------------------------
        private ListView _list;
        private RichTextBox _log;
        private TextBox _folder;
        private TextBox _filter;
        private CheckBox _showPwd;
        private Label _countLabel;
        private Label _statusLabel;
        private ProgressBar _progress;
        private readonly List<Button> _opButtons = new List<Button>();

        private List<WifiProfile> _all = new List<WifiProfile>();
        // Reti spuntate, per nome: sopravvivono a filtro, mostra password e aggiornamento.
        private readonly HashSet<string> _checked = new HashSet<string>(StringComparer.Ordinal);
        private bool _rendering;
        private bool _busy;
        private HelpForm _help;
        private Rectangle _lastBounds;
        private FormWindowState _lastState;
        private string _lastFilter = "";
        private AppSettings _settings = new AppSettings();

        /// <summary>True se la finestra si e' chiusa per essere ricreata in un'altra lingua.</summary>
        public bool LanguageChanged { get; private set; }

        public MainForm(MainForm previous = null)
        {
            _settings = AppSettings.Load();
            L.Set(_settings.Language);
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            // Layout progettato a 96 DPI: WinForms lo riscala sugli schermi ad alta risoluzione.
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            BuildUi();
            ResumeLayout(false);
            PerformLayout();
            ApplySettings();
            if (previous != null) RestoreFrom(previous);
            KeyPreview = true;
            KeyDown += OnKeyDown;
            FormClosing += OnFormClosing;
            Load += async (s, e) => await LoadProfilesAsync();
        }

        // Dopo un cambio lingua: stessa posizione, filtro e spunte di prima.
        private void RestoreFrom(MainForm previous)
        {
            StartPosition = FormStartPosition.Manual;
            Bounds = previous._lastBounds;
            WindowState = previous._lastState;
            _checked.UnionWith(previous._checked);
            _filter.Text = previous._lastFilter;
        }

        private void ChangeLanguage(string language)
        {
            if (_busy || language == _settings.Language) return;
            _settings.Language = language;
            _lastState = WindowState;
            _lastBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            _lastFilter = _filter.Text;
            LanguageChanged = true;
            Close();
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            // Non interrompere a meta' un export/import (dura pochi istanti)
            if (_busy && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; return; }
            SaveSettings();
        }

        private void ApplySettings()
        {
            if (!string.IsNullOrWhiteSpace(_settings.BackupFolder))
                _folder.Text = _settings.BackupFolder;
            _showPwd.Checked = _settings.ShowPasswords;
            if (_settings.WindowWidth >= MinimumSize.Width && _settings.WindowHeight >= MinimumSize.Height)
                Size = new Size(_settings.WindowWidth, _settings.WindowHeight);
        }

        private void SaveSettings()
        {
            _settings.BackupFolder = _folder.Text.Trim();
            _settings.ShowPasswords = _showPwd.Checked;
            if (WindowState == FormWindowState.Normal)
            {
                _settings.WindowWidth = Width;
                _settings.WindowHeight = Height;
            }
            _settings.Save();
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.F) { _filter.Focus(); _filter.SelectAll(); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.A && _list.Focused) { SetAllChecked(true); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.C && _list.Focused) { CopyPassword(); e.Handled = true; }
        }

        // =====================================================================
        //  Costruzione interfaccia
        // =====================================================================
        private void BuildUi()
        {
            Text = "Windows WiFi Migrator Tool (WWMT)  " + AppInfo.Version + L.T("  —  Esporta / Importa profili Wi-Fi", "  —  Export / Import Wi-Fi profiles");
            BackColor = CBg;
            Font = new Font("Segoe UI", 9f);
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(960, 680);
            MinimumSize = new Size(820, 560);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 7,
                BackColor = CBg,
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));   // header
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));   // toolbar
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));   // filtro
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // lista
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));   // cartella
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));  // log
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));   // status
            Controls.Add(root);

            root.Controls.Add(BuildHeader(), 0, 0);
            root.Controls.Add(BuildToolbar(), 0, 1);
            root.Controls.Add(BuildFilterRow(), 0, 2);
            root.Controls.Add(BuildList(), 0, 3);
            root.Controls.Add(BuildFolderRow(), 0, 4);
            root.Controls.Add(BuildLog(), 0, 5);
            root.Controls.Add(BuildStatusBar(), 0, 6);

            // La MenuStrip va aggiunta per ultima: cosi' viene ancorata in alto e
            // il pannello root (Dock.Fill) occupa lo spazio sottostante.
            var menu = BuildMenu();
            Controls.Add(menu);
            MainMenuStrip = menu;
        }

        private MenuStrip BuildMenu()
        {
            var menu = new MenuStrip { BackColor = Color.White, Padding = new Padding(6, 2, 0, 2) };

            var file = new ToolStripMenuItem("&File");
            file.DropDownItems.Add(MenuItem(L.T("📤  Esporta selezionati", "📤  Export selected"), () => _ = ExportAsync(false)));
            file.DropDownItems.Add(MenuItem(L.T("📦  Esporta tutti", "📦  Export all"), () => _ = ExportAsync(true)));
            file.DropDownItems.Add(MenuItem(L.T("📥  Importa da cartella…", "📥  Import from folder…"), () => _ = ImportAsync()));
            file.DropDownItems.Add(new ToolStripSeparator());
            file.DropDownItems.Add(MenuItem(L.T("Esci", "Exit"), Close));

            var tools = new ToolStripMenuItem(L.T("&Strumenti", "&Tools"));
            var refresh = MenuItem(L.T("🔄  Aggiorna", "🔄  Refresh"), () => _ = LoadProfilesAsync());
            refresh.ShortcutKeys = Keys.F5;
            tools.DropDownItems.Add(refresh);
            var qr = MenuItem(L.T("📱  Mostra QR rete selezionata", "📱  Show QR of selected network"), ShowQr);
            qr.ShortcutKeys = Keys.Control | Keys.Q;
            tools.DropDownItems.Add(qr);
            tools.DropDownItems.Add(MenuItem(L.T("📋  Copia password   (Ctrl+C)", "📋  Copy password   (Ctrl+C)"), CopyPassword));
            tools.DropDownItems.Add(new ToolStripSeparator());
            var rep = MenuItem(L.T("📄  Genera report HTML…", "📄  Create HTML report…"), GenerateReport);
            rep.ShortcutKeys = Keys.Control | Keys.R;
            tools.DropDownItems.Add(rep);
            tools.DropDownItems.Add(new ToolStripSeparator());
            tools.DropDownItems.Add(MenuItem(L.T("🗑  Elimina backup ora…", "🗑  Delete backup now…"), DeleteBackupNow));
            tools.DropDownItems.Add(MenuItem(L.T("Apri cartella dei log", "Open log folder"), OpenLogFolder));

            var help = new ToolStripMenuItem(L.T("&Aiuto", "&Help"));
            var guide = MenuItem(L.T("📖  Guida rapida", "📖  Quick guide"), ShowHelp);
            guide.ShortcutKeys = Keys.F1;
            help.DropDownItems.Add(guide);
            help.DropDownItems.Add(new ToolStripSeparator());
            help.DropDownItems.Add(MenuItem(L.T("Informazioni su WWMT…", "About WWMT…"), ShowAbout));

            menu.Items.Add(file);
            menu.Items.Add(tools);
            menu.Items.Add(BuildLanguageMenu());
            menu.Items.Add(help);
            return menu;
        }

        private ToolStripMenuItem BuildLanguageMenu()
        {
            var lang = new ToolStripMenuItem(L.T("&Lingua", "&Language"));
            void Add(string text, string code)
            {
                var mi = MenuItem(text, () => ChangeLanguage(code));
                mi.Checked = (_settings.Language ?? "") == code;
                lang.DropDownItems.Add(mi);
            }
            Add("Italiano", "it");
            Add("English", "en");
            lang.DropDownItems.Add(new ToolStripSeparator());
            Add(L.T("Come Windows", "Same as Windows"), "");
            return lang;
        }

        private static ToolStripMenuItem MenuItem(string text, Action onClick)
        {
            var mi = new ToolStripMenuItem(text);
            mi.Click += (s, e) => onClick();
            return mi;
        }

        private Control BuildHeader()
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = CHeader };
            var title = new Label
            {
                Text = "📡  Windows WiFi Migrator Tool (WWMT)",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 12),
            };
            var sub = new Label
            {
                Text = L.T("Migra i profili Wi-Fi (SSID + password) da un PC Windows a un altro", "Migrate Wi-Fi profiles (SSID + password) from one Windows PC to another"),
                ForeColor = CSub,
                Font = new Font("Segoe UI", 9f),
                AutoSize = true,
                Location = new Point(21, 46),
            };
            var credit = new Label
            {
                Text = AppInfo.Version + " (" + AppInfo.Date + ")  •  PHTech.it",
                ForeColor = CSub,
                Font = new Font("Segoe UI", 8.25f),
                AutoSize = true,
            };
            p.Controls.Add(title);
            p.Controls.Add(sub);
            p.Controls.Add(credit);
            // Crediti ancorati in basso a destra dell'header (riposizionati al resize)
            void PlaceCredit() => credit.Location = new Point(p.Width - credit.Width - 18, 48);
            p.Resize += (s, e) => PlaceCredit();
            credit.SizeChanged += (s, e) => PlaceCredit();
            PlaceCredit();
            return p;
        }

        private Control BuildToolbar()
        {
            var flp = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CBg,
                Padding = new Padding(12, 8, 12, 4),
                WrapContents = false,
            };
            flp.Controls.Add(MakeButton(L.T("🔄  Aggiorna", "🔄  Refresh"), CGray, async (s, e) => await LoadProfilesAsync(), 130));
            flp.Controls.Add(MakeButton(L.T("📤  Esporta selezionati", "📤  Export selected"), CBlue, async (s, e) => await ExportAsync(false), 190));
            flp.Controls.Add(MakeButton(L.T("📦  Esporta tutti", "📦  Export all"), CNavy, async (s, e) => await ExportAsync(true), 160));
            flp.Controls.Add(MakeButton(L.T("📥  Importa da cartella", "📥  Import from folder"), CBlue, async (s, e) => await ImportAsync(), 190));
            return flp;
        }

        private Control BuildFilterRow()
        {
            var flp = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CBg,
                Padding = new Padding(12, 2, 12, 6),
                WrapContents = false,
            };

            var lbl = new Label
            {
                Text = "🔍",
                AutoSize = true,
                Font = new Font("Segoe UI", 11f),
                ForeColor = CGray,
                Margin = new Padding(0, 6, 4, 0),
            };
            _filter = new TextBox
            {
                Width = 240,
                Font = new Font("Segoe UI", 10f),
                Margin = new Padding(0, 4, 10, 0),
            };
            _filter.TextChanged += (s, e) => RenderList();
            NativeUi.SetPlaceholder(_filter, L.T("Filtra per nome rete...", "Filter by network name..."));

            _showPwd = new CheckBox
            {
                Text = L.T("👁  Mostra password", "👁  Show passwords"),
                AutoSize = true,
                ForeColor = CText,
                Font = new Font("Segoe UI", 9.5f),
                Margin = new Padding(6, 6, 14, 0),
            };
            _showPwd.CheckedChanged += (s, e) => RenderList();

            flp.Controls.Add(lbl);
            flp.Controls.Add(_filter);
            flp.Controls.Add(MakeMiniButton(L.T("✔ Tutti", "✔ All"), (s, e) => SetAllChecked(true)));
            flp.Controls.Add(MakeMiniButton(L.T("✖ Nessuno", "✖ None"), (s, e) => SetAllChecked(false)));
            flp.Controls.Add(_showPwd);
            flp.Controls.Add(MakeMiniButton(L.T("📋 Copia password", "📋 Copy password"), (s, e) => CopyPassword()));
            flp.Controls.Add(MakeMiniButton(L.T("📱 QR rete", "📱 Network QR"), (s, e) => ShowQr()));
            return flp;
        }

        private Control BuildList()
        {
            _list = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                CheckBoxes = true,
                GridLines = false,
                MultiSelect = false,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                BackColor = Color.White,
                ForeColor = CText,
                Font = new Font("Segoe UI", 9.5f),
                BorderStyle = BorderStyle.FixedSingle,
            };
            _list.Columns.Add(L.T("Rete (SSID)", "Network (SSID)"), 300);
            _list.Columns.Add(L.T("Sicurezza", "Security"), 170);
            _list.Columns.Add("Password", 360);
            _list.ItemChecked += OnItemChecked;

            var wrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 12, 0), BackColor = CBg };
            wrap.Controls.Add(_list);
            return wrap;
        }

        private Control BuildFolderRow()
        {
            var t = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                BackColor = CBg,
                Padding = new Padding(12, 4, 12, 4),
            };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));

            var lbl = new Label
            {
                Text = L.T("Cartella:", "Folder:"),
                AutoSize = true,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = CText,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Margin = new Padding(0, 0, 10, 0),
            };
            _folder = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5f),
                Margin = new Padding(0, 6, 8, 0),
                Text = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "WiFi-Backup"),
            };
            var browse = MakeMiniButton(L.T("📁 Sfoglia", "📁 Browse"), (s, e) => BrowseFolder());
            browse.AutoSize = false;          // AutoSize + Dock=Fill nascondeva il testo
            browse.Dock = DockStyle.Fill;
            browse.Margin = new Padding(0, 4, 4, 4);
            var open = MakeMiniButton(L.T("↗ Apri", "↗ Open"), (s, e) => OpenFolder());
            open.AutoSize = false;            // idem
            open.Dock = DockStyle.Fill;
            open.Margin = new Padding(0, 4, 4, 4);

            var del = MakeMiniButton(L.T("🗑 Elimina backup", "🗑 Delete backup"), (s, e) => DeleteBackupNow());
            del.AutoSize = false;
            del.Dock = DockStyle.Fill;
            del.Margin = new Padding(0, 4, 0, 4);
            del.ForeColor = CRed;

            t.Controls.Add(lbl, 0, 0);
            t.Controls.Add(_folder, 1, 0);
            t.Controls.Add(browse, 2, 0);
            t.Controls.Add(open, 3, 0);
            t.Controls.Add(del, 4, 0);
            return t;
        }

        private Control BuildLog()
        {
            _log = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Color.FromArgb(12, 32, 52),
                ForeColor = Color.FromArgb(214, 226, 238),
                Font = new Font("Consolas", 9f),
                BorderStyle = BorderStyle.None,
                DetectUrls = false,
            };
            var wrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 2, 12, 6), BackColor = CBg };
            wrap.Controls.Add(_log);
            return wrap;
        }

        private Control BuildStatusBar()
        {
            var t = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.FromArgb(229, 238, 247),
                Margin = Padding.Empty,
            };
            // Senza stile esplicito la riga cresce oltre la barra e il testo finisce fuori vista
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 440));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));

            _countLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = CText,
                Padding = new Padding(12, 0, 0, 0),
                Text = L.T("0 profili", "0 profiles"),
            };
            _statusLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = CGray,
                Text = L.T("Pronto", "Ready"),
            };
            _progress = new ProgressBar
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(8, 5, 12, 5),
                Style = ProgressBarStyle.Continuous,
            };
            t.Controls.Add(_countLabel, 0, 0);
            t.Controls.Add(_statusLabel, 1, 0);
            t.Controls.Add(_progress, 2, 0);
            return t;
        }

        // ---- Factory bottoni -------------------------------------------------
        private Button MakeButton(string text, Color bg, EventHandler onClick, int width)
        {
            var b = new Button
            {
                Text = text,
                Width = width,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 8, 0),
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(bg, 0.15f);
            b.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(bg, 0.05f);
            b.Click += onClick;
            _opButtons.Add(b);
            return b;
        }

        private Button MakeMiniButton(string text, EventHandler onClick)
        {
            var b = new Button
            {
                Text = text,
                AutoSize = true,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = CText,
                Font = new Font("Segoe UI", 9f),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 4, 6, 0),
                Padding = new Padding(8, 2, 8, 2),
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(227, 242, 251);
            b.Click += onClick;
            _opButtons.Add(b);
            return b;
        }

        // =====================================================================
        //  Caricamento profili
        // =====================================================================
        private async Task LoadProfilesAsync()
        {
            if (_busy) return;
            SetBusy(true, L.T("Lettura profili Wi-Fi...", "Reading Wi-Fi profiles..."));
            Log(L.T("Lettura dei profili Wi-Fi salvati...", "Reading saved Wi-Fi profiles..."), CGray);

            try
            {
                var result = await Task.Run(() => WlanService.GetProfiles());

                _all = result.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
                _checked.IntersectWith(_all.Select(p => p.Name));
                RenderList();

                if (_all.Count == 0)
                    Log(L.T("Nessun profilo Wi-Fi salvato su questo PC.", "No Wi-Fi profiles saved on this PC."), CAmber);
                else
                    Log(L.T($"Trovati {_all.Count} profili.", $"Found {_all.Count} profiles."), CGreen);
            }
            catch (Exception ex)
            {
                Log(L.T("Errore: ", "Error: ") + ex.Message, CRed);
            }
            finally
            {
                SetBusy(false, L.T("Pronto", "Ready"));
            }
        }

        // Riempie la ListView a partire da _all applicando il filtro di ricerca.
        private void RenderList()
        {
            if (_list == null) return;
            string f = (_filter?.Text ?? "").Trim();
            bool show = _showPwd != null && _showPwd.Checked;

            _rendering = true;
            _list.BeginUpdate();
            _list.Items.Clear();
            int i = 0;
            foreach (var p in _all)
            {
                if (f.Length > 0 && p.Name.IndexOf(f, StringComparison.CurrentCultureIgnoreCase) < 0)
                    continue;

                string pwd = !p.HasPassword ? "(" + p.NoPasswordText + ")" : (show ? p.Password : "••••••••");
                var it = new ListViewItem(p.Name);
                it.SubItems.Add(p.Security);
                it.SubItems.Add(pwd);
                it.Tag = p;
                it.Checked = _checked.Contains(p.Name);
                it.UseItemStyleForSubItems = true;
                if (i % 2 == 1) it.BackColor = CRowAlt;
                _list.Items.Add(it);
                i++;
            }
            _list.EndUpdate();
            _rendering = false;
            UpdateCount();
        }

        private void OnItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (_rendering || !(e.Item.Tag is WifiProfile p)) return;
            if (e.Item.Checked) _checked.Add(p.Name); else _checked.Remove(p.Name);
            UpdateCount();
        }

        private void UpdateCount()
        {
            if (_countLabel == null) return;
            int shown = _list.Items.Count;
            int hidden = _checked.Count - _list.Items.Cast<ListViewItem>().Count(it => _checked.Contains(it.Text));
            _countLabel.Text = L.T($"{_all.Count} profili   •   {shown} mostrati   •   {_checked.Count} selezionati", $"{_all.Count} profiles   •   {shown} shown   •   {_checked.Count} selected")
                + (hidden > 0 ? L.T($" ({hidden} nascosti dal filtro)", $" ({hidden} hidden by filter)") : "");
        }

        private void SetAllChecked(bool value)
        {
            foreach (ListViewItem it in _list.Items) it.Checked = value;
        }

        // =====================================================================
        //  Export
        // =====================================================================
        private async Task ExportAsync(bool all)
        {
            if (_busy) return;
            List<WifiProfile> targets;
            if (all)
            {
                targets = _all.ToList();
            }
            else
            {
                targets = _all.Where(p => _checked.Contains(p.Name)).ToList();
                if (targets.Count == 0)
                {
                    MessageBox.Show(this,
                        L.T("Nessun profilo selezionato.\nMetti la spunta sulle reti da esportare, oppure usa \"Esporta tutti\".", "No profile selected.\nTick the networks to export, or use \"Export all\"."),
                        L.T("Esporta", "Export"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            if (targets.Count == 0)
            {
                MessageBox.Show(this, L.T("Non ci sono profili Wi-Fi da esportare.", "There are no Wi-Fi profiles to export."), L.T("Esporta", "Export"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string folder = _folder.Text.Trim();
            if (folder.Length == 0)
            {
                MessageBox.Show(this, L.T("Indica una cartella di destinazione.", "Enter a destination folder."), L.T("Esporta", "Export"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try { Directory.CreateDirectory(folder); }
            catch (Exception ex)
            {
                Log(L.T("Impossibile creare la cartella: ", "Unable to create the folder: ") + ex.Message, CRed);
                return;
            }

            SetBusy(true, L.T($"Esportazione di {targets.Count} profili...", $"Exporting {targets.Count} profiles..."));
            _progress.Value = 0;
            int ok = 0, fail = 0, noPwd = 0;

            for (int i = 0; i < targets.Count; i++)
            {
                var p = targets[i];
                string error = await TryAsync(() => WlanService.Export(p, folder));
                if (error != null) { fail++; Log($"  ✗ {p.Name}: {error}", CRed); }
                else
                {
                    ok++;
                    if (p.Kind == WifiKind.Open || p.HasPassword) Log($"  ✓ {p.Name}", CGreen);
                    else { noPwd++; Log(L.T($"  ⚠ {p.Name}: esportata senza password ({p.NoPasswordText})", $"  ⚠ {p.Name}: exported without password ({p.NoPasswordText})"), CAmber); }
                }
                _progress.Value = (i + 1) * 100 / targets.Count;
            }

            SetBusy(false, L.T("Esportazione completata", "Export complete"));
            Log(L.T($"Export terminato: {ok} ok, {fail} falliti  →  {folder}", $"Export finished: {ok} ok, {fail} failed  →  {folder}"), fail == 0 ? CGreen : CRed);

            var r = MessageBox.Show(this,
                L.T($"Esportati {ok} profili su {targets.Count} in:\n{folder}\n\n", $"Exported {ok} of {targets.Count} profiles to:\n{folder}\n\n") +
                (noPwd > 0 ? L.T($"{noPwd} sono senza password: sul nuovo PC andrà inserita a mano.\n\n", $"{noPwd} have no password: enter it manually on the new PC.\n\n") : "") +
                L.T("⚠ Gli XML contengono le password IN CHIARO: elimina la cartella di backup ", "⚠ The XML files contain passwords in PLAIN TEXT: delete the backup folder ") +
                L.T("una volta finita la migrazione.\n\nAprire la cartella ora?", "once the migration is finished.\n\nOpen the folder now?"),
                L.T("Esportazione completata", "Export complete"),
                MessageBoxButtons.YesNo,
                fail == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            if (r == DialogResult.Yes) OpenFolder();
        }

        // =====================================================================
        //  Import
        // =====================================================================
        private async Task ImportAsync()
        {
            if (_busy) return;
            string folder = PickFolder(L.T("Seleziona la cartella con i file XML dei profili Wi-Fi", "Select the folder containing the Wi-Fi profile XML files"));
            if (folder == null) return;
            _folder.Text = folder;

            // Solo veri profili Wi-Fi: eventuali altri XML nella cartella vengono ignorati.
            List<KeyValuePair<string, WifiProfile>> files;
            try { files = FindProfileFiles(folder); }
            catch (Exception ex) { Log(L.T("Impossibile leggere la cartella: ", "Unable to read the folder: ") + ex.Message, CRed); return; }
            if (files.Count == 0)
            {
                MessageBox.Show(this, L.T("Nessun profilo Wi-Fi (.xml) trovato nella cartella selezionata.", "No Wi-Fi profiles (.xml) found in the selected folder."),
                    L.T("Importa", "Import"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            SetBusy(true, L.T($"Importazione di {files.Count} profili...", $"Importing {files.Count} profiles..."));
            _progress.Value = 0;
            var clean = new List<string>();   // importati del tutto: si possono eliminare
            int ok = 0, fail = 0, partial = 0;

            for (int i = 0; i < files.Count; i++)
            {
                string file = files[i].Key;
                WifiProfile p = files[i].Value;
                string error = await TryAsync(() => WlanService.Import(p));
                if (error != null) { fail++; Log($"  ✗ {p.Name}: {error}", CRed); }
                else if (p.KeyEncrypted)
                {
                    ok++; partial++;
                    Log(L.T($"  ⚠ {p.Name}: importata, ma la password nel file è cifrata e vale solo sul PC di origine", $"  ⚠ {p.Name}: imported, but the password in the file is encrypted and only valid on the original PC"), CAmber);
                }
                else { ok++; clean.Add(file); Log($"  ✓ {p.Name}", CGreen); }
                _progress.Value = (i + 1) * 100 / files.Count;
            }

            SetBusy(false, L.T("Importazione completata", "Import complete"));
            Log(L.T($"Import terminato: {ok} ok, {fail} falliti", $"Import finished: {ok} ok, {fail} failed"), fail == 0 ? CGreen : CRed);
            MessageBox.Show(this,
                L.T($"Importati {ok} profili su {files.Count}.", $"Imported {ok} of {files.Count} profiles.") +
                (partial > 0 ? L.T($"\n{partial} con password cifrata: potrebbe servire reinserirla.", $"\n{partial} with an encrypted password: you may need to enter it again.") : "") +
                (fail > 0 ? L.T("\n\nIl motivo degli errori è indicato nel log in basso.", "\n\nThe reason for each error is shown in the log below.") : ""),
                L.T("Importazione completata", "Import complete"), MessageBoxButtons.OK,
                fail + partial == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);

            // Pulizia assistita: solo i file importati con successo, gli altri restano.
            if (clean.Count > 0)
            {
                int kept = files.Count - clean.Count;
                var d = MessageBox.Show(this,
                    L.T($"Eliminare i {clean.Count} file XML importati correttamente?\n", $"Delete the {clean.Count} successfully imported XML files?\n") +
                    L.T("Contengono le password in chiaro: meglio non lasciarli in giro.", "They contain passwords in plain text: better not to leave them around.") +
                    (kept > 0 ? L.T($"\n\nGli altri {kept} non verranno toccati.", $"\n\nThe other {kept} will not be touched.") : ""),
                    L.T("Pulizia backup", "Backup cleanup"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (d == DialogResult.Yes)
                {
                    int removed = DeleteFiles(clean);
                    Log(L.T($"Eliminati {removed} file XML sorgente dopo l'import.", $"Deleted {removed} source XML files after import."), CGreen);
                }
            }

            await LoadProfilesAsync();
        }

        /// <summary>File XML della cartella che sono davvero profili Wi-Fi.</summary>
        private static List<KeyValuePair<string, WifiProfile>> FindProfileFiles(string folder) =>
            Directory.GetFiles(folder, "*.xml")
                .Select(f => new KeyValuePair<string, WifiProfile>(f, WifiProfile.FromFile(f)))
                .Where(x => x.Value != null).ToList();

        /// <summary>Esegue in background; restituisce null se riuscito, altrimenti il motivo.</summary>
        private static async Task<string> TryAsync(Action action)
        {
            try { await Task.Run(action); return null; }
            catch (Exception ex) { return ex.Message; }
        }

        // =====================================================================
        //  Azioni varie
        // =====================================================================
        private void CopyPassword()
        {
            if (_list.SelectedItems.Count == 0)
            {
                MessageBox.Show(this, L.T("Seleziona prima una rete dalla lista (clic sulla riga).", "Select a network from the list first (click its row)."),
                    L.T("Copia password", "Copy password"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var p = (WifiProfile)_list.SelectedItems[0].Tag;
            if (!p.HasPassword)
            {
                MessageBox.Show(this, L.T($"Nessuna password da copiare per \"{p.Name}\": {p.NoPasswordText}.", $"No password to copy for \"{p.Name}\": {p.NoPasswordText}."),
                    L.T("Copia password", "Copy password"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { Clipboard.SetText(p.Password); }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                Log(L.T("Appunti occupati da un altro programma: riprova.", "Clipboard in use by another program: try again."), CRed);
                return;
            }
            Log(L.T($"Password di \"{p.Name}\" copiata negli appunti.", $"Password for \"{p.Name}\" copied to the clipboard."), CBlue);
            _statusLabel.Text = L.T($"Password di \"{p.Name}\" copiata", $"Password for \"{p.Name}\" copied");
        }

        private void BrowseFolder()
        {
            string folder = PickFolder(L.T("Scegli la cartella di backup", "Choose the backup folder"));
            if (folder != null) _folder.Text = folder;
        }

        private string PickFolder(string title)
        {
            try { return NativeUi.PickFolder(this, title, _folder.Text.Trim()); }
            catch (Exception ex) { Log(L.T("Impossibile aprire la scelta cartella: ", "Unable to open the folder picker: ") + ex.Message, CRed); return null; }
        }

        private void OpenFolder()
        {
            string folder = _folder.Text.Trim();
            try
            {
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + folder + "\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Log(L.T("Impossibile aprire la cartella: ", "Unable to open the folder: ") + ex.Message, CRed);
            }
        }

        // =====================================================================
        //  Helper UI
        // =====================================================================
        private void SetBusy(bool busy, string status)
        {
            _busy = busy;
            foreach (var b in _opButtons) b.Enabled = !busy;
            foreach (ToolStripItem mi in MainMenuStrip.Items) mi.Enabled = !busy;
            _folder.Enabled = !busy;
            _list.Enabled = !busy;
            _statusLabel.Text = status;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
            if (!busy) _progress.Value = 0;
        }

        private void Log(string text, Color color)
        {
            if (_log.InvokeRequired) { _log.BeginInvoke(new Action(() => Log(text, color))); return; }
            string line = $"[{DateTime.Now:HH:mm:ss}]  {text}";
            _log.SelectionStart = _log.TextLength;
            _log.SelectionLength = 0;
            _log.SelectionColor = color;
            _log.AppendText(line + Environment.NewLine);
            _log.SelectionColor = _log.ForeColor;
            _log.ScrollToCaret();
            AppendToLogFile(line);
        }

        // Log persistente in %LocalAppData%\PHTech\WWMT\logs\wwmt-AAAAMMGG.log
        private static void AppendToLogFile(string line)
        {
            try
            {
                Directory.CreateDirectory(AppSettings.LogDir);
                string path = Path.Combine(AppSettings.LogDir, "wwmt-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
                File.AppendAllText(path, line + Environment.NewLine, Encoding.UTF8);
            }
            catch { /* logging best-effort: non far cadere l'app */ }
        }

        // =====================================================================
        //  QR code, report, pulizia backup, info
        // =====================================================================
        private void ShowQr()
        {
            if (_busy) return;
            if (_list.SelectedItems.Count == 0)
            {
                MessageBox.Show(this, L.T("Seleziona prima una rete dalla lista (clic sulla riga).", "Select a network from the list first (click its row)."),
                    "QR Wi-Fi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var p = (WifiProfile)_list.SelectedItems[0].Tag;
            if (!p.CanShowQr)
            {
                MessageBox.Show(this, L.T($"QR non disponibile per \"{p.Name}\": {p.NoPasswordText}.", $"QR not available for \"{p.Name}\": {p.NoPasswordText}."),
                    "QR Wi-Fi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try { using (var f = new QrForm(p)) f.ShowDialog(this); }
            catch (Exception ex) { Log(L.T("Errore generazione QR: ", "Error creating QR: ") + ex.Message, CRed); }
        }

        private void GenerateReport()
        {
            if (_busy) return;
            var profiles = _list.Items.Cast<ListViewItem>().Select(it => (WifiProfile)it.Tag).ToList();
            if (profiles.Count == 0)
            {
                MessageBox.Show(this, L.T("Nessuna rete da includere nel report.", "No networks to include in the report."), "Report",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string path;
            using (var dlg = new SaveFileDialog
            {
                Filter = L.T("Pagina HTML|*.html", "HTML page|*.html"),
                FileName = "WiFi-Report-" + DateTime.Now.ToString("yyyyMMdd") + ".html",
                InitialDirectory = Directory.Exists(_folder.Text) ? _folder.Text : "",
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                path = dlg.FileName;
            }

            try
            {
                File.WriteAllText(path, ReportBuilder.BuildHtml(profiles), Encoding.UTF8);
                Log(L.T($"Report generato: {path}", $"Report created: {path}"), CGreen);
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex) { Log(L.T("Errore creazione report: ", "Error creating report: ") + ex.Message, CRed); }
        }

        private void DeleteBackupNow()
        {
            if (_busy) return;
            string folder = _folder.Text.Trim();
            if (folder.Length == 0 || !Directory.Exists(folder))
            {
                MessageBox.Show(this, L.T("La cartella di backup indicata non esiste.", "The specified backup folder does not exist."), L.T("Elimina backup", "Delete backup"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Solo file nostri: profili Wi-Fi e report WWMT. Tutto il resto non si tocca.
            List<string> xmls, reports;
            try
            {
                xmls = FindProfileFiles(folder).Select(x => x.Key).ToList();
                reports = Directory.GetFiles(folder, "*.html").Where(ReportBuilder.IsReport).ToList();
            }
            catch (Exception ex) { Log(L.T("Impossibile leggere la cartella: ", "Unable to read the folder: ") + ex.Message, CRed); return; }

            if (xmls.Count + reports.Count == 0)
            {
                MessageBox.Show(this, L.T("Nessun profilo Wi-Fi o report WWMT nella cartella:\n", "No Wi-Fi profiles or WWMT reports in the folder:\n") + folder,
                    L.T("Elimina backup", "Delete backup"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var r = MessageBox.Show(this,
                L.T($"Eliminare definitivamente da:\n{folder}\n\n", $"Permanently delete from:\n{folder}\n\n") +
                L.T($"•  {xmls.Count} profili Wi-Fi (.xml)\n•  {reports.Count} report WWMT (.html)\n\n", $"•  {xmls.Count} Wi-Fi profiles (.xml)\n•  {reports.Count} WWMT reports (.html)\n\n") +
                L.T("Contengono le password in chiaro. L'operazione non è reversibile.\n", "They contain passwords in plain text. This cannot be undone.\n") +
                L.T("Gli altri file della cartella non verranno toccati.", "Other files in the folder will not be touched."),
                L.T("Elimina backup", "Delete backup"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (r != DialogResult.Yes) return;

            int removed = DeleteFiles(xmls.Concat(reports));
            Log(L.T($"Eliminati {removed} file di backup da {folder}.", $"Deleted {removed} backup files from {folder}."), CGreen);
            MessageBox.Show(this, L.T($"Eliminati {removed} file.", $"Deleted {removed} files."), L.T("Elimina backup", "Delete backup"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private int DeleteFiles(IEnumerable<string> files)
        {
            int n = 0;
            foreach (string f in files)
            {
                try { File.Delete(f); n++; }
                catch (Exception ex) { Log(L.T($"  ✗ impossibile eliminare {Path.GetFileName(f)}: {ex.Message}", $"  ✗ unable to delete {Path.GetFileName(f)}: {ex.Message}"), CRed); }
            }
            return n;
        }

        // Non modale: la guida resta aperta mentre si usa l'app.
        private void ShowHelp()
        {
            if (_help == null || _help.IsDisposed) { _help = new HelpForm(); _help.Show(this); }
            else _help.Activate();
        }

        private void ShowAbout()
        {
            using (var f = new AboutForm()) f.ShowDialog(this);
        }

        private void OpenLogFolder()
        {
            try
            {
                Directory.CreateDirectory(AppSettings.LogDir);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + AppSettings.LogDir + "\"") { UseShellExecute = true });
            }
            catch (Exception ex) { Log(L.T("Impossibile aprire la cartella dei log: ", "Unable to open the log folder: ") + ex.Message, CRed); }
        }
    }
}
