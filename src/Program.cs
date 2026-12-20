using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WiFiManager
{
    internal static class Program
    {
        // Valore "Release" del registro corrispondente a .NET Framework 4.8
        private const int Net48Release = 528040;

        [STAThread]
        private static void Main()
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveEmbedded;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (!HasNet48())
            {
                MessageBox.Show(
                    L.T("Serve .NET Framework 4.8, già incluso in Windows 11 e in Windows 10 dalla versione 1903.\n", ".NET Framework 4.8 is required. It is included in Windows 11 and in Windows 10 from version 1903.\n") +
                    L.T("Aggiorna Windows e riprova.", "Update Windows and try again."),
                    "Windows WiFi Migrator Tool", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Run();
        }

        // Separato da Main: il resto dell'app si carica solo dopo i controlli qui sopra.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Run()
        {
            // Al cambio lingua la finestra si chiude e viene ricreata, mantenendo il suo stato.
            MainForm form = null;
            do
            {
                form = new MainForm(form);
                Application.Run(form);
            }
            while (form.LanguageChanged);
        }

        private static bool HasNet48()
        {
            using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"))
                return key?.GetValue("Release") is int release && release >= Net48Release;
        }

        /// <summary>Carica QRCoder.dll dalle risorse dell'exe.</summary>
        private static Assembly ResolveEmbedded(object sender, ResolveEventArgs e)
        {
            string file = new AssemblyName(e.Name).Name + ".dll";
            using (Stream s = typeof(Program).Assembly.GetManifestResourceStream(file))
            {
                if (s == null) return null;
                using (var ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return Assembly.Load(ms.ToArray());
                }
            }
        }
    }
}
