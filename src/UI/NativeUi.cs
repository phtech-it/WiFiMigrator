using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WiFiManager
{
    /// <summary>Piccoli elementi di interfaccia moderni che .NET Framework non offre.</summary>
    internal static class NativeUi
    {
        /// <summary>Testo segnaposto grigio in una casella vuota.</summary>
        public static void SetPlaceholder(TextBox box, string text)
        {
            box.HandleCreated += (s, e) => SendMessage(box.Handle, 0x1501 /* EM_SETCUEBANNER */, (IntPtr)1, text);
        }

        /// <summary>Spazio prima e dopo il paragrafo selezionato, in punti.</summary>
        public static void SetParagraphSpacing(RichTextBox box, int before, int after)
        {
            var pf = new ParaFormat2
            {
                Size = Marshal.SizeOf(typeof(ParaFormat2)),
                Mask = 0x40 | 0x80,          // PFM_SPACEBEFORE | PFM_SPACEAFTER
                SpaceBefore = before * 20,   // in twip
                SpaceAfter = after * 20,
            };
            SendMessage(box.Handle, 0x447 /* EM_SETPARAFORMAT */, IntPtr.Zero, ref pf);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ParaFormat2
        {
            public int Size;
            public uint Mask;
            public short Numbering, Effects;
            public int StartIndent, RightIndent, Offset;
            public short Alignment, TabCount;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public int[] Tabs;
            public int SpaceBefore, SpaceAfter, LineSpacing;
            public short Style;
            public byte LineSpacingRule, OutlineLevel;
            public short ShadingWeight, ShadingStyle, NumberingStart, NumberingStyle, NumberingTab;
            public short BorderSpace, BorderWidth, Borders;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref ParaFormat2 lParam);

        /// <summary>Finestra moderna di scelta cartella; null se annullata.</summary>
        public static string PickFolder(IWin32Window owner, string title, string initial)
        {
            var dlg = (IFileOpenDialog)new FileOpenDialogClass();
            try
            {
                dlg.GetOptions(out uint options);
                dlg.SetOptions(options | 0x20 /* FOS_PICKFOLDERS */ | 0x40 /* FOS_FORCEFILESYSTEM */);
                dlg.SetTitle(title);
                if (Directory.Exists(initial))
                {
                    Guid iid = typeof(IShellItem).GUID;
                    if (SHCreateItemFromParsingName(Path.GetFullPath(initial), IntPtr.Zero, ref iid, out IShellItem start) == 0)
                        dlg.SetFolder(start);
                }
                int hr = dlg.Show(owner.Handle);
                if (hr == unchecked((int)0x800704C7)) return null; // annullato
                Marshal.ThrowExceptionForHR(hr);
                dlg.GetResult(out IShellItem item);
                item.GetDisplayName(0x80058000 /* SIGDN_FILESYSPATH */, out string path);
                return path;
            }
            finally { Marshal.ReleaseComObject(dlg); }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHCreateItemFromParsingName(string path, IntPtr bindCtx, ref Guid iid, out IShellItem item);

        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        private class FileOpenDialogClass { }

        // L'ordine dei metodi riproduce la vtable COM: non modificarlo.
        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOpenDialog
        {
            [PreserveSig] int Show(IntPtr parent);
            void SetFileTypes(uint count, IntPtr types);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IntPtr events, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint options);
            void GetOptions(out uint options);
            void SetDefaultFolder(IShellItem item);
            void SetFolder(IShellItem item);
            void GetFolder(out IShellItem item);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void GetResult(out IShellItem item);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler(IntPtr ctx, ref Guid handler, ref Guid iid, out IntPtr result);
            void GetParent(out IShellItem parent);
            void GetDisplayName(uint form, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        }
    }
}
