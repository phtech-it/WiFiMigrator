using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

namespace WiFiManager
{
    public enum WifiKind
    {
        /// <summary>Rete senza password.</summary>
        Open,
        /// <summary>Password condivisa (WPA/WPA2/WPA3-Personal, WEP).</summary>
        Personal,
        /// <summary>Accesso 802.1X con credenziali personali: nessuna password nel profilo.</summary>
        Enterprise,
    }

    /// <summary>Un profilo Wi-Fi, ricavato dall'XML WLANProfile di Windows.</summary>
    public sealed class WifiProfile
    {
        public string Name { get; private set; } = "";
        public string Ssid { get; private set; } = "";
        /// <summary>Tipo di sicurezza da mostrare, nella lingua corrente.</summary>
        public string Security => Kind != WifiKind.Open ? _security
            : L.T("Aperta", "Open") + (_security == "OWE" ? " (OWE)" : "");
        private string _security = "";
        public string Password { get; private set; } = "";
        public WifiKind Kind { get; private set; }
        public bool Hidden { get; private set; }
        /// <summary>La chiave c'e' ma e' cifrata da Windows (leggibile solo sul PC di origine).</summary>
        public bool KeyEncrypted { get; private set; }
        /// <summary>XML completo del profilo, come fornito da Windows.</summary>
        public string Xml { get; private set; } = "";

        public bool HasPassword => Password.Length > 0;

        /// <summary>Il QR ha senso solo per reti aperte o con password nota.</summary>
        public bool CanShowQr => Kind == WifiKind.Open || (Kind == WifiKind.Personal && HasPassword);

        /// <summary>Testo da mostrare al posto della password quando non c'e'.</summary>
        public string NoPasswordText =>
            Kind == WifiKind.Open ? L.T("rete aperta", "open network") :
            Kind == WifiKind.Enterprise ? L.T("credenziali aziendali", "enterprise credentials") : L.T("password non leggibile", "password not readable");

        /// <summary>Profilo di cui non si e' riusciti a leggere il contenuto.</summary>
        public static WifiProfile Unreadable(string name) =>
            new WifiProfile { Name = name, Ssid = name, _security = "—", Kind = WifiKind.Personal };

        /// <summary>Interpreta un XML WLANProfile; null se non e' un profilo Wi-Fi.</summary>
        public static WifiProfile Parse(string xml)
        {
            using (var reader = new StringReader(xml)) return Parse(reader);
        }

        /// <summary>Legge un file; null se non e' un profilo Wi-Fi (o non e' XML valido).</summary>
        public static WifiProfile FromFile(string path)
        {
            try
            {
                // StreamReader riconosce da solo il BOM (UTF-8 / UTF-16); senza BOM vale UTF-8.
                using (var reader = new StreamReader(path, Encoding.UTF8, true)) return Parse(reader);
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private static WifiProfile Parse(TextReader text)
        {
            // PreserveWhitespace: una password puo' iniziare o finire con spazi.
            var doc = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
            try
            {
                var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
                using (var r = XmlReader.Create(text, settings)) doc.Load(r);
            }
            catch (XmlException) { return null; }

            XmlElement root = doc.DocumentElement;
            if (root.LocalName != "WLANProfile") return null;

            string name = Value(root, "name");
            if (name.Length == 0) return null;

            string auth = Value(root, "MSM", "security", "authEncryption", "authentication");
            string enc = Value(root, "MSM", "security", "authEncryption", "encryption");
            bool oneX = IsTrue(Value(root, "MSM", "security", "authEncryption", "useOneX"));
            string key = Value(root, "MSM", "security", "sharedKey", "keyMaterial");
            bool encrypted = key.Length > 0 && IsTrue(Value(root, "MSM", "security", "sharedKey", "protected"));

            var p = new WifiProfile
            {
                Name = name,
                Ssid = ReadSsid(root, name),
                Hidden = IsTrue(Value(root, "SSIDConfig", "nonBroadcast")),
                KeyEncrypted = encrypted,
                Password = encrypted ? "" : key,
                // Senza dichiarazione <?xml encoding=...?>, che non varrebbe per una stringa
                Xml = root.OuterXml,
            };
            p.Classify(auth, enc, oneX);
            return p;
        }

        private void Classify(string auth, string enc, bool oneX)
        {
            switch (auth.ToUpperInvariant())
            {
                case "WPAPSK": Kind = WifiKind.Personal; _security = "WPA-Personal"; break;
                case "WPA2PSK": Kind = WifiKind.Personal; _security = "WPA2-Personal"; break;
                case "WPA3SAE": Kind = WifiKind.Personal; _security = "WPA3-Personal"; break;
                case "WPA": Kind = WifiKind.Enterprise; _security = "WPA-Enterprise"; break;
                case "WPA2": Kind = WifiKind.Enterprise; _security = "WPA2-Enterprise"; break;
                case "WPA3":
                case "WPA3ENT":
                case "WPA3ENT192": Kind = WifiKind.Enterprise; _security = "WPA3-Enterprise"; break;
                case "OWE": Kind = WifiKind.Open; _security = "OWE"; break;
                case "OPEN":
                case "SHARED":
                    if (oneX) { Kind = WifiKind.Enterprise; _security = "802.1X"; }
                    else if (enc.Equals("WEP", StringComparison.OrdinalIgnoreCase)) { Kind = WifiKind.Personal; _security = "WEP"; }
                    else { Kind = WifiKind.Open; _security = "OPEN"; }
                    break;
                default:
                    Kind = oneX ? WifiKind.Enterprise : WifiKind.Personal;
                    _security = auth.Length > 0 ? auth : "—";
                    break;
            }
        }

        private static string ReadSsid(XmlElement root, string fallback)
        {
            string ssid = Value(root, "SSIDConfig", "SSID", "name");
            if (ssid.Length > 0) return ssid;

            string hex = Value(root, "SSIDConfig", "SSID", "hex");
            if (hex.Length == 0 || hex.Length % 2 != 0) return fallback;
            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                if (!byte.TryParse(hex.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out bytes[i]))
                    return fallback;
            return Encoding.UTF8.GetString(bytes);
        }

        private static bool IsTrue(string s) => s.Trim() == "true" || s.Trim() == "1";

        /// <summary>Testo dell'elemento raggiunto dal percorso, ignorando i namespace; "" se manca.</summary>
        private static string Value(XmlElement root, params string[] path)
        {
            XmlElement e = root;
            foreach (string part in path)
            {
                e = e.ChildNodes.OfType<XmlElement>().FirstOrDefault(c => c.LocalName == part);
                if (e == null) return "";
            }
            return e.InnerText;
        }
    }
}
