using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace WiFiManager
{
    /// <summary>
    /// Guida rapida integrata: funziona anche senza rete e puo' restare aperta accanto all'app.
    /// Formato dei testi, riga per riga: "1. " passo numerato, "- " punto elenco,
    /// "! " avviso, "# " sottotitolo, il resto e' testo normale.
    /// </summary>
    public sealed class HelpForm : Form
    {
        private static readonly Color CNavy = Color.FromArgb(11, 42, 74);
        private static readonly Color CBlue = Color.FromArgb(28, 164, 226);
        private static readonly Color CBg   = Color.FromArgb(242, 244, 247);
        private static readonly Color CText = Color.FromArgb(26, 34, 48);
        private static readonly Color CSub  = Color.FromArgb(183, 199, 216);
        private static readonly Color CRed  = Color.FromArgb(224, 49, 49);

        private static readonly string[][] Italian =
        {
            new[] { "Per iniziare",
                "WWMT copia le reti Wi-Fi salvate, password comprese, da un PC Windows a un altro.",
                "# In breve",
                "1. Sul vecchio PC scegli Esporta tutti.",
                "2. Copia la cartella di backup e WiFiMigrator.exe su una chiavetta USB.",
                "3. Sul nuovo PC avvia l'app e scegli Importa da cartella.",
                "4. Elimina il backup da tutti i posti in cui l'hai copiato.",
                "! I file di backup contengono le password in chiaro: chiunque li apra può leggerle." },
            new[] { "Esportare",
                "# Tutte le reti",
                "1. Controlla la cartella indicata in basso, o cambiala con Sfoglia.",
                "2. Premi Esporta tutti.",
                "# Solo alcune",
                "1. Metti la spunta sulle reti che ti servono. Puoi cercarle col filtro: le spunte restano.",
                "2. Premi Esporta selezionati.",
                "Viene creato un file .xml per ogni rete." },
            new[] { "Importare",
                "1. Premi Importa da cartella e scegli la cartella del backup.",
                "2. Attendi la fine: il log in basso mostra l'esito di ogni rete.",
                "3. Conferma l'eliminazione dei file importati, se non ti servono più.",
                "Le reti importate valgono per tutti gli utenti del PC. Se una rete esiste già, viene aggiornata.",
                "Se qualcosa non riesce, il motivo è nel log e il file non viene eliminato." },
            new[] { "QR e report",
                "# QR code",
                "1. Fai clic su una rete.",
                "2. Premi QR rete e inquadra il codice con la fotocamera del telefono.",
                "# Report",
                "Da Strumenti > Genera report HTML ottieni una scheda con le reti mostrate in elenco, le password e i QR. Si apre nel browser: per il PDF usa Ctrl+P.",
                "! Anche QR e report contengono le password." },
            new[] { "Sicurezza",
                "Elimina backup cancella dalla cartella indicata i profili Wi-Fi e i report creati da WWMT. Gli altri file non vengono toccati.",
                "# Ricordati di",
                "- eliminare anche le copie su chiavette e altri PC;",
                "- eliminare a mano i QR salvati come immagine;",
                "- non inviare i backup per email.",
                "Il log contiene i nomi delle reti, mai le password." },
            new[] { "Problemi comuni",
                "# Nessuna scheda Wi-Fi trovata",
                "Il PC non ha il Wi-Fi, oppure manca il driver della scheda. Installalo e premi Aggiorna.",
                "# Credenziali aziendali",
                "Le reti aziendali usano un accesso personale, che non fa parte del profilo: va reinserito sul nuovo PC.",
                "# La rete importata non si collega",
                "Verifica la password. Se inizia o finisce con uno spazio, Windows lo rimuove: reinseriscila a mano.",
                "# Windows mostra un avviso all'avvio",
                "L'app non è ancora firmata digitalmente. Se il file arriva da una fonte fidata: Ulteriori informazioni > Esegui comunque." },
            new[] { "Scorciatoie",
                "F1\tApre questa guida",
                "F5\tAggiorna l'elenco",
                "Ctrl+F\tCerca una rete",
                "Ctrl+A\tSeleziona tutte le reti in elenco",
                "Ctrl+C\tCopia la password della rete",
                "Ctrl+Q\tMostra il QR della rete",
                "Ctrl+R\tGenera il report",
                "Ctrl+A e Ctrl+C valgono quando l'elenco delle reti è attivo." },
        };

        private static readonly string[][] English =
        {
            new[] { "Getting started",
                "WWMT copies saved Wi-Fi networks, passwords included, from one Windows PC to another.",
                "# In short",
                "1. On the old PC choose Export all.",
                "2. Copy the backup folder and WiFiMigrator.exe to a USB drive.",
                "3. On the new PC start the app and choose Import from folder.",
                "4. Delete the backup from everywhere you copied it.",
                "! Backup files contain passwords in plain text: anyone who opens them can read them." },
            new[] { "Exporting",
                "# All networks",
                "1. Check the folder shown at the bottom, or change it with Browse.",
                "2. Press Export all.",
                "# Only some",
                "1. Tick the networks you need. You can search with the filter: ticks are kept.",
                "2. Press Export selected.",
                "One .xml file is created for each network." },
            new[] { "Importing",
                "1. Press Import from folder and choose the backup folder.",
                "2. Wait for it to finish: the log below shows the result for each network.",
                "3. Confirm deletion of the imported files if you no longer need them.",
                "Imported networks are available to all users of the PC. If a network already exists, it is updated.",
                "If something fails, the reason is in the log and the file is not deleted." },
            new[] { "QR and report",
                "# QR code",
                "1. Click a network.",
                "2. Press Network QR and scan the code with your phone camera.",
                "# Report",
                "Tools > Create HTML report gives you a sheet with the networks shown in the list, their passwords and QR codes. It opens in the browser: use Ctrl+P for a PDF.",
                "! QR codes and reports contain passwords too." },
            new[] { "Security",
                "Delete backup removes Wi-Fi profiles and WWMT reports from the specified folder. Other files are not touched.",
                "# Remember to",
                "- delete copies on USB drives and other PCs too;",
                "- manually delete QR codes saved as images;",
                "- never send backups by email.",
                "The log contains network names, never passwords." },
            new[] { "Troubleshooting",
                "# No Wi-Fi adapter found",
                "The PC has no Wi-Fi, or the adapter driver is missing. Install it and press Refresh.",
                "# Enterprise credentials",
                "Enterprise networks use a personal login that is not part of the profile: enter it again on the new PC.",
                "# An imported network does not connect",
                "Check the password. If it starts or ends with a space, Windows removes it: enter it manually.",
                "# Windows shows a warning at startup",
                "The app is not digitally signed yet. If the file comes from a trusted source: More info > Run anyway." },
            new[] { "Shortcuts",
                "F1\tOpen this guide",
                "F5\tRefresh the list",
                "Ctrl+F\tSearch for a network",
                "Ctrl+A\tSelect all listed networks",
                "Ctrl+C\tCopy the network password",
                "Ctrl+Q\tShow the network QR",
                "Ctrl+R\tCreate the report",
                "Ctrl+A and Ctrl+C work when the network list is active." },
        };

        private static string[][] Sections => L.Italian ? Italian : English;

        private readonly List<Button> _nav = new List<Button>();
        private readonly RichTextBox _body;

        public HelpForm()
        {
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = L.T("Guida rapida — WWMT", "Quick guide — WWMT");
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            KeyPreview = true;
            ClientSize = new Size(720, 480);
            MinimumSize = new Size(600, 440);

            var page = new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 20, 16, 16), BackColor = Color.White };
            _body = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ForeColor = CText,
                DetectUrls = false,
                TabStop = false,
            };
            page.Controls.Add(_body);

            var side = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                Width = 178,
                BackColor = CBg,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 12, 0, 0),
            };
            for (int i = 0; i < Sections.Length; i++)
            {
                int index = i;
                var b = new Button
                {
                    Text = Sections[i][0],
                    Size = new Size(178, 38),
                    Margin = Padding.Empty,
                    Padding = new Padding(14, 0, 0, 0),
                    TextAlign = ContentAlignment.MiddleLeft,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                };
                b.FlatAppearance.BorderSize = 0;
                b.Click += (s, e) => ShowSection(index);
                _nav.Add(b);
                side.Controls.Add(b);
            }

            var head = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = CNavy };
            head.Controls.Add(new Label
            {
                Text = L.T("Guida rapida", "Quick guide"),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(14, 8),
            });
            head.Controls.Add(new Label
            {
                Text = "Windows WiFi Migrator Tool  " + AppInfo.Version,
                ForeColor = CSub,
                AutoSize = true,
                Location = new Point(17, 38),
            });
            var line = new Panel { Dock = DockStyle.Top, Height = 3, BackColor = CBlue };

            // L'ultimo aggiunto si ancora per primo: testata, linea, indice, pagina.
            Controls.Add(page);
            Controls.Add(side);
            Controls.Add(line);
            Controls.Add(head);

            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Load += (s, e) => ShowSection(0);
        }

        private void ShowSection(int index)
        {
            for (int i = 0; i < _nav.Count; i++)
            {
                bool on = i == index;
                _nav[i].BackColor = on ? CBlue : CBg;
                _nav[i].ForeColor = on ? Color.White : CText;
                _nav[i].FlatAppearance.MouseOverBackColor = on ? CBlue : Color.FromArgb(227, 242, 251);
                _nav[i].Font = new Font("Segoe UI", 9.5f, on ? FontStyle.Bold : FontStyle.Regular);
            }

            string[] lines = Sections[index];
            _body.Clear();
            Append(lines[0], 15f, FontStyle.Bold, CNavy, 0, 8);
            for (int i = 1; i < lines.Length; i++)
            {
                string t = lines[i];
                if (t.StartsWith("# ")) Append(t.Substring(2), 10.5f, FontStyle.Bold, CBlue, 0, 3, 8);
                else if (t.StartsWith("! ")) Append("⚠\t" + t.Substring(2), 10f, FontStyle.Bold, CRed, 24, 6, 8);
                else if (t.StartsWith("- ")) Append("•\t" + t.Substring(2), 10f, FontStyle.Regular, CText, 24, 4);
                else if (char.IsDigit(t[0]) && t[1] == '.') Append(t.Substring(0, 2) + "\t" + t.Substring(3), 10f, FontStyle.Regular, CText, 24, 4);
                else if (t.Contains("\t")) Append(t, 10f, FontStyle.Regular, CText, 80, 6);
                else Append(t, 10f, FontStyle.Regular, CText, 0, 6, 2);
            }
            _body.Select(0, 0);
            _body.ScrollToCaret();
        }

        /// <summary>Aggiunge un paragrafo; indent = rientro (px a 96 DPI) del testo dopo il tab.</summary>
        private void Append(string text, float size, FontStyle style, Color color, int indent, int after, int before = 0)
        {
            int px = indent * DeviceDpi / 96;
            _body.Select(_body.TextLength, 0);
            _body.SelectionHangingIndent = px;
            _body.SelectionTabs = px > 0 ? new[] { px } : new int[0];
            _body.SelectionFont = new Font("Segoe UI", size, style);
            _body.SelectionColor = color;
            NativeUi.SetParagraphSpacing(_body, before, after);
            _body.AppendText(text + "\n");
        }
    }
}
