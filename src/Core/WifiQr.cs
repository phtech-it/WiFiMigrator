using System;
using System.Text;
using QRCoder;

namespace WiFiManager
{
    /// <summary>
    /// Genera il payload standard "WIFI:" e il QR code PNG per un profilo Wi-Fi.
    /// Lo standard e' quello riconosciuto da iOS/Android per connettersi inquadrando
    /// il codice:  WIFI:T:WPA;S:&lt;ssid&gt;;P:&lt;password&gt;;;
    /// </summary>
    public static class WifiQr
    {
        public static string BuildPayload(WifiProfile p)
        {
            string auth = AuthType(p);
            string ssid = Escape(p.Ssid);
            string end = p.Hidden ? ";H:true;;" : ";;";
            if (auth == "nopass")
                return "WIFI:T:nopass;S:" + ssid + end;
            return "WIFI:T:" + auth + ";S:" + ssid + ";P:" + Escape(p.Password) + end;
        }

        private static string AuthType(WifiProfile p)
        {
            if (!p.CanShowQr)
                throw new InvalidOperationException(L.T("QR non disponibile: ", "QR not available: ") + p.NoPasswordText + ".");
            if (p.Kind == WifiKind.Open) return "nopass";
            return p.Security == "WEP" ? "WEP" : "WPA";
        }

        // I caratteri speciali nel formato WIFI: vanno preceduti da backslash.
        private static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length + 8);
            foreach (char c in s)
            {
                if (c == '\\' || c == ';' || c == ',' || c == ':' || c == '"')
                    sb.Append('\\');
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>PNG del QR (senza dipendere da System.Drawing).</summary>
        public static byte[] PngBytes(string payload, int pixelsPerModule = 10)
        {
            using (var gen = new QRCodeGenerator())
            {
                QRCodeData data = gen.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
                var png = new PngByteQRCode(data);
                return png.GetGraphic(pixelsPerModule);
            }
        }

        public static byte[] PngBytesFor(WifiProfile p, int pixelsPerModule = 10)
            => PngBytes(BuildPayload(p), pixelsPerModule);
    }
}
