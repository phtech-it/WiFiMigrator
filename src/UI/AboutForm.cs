using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace WiFiManager
{
    /// <summary>Finestra "Informazioni": versione, crediti PHTech.it e link a sito e GitHub.</summary>
    public sealed class AboutForm : Form
    {
        private static readonly Color CNavy = Color.FromArgb(11, 42, 74);
        private static readonly Color CBlue = Color.FromArgb(28, 164, 226);
        private static readonly Color CCard = Color.FromArgb(242, 244, 247);
        private static readonly Color CText = Color.FromArgb(26, 34, 48);
        private static readonly Color CGray = Color.FromArgb(107, 114, 128);
        private static readonly Color CSub  = Color.FromArgb(183, 199, 216);

        public AboutForm()
        {
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = L.T("Informazioni su WWMT", "About WWMT");
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(460, 392);

            // ---- Testata: icona, nome, versione ------------------------------
            var head = new Panel { Location = new Point(0, 0), Size = new Size(460, 96), BackColor = CNavy };
            head.Controls.Add(new PictureBox
            {
                Image = LoadAppIcon(),
                SizeMode = PictureBoxSizeMode.Zoom,
                Location = new Point(24, 22),
                Size = new Size(52, 52),
            });
            head.Controls.Add(MakeLabel("Windows WiFi Migrator Tool", 88, 22, 360, 30, 15f, FontStyle.Bold, Color.White));
            head.Controls.Add(MakeLabel("WWMT  •  " + AppInfo.Version + "  (" + AppInfo.Date + ")", 90, 54, 350, 20, 9.5f, FontStyle.Regular, CSub));
            Controls.Add(head);
            Controls.Add(new Panel { Location = new Point(0, 96), Size = new Size(460, 3), BackColor = CBlue });

            Controls.Add(MakeLabel(
                L.T("Migra i profili Wi-Fi (SSID + password) da un PC Windows a un altro,\n", "Migrates Wi-Fi profiles (SSID + password) from one Windows PC to another,\n") +
                L.T("con QR code per i dispositivi mobili e report stampabile.", "with QR codes for mobile devices and a printable report."),
                24, 116, 412, 40, 9f, FontStyle.Regular, CText));

            // ---- Scheda crediti ----------------------------------------------
            var card = new Panel { Location = new Point(24, 170), Size = new Size(412, 150), BackColor = CCard };
            card.Controls.Add(new Panel { Location = new Point(0, 0), Size = new Size(4, 150), BackColor = CBlue });
            card.Controls.Add(MakeLabel(L.T("SVILUPPATO DA", "DEVELOPED BY"), 20, 12, 370, 16, 7.5f, FontStyle.Bold, CGray));
            card.Controls.Add(MakeLabel("PHTech.it", 18, 28, 370, 30, 15f, FontStyle.Bold, CNavy));
            card.Controls.Add(MakeLabel(L.T("Consulente IT", "IT consultant"), 20, 58, 370, 20, 9.5f, FontStyle.Regular, CGray));
            AddLink(card, 90, L.T("Sito web", "Website"), "www.phtech.it", "https://www.phtech.it");
            AddLink(card, 116, "GitHub", "github.com/phtech-it", "https://github.com/phtech-it");
            Controls.Add(card);

            // ---- Piede ---------------------------------------------------------
            Controls.Add(MakeLabel("© 2026 PHTech.it", 24, 347, 250, 20, 8.5f, FontStyle.Regular, CGray));
            var close = new Button
            {
                Text = L.T("Chiudi", "Close"),
                Location = new Point(336, 338),
                Size = new Size(100, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = CNavy,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.OK,
            };
            close.FlatAppearance.BorderSize = 0;
            close.FlatAppearance.MouseOverBackColor = ControlPaint.Light(CNavy, 0.15f);
            Controls.Add(close);
            AcceptButton = close;
            CancelButton = close;
            ActiveControl = close;
        }

        private static Label MakeLabel(string text, int x, int y, int w, int h, float size, FontStyle style, Color color) =>
            new Label
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                Font = new Font("Segoe UI", size, style),
                ForeColor = color,
            };

        /// <summary>Riga "etichetta  indirizzo" cliccabile nella scheda crediti.</summary>
        private static void AddLink(Control parent, int y, string caption, string text, string url)
        {
            parent.Controls.Add(MakeLabel(caption, 20, y, 70, 20, 9f, FontStyle.Regular, CGray));
            var link = new LinkLabel
            {
                Text = text,
                Location = new Point(92, y - 1),
                Size = new Size(300, 22),
                LinkColor = CBlue,
                ActiveLinkColor = CNavy,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            };
            link.LinkClicked += (s, e) => OpenUrl(url);
            parent.Controls.Add(link);
        }

        private static Image LoadAppIcon()
        {
            try
            {
                using (Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)) return icon.ToBitmap();
            }
            catch { return null; }
        }

        private static void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch { /* nessun browser disponibile: ignora */ }
        }
    }
}
