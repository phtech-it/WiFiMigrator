using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace WiFiManager
{
    /// <summary>
    /// Accesso ai profili Wi-Fi tramite le API native di Windows (wlanapi.dll).
    /// Niente testo di netsh da interpretare: funziona con Windows in qualsiasi lingua
    /// e con qualsiasi carattere nei nomi di rete.
    /// </summary>
    public static class WlanService
    {
        private const int ErrorAccessDenied = 5;
        private const int ErrorServiceNotActive = 1062;
        private const int ErrorBadProfile = 1206;

        // =====================================================================
        //  Operazioni
        // =====================================================================

        /// <summary>Tutti i profili salvati, con password in chiaro se l'app e' elevata.</summary>
        public static List<WifiProfile> GetProfiles()
        {
            using (var s = new Session())
            {
                var list = new List<WifiProfile>();
                // Con piu' schede Wi-Fi lo stesso profilo compare piu' volte: si tiene il primo.
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (Guid itf in s.Interfaces())
                    foreach (string name in s.ProfileNames(itf))
                        if (seen.Add(name))
                            list.Add(s.ReadProfile(itf, name));
                return list;
            }
        }

        /// <summary>Scrive il profilo in un file XML, nello stesso formato di "netsh wlan export".</summary>
        public static void Export(WifiProfile p, string folder)
        {
            if (p.Xml.Length == 0) throw new InvalidOperationException(L.T("profilo non leggibile", "profile not readable"));
            string content = "<?xml version=\"1.0\"?>\r\n" + p.Xml;
            File.WriteAllText(ExportPath(p.Name, folder), content, new UTF8Encoding(false));
        }

        /// <summary>
        /// Installa il profilo per tutti gli utenti, su ogni scheda Wi-Fi.
        /// Solleva un'eccezione con il motivo se non riesce su nessuna scheda.
        /// </summary>
        public static void Import(WifiProfile p)
        {
            using (var s = new Session())
            {
                string error = null;
                bool done = false;
                foreach (Guid itf in s.Interfaces())
                {
                    string e = s.SetProfile(itf, p.Xml);
                    if (e == null) done = true; else error = e;
                }
                if (!done) throw new InvalidOperationException(error);
            }
        }

        /// <summary>
        /// Nome del file di export. Reti diverse possono dare lo stesso nome ("Casa" e "casa",
        /// "A/B" e "A?B"): in quel caso si aggiunge un numero invece di sovrascrivere.
        /// </summary>
        private static string ExportPath(string name, string folder)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string safe = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
            if (safe.Length > 100) safe = safe.Substring(0, 100);
            for (int i = 1; ; i++)
            {
                string path = Path.Combine(folder, "Wi-Fi-" + safe + (i == 1 ? "" : " (" + i + ")") + ".xml");
                if (!File.Exists(path) || WifiProfile.FromFile(path)?.Name == name) return path;
            }
        }

        // =====================================================================
        //  Sessione wlanapi
        // =====================================================================
        private sealed class Session : IDisposable
        {
            private readonly IntPtr _handle;

            public Session()
            {
                int rc;
                try { rc = WlanOpenHandle(2, IntPtr.Zero, out _, out _handle); }
                catch (DllNotFoundException)
                {
                    throw new InvalidOperationException(L.T("Il Wi-Fi non è disponibile in questa edizione di Windows.", "Wi-Fi is not available in this edition of Windows."));
                }
                if (rc == ErrorServiceNotActive)
                    throw new InvalidOperationException(L.T("Il servizio Wi-Fi di Windows (WlanSvc) non è attivo.", "The Windows Wi-Fi service (WlanSvc) is not running."));
                Check(rc);
            }

            public void Dispose() => WlanCloseHandle(_handle, IntPtr.Zero);

            public List<Guid> Interfaces()
            {
                Check(WlanEnumInterfaces(_handle, IntPtr.Zero, out IntPtr ptr));
                List<Guid> list = ReadList<InterfaceInfo>(ptr).Select(i => i.Guid).ToList();
                if (list.Count == 0)
                    throw new InvalidOperationException(L.T("Nessuna scheda Wi-Fi trovata su questo PC.", "No Wi-Fi adapter found on this PC."));
                return list;
            }

            public IEnumerable<string> ProfileNames(Guid itf)
            {
                Check(WlanGetProfileList(_handle, ref itf, IntPtr.Zero, out IntPtr ptr));
                return ReadList<ProfileInfo>(ptr).Select(p => p.Name);
            }

            public WifiProfile ReadProfile(Guid itf, string name)
            {
                int flags = 4; // WLAN_PROFILE_GET_PLAINTEXT_KEY
                int rc = WlanGetProfile(_handle, ref itf, name, IntPtr.Zero, out IntPtr ptr, ref flags, out _);
                if (rc == ErrorAccessDenied)
                {
                    flags = 0; // senza privilegi: almeno i dati, con la chiave cifrata
                    rc = WlanGetProfile(_handle, ref itf, name, IntPtr.Zero, out ptr, ref flags, out _);
                }
                if (rc != 0) return WifiProfile.Unreadable(name);
                try { return WifiProfile.Parse(Marshal.PtrToStringUni(ptr)) ?? WifiProfile.Unreadable(name); }
                finally { WlanFreeMemory(ptr); }
            }

            /// <summary>null se riuscito, altrimenti il motivo dell'errore.</summary>
            public string SetProfile(Guid itf, string xml)
            {
                // flags 0 = profilo per tutti gli utenti; overwrite = aggiorna se esiste gia'
                int rc = WlanSetProfile(_handle, ref itf, 0, xml, null, true, IntPtr.Zero, out int reason);
                if (rc == 0) return null;
                if (rc == ErrorBadProfile && reason != 0)
                {
                    var sb = new StringBuilder(512);
                    if (WlanReasonCodeToString(reason, sb.Capacity, sb, IntPtr.Zero) == 0 && sb.Length > 0)
                        return sb.ToString().Trim();
                }
                return new Win32Exception(rc).Message;
            }

            private static void Check(int rc)
            {
                if (rc != 0) throw new Win32Exception(rc);
            }

            /// <summary>Legge una lista wlanapi (DWORD conteggio, DWORD indice, elementi) e la libera.</summary>
            private static List<T> ReadList<T>(IntPtr ptr) where T : struct
            {
                try
                {
                    int count = Marshal.ReadInt32(ptr);
                    int size = Marshal.SizeOf(typeof(T));
                    var list = new List<T>(count);
                    for (int i = 0; i < count; i++)
                        list.Add((T)Marshal.PtrToStructure(IntPtr.Add(ptr, 8 + i * size), typeof(T)));
                    return list;
                }
                finally { WlanFreeMemory(ptr); }
            }
        }

        // =====================================================================
        //  P/Invoke
        // =====================================================================
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct InterfaceInfo
        {
            public Guid Guid;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Description;
            public int State;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct ProfileInfo
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Name;
            public int Flags;
        }

        [DllImport("wlanapi.dll")]
        private static extern int WlanOpenHandle(int clientVersion, IntPtr reserved, out int negotiatedVersion, out IntPtr handle);

        [DllImport("wlanapi.dll")]
        private static extern int WlanCloseHandle(IntPtr handle, IntPtr reserved);

        [DllImport("wlanapi.dll")]
        private static extern void WlanFreeMemory(IntPtr memory);

        [DllImport("wlanapi.dll")]
        private static extern int WlanEnumInterfaces(IntPtr handle, IntPtr reserved, out IntPtr list);

        [DllImport("wlanapi.dll")]
        private static extern int WlanGetProfileList(IntPtr handle, ref Guid itf, IntPtr reserved, out IntPtr list);

        [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)]
        private static extern int WlanGetProfile(IntPtr handle, ref Guid itf, string name, IntPtr reserved,
            out IntPtr xml, ref int flags, out int access);

        [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)]
        private static extern int WlanSetProfile(IntPtr handle, ref Guid itf, int flags, string xml, string security,
            [MarshalAs(UnmanagedType.Bool)] bool overwrite, IntPtr reserved, out int reason);

        [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)]
        private static extern int WlanReasonCodeToString(int reason, int size, StringBuilder buffer, IntPtr reserved);
    }
}
