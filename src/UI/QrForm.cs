using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace WiFiManager
{
    /// <summary>
    /// Mostra il QR code di una rete Wi-Fi: il cliente lo inquadra col telefono e
    /// si connette senza digitare la password. Permette di salvarlo come PNG.
    /// </summary>
    public sealed class QrForm : Form
    {
        private static readonly Color CNavy  = Color.FromArgb(11, 42, 74);
        private static readonly Color CBlue  = Color.FromArgb(28, 164, 226);
        private static readonly Color CText  = Color.FromArgb(26, 34, 48);
        private static readonly Color CGray  = Color.FromArgb(107, 114, 128);

        private readonly WifiProfile _p;
        private readonly byte[] _png;

        public QrForm(WifiProfile p)
        {
            _p = p;
            _png = WifiQr.PngBytesFor(p, 10);
            Build();
        }

        private void Build()
        {
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "QR Wi-Fi — " + _p.Name;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(360, 488);

            var head = new Label
            {
                Text = L.T("📡  Inquadra per connetterti", "📡  Scan to connect"),
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = CNavy,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
            };

            var pic = new PictureBox
            {
                Image = Image.FromStream(new MemoryStream(_png)),
                SizeMode = PictureBoxSizeMode.Zoom,
                Location = new Point(40, 60),
                Size = new Size(280, 280),
                BackColor = Color.White,
            };

            var name = new Label
            {
                Text = _p.Ssid,
                UseMnemonic = false,   // "&" va mostrato, non interpretato
                Location = new Point(20, 350),
                Size = new Size(320, 24),
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = CText,
                TextAlign = ContentAlignment.MiddleCenter,
            };
            var pwd = new Label
            {
                Text = _p.HasPassword ? "Password: " + _p.Password : L.T("Rete aperta (senza password)", "Open network (no password)"),
                UseMnemonic = false,
                Location = new Point(20, 376),
                Size = new Size(320, 22),
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = CGray,
                TextAlign = ContentAlignment.MiddleCenter,
            };

            var save = MakeButton(L.T("💾  Salva PNG", "💾  Save PNG"), CBlue, new Point(40, 420), 150);
            save.Click += (s, e) => SavePng();
            var close = MakeButton(L.T("Chiudi", "Close"), CNavy, new Point(200, 420), 120);
            close.DialogResult = DialogResult.OK;

            Controls.Add(pic);
            Controls.Add(name);
            Controls.Add(pwd);
            Controls.Add(save);
            Controls.Add(close);
            Controls.Add(head);   // aggiunto per ultimo: resta in cima (Dock.Top)
            AcceptButton = close;
        }

        private static Button MakeButton(string text, Color bg, Point loc, int width)
        {
            var b = new Button
            {
                Text = text,
                Location = loc,
                Size = new Size(width, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(bg, 0.15f);
            return b;
        }

        private void SavePng()
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = L.T("Immagine PNG|*.png", "PNG image|*.png"),
                FileName = "WiFi-QR-" + Sanitize(_p.Name) + ".png",
            })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try { File.WriteAllBytes(dlg.FileName, _png); }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, L.T("Impossibile salvare: ", "Unable to save: ") + ex.Message, "QR Wi-Fi",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private static string Sanitize(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s;
        }
    }
}
