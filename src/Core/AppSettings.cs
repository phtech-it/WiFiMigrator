using System;
using System.IO;
using System.Web.Script.Serialization;

namespace WiFiManager
{
    /// <summary>
    /// Impostazioni utente persistite in %LocalAppData%\PHTech\WWMT\settings.json.
    /// Tutto il salvataggio/caricamento e' "best effort": eventuali errori (cartella
    /// di sola lettura, JSON corrotto) non devono mai far cadere l'app.
    /// </summary>
    public sealed class AppSettings
    {
        public string BackupFolder { get; set; } = "";
        /// <summary>"it", "en" oppure vuoto = come Windows.</summary>
        public string Language { get; set; } = "";
        public bool ShowPasswords { get; set; } = false;
        public int WindowWidth { get; set; } = 960;
        public int WindowHeight { get; set; } = 680;

        // ---- Percorsi dati applicazione --------------------------------------
        public static string DataDir =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PHTech", "WWMT");

        public static string LogDir => Path.Combine(DataDir, "logs");

        private static string FilePath => Path.Combine(DataDir, "settings.json");

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var s = new JavaScriptSerializer().Deserialize<AppSettings>(File.ReadAllText(FilePath));
                    if (s != null) return s;
                }
            }
            catch { /* file mancante o corrotto: si usano i default */ }
            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(this));
            }
            catch { /* non bloccare la chiusura dell'app per un errore di salvataggio */ }
        }
    }
}
