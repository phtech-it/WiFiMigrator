using System;
using System.Globalization;

namespace WiFiManager
{
    /// <summary>
    /// Testi in italiano e inglese, scritti uno accanto all'altro: L.T("Chiudi", "Close").
    /// Di norma segue la lingua di Windows (inglese se non e' italiano).
    /// </summary>
    public static class L
    {
        public static bool Italian { get; private set; } = WindowsIsItalian;

        private static bool WindowsIsItalian =>
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "it";

        /// <summary>"it", "en" oppure vuoto per seguire Windows.</summary>
        public static void Set(string language) =>
            Italian = language == "it" || (language != "en" && WindowsIsItalian);

        public static string T(string it, string en) => Italian ? it : en;
    }
}
