#if WINDOWS
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace DrSounds.WFC
{
    /// <summary>
    /// The Print Setup dialog of Windows, where the user chooses the printer, paper, and orientation, like the MFC
    /// <c>CPrintDialog</c> class with <c>bPrintSetupOnly</c>.
    /// </summary>
    [ToolboxItem(false)]
    public class WFCPrintSetupDialog : CommonDialog
    {
        private const int PD_PRINTSETUP = 0x40;

        // The fields of PRINTDLG that are used here. The rest are zero. It is packed in 32-bit processes only.
        private static readonly int PrintDlgSize = nint.Size == 8 ? 120 : 66;
        private static readonly int OwnerOffset = nint.Size;
        private static readonly int DevModeOffset = nint.Size * 2;
        private static readonly int DevNamesOffset = nint.Size * 3;
        private static readonly int FlagsOffset = nint.Size * 5;

        [DllImport("comdlg32.dll", EntryPoint = "PrintDlgW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PrintDlg(nint printDlg);

        [DllImport("comdlg32.dll")]
        private static extern int CommDlgExtendedError();

        [DllImport("kernel32.dll")]
        private static extern nint GlobalFree(nint memory);

        /// <summary>Gets or sets the settings that the dialog shows and changes. They include the printer.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public PageSettings PageSettings { get; set; } = new();

        /// <inheritdoc/>
        public override void Reset() => PageSettings = new PageSettings();

        /// <inheritdoc/>
        protected override bool RunDialog(IntPtr hwndOwner)
        {
            PrinterSettings printer = PageSettings.PrinterSettings;
            nint devMode = 0;
            nint devNames = 0;
            nint data = Marshal.AllocHGlobal(PrintDlgSize);
            try
            {
                // Without a printer, Windows tells the user to install one.
                if (printer.IsValid)
                {
                    devMode = printer.GetHdevmode(PageSettings);
                    devNames = printer.GetHdevnames();
                }
                Marshal.Copy(new byte[PrintDlgSize], 0, data, PrintDlgSize);
                Marshal.WriteInt32(data, PrintDlgSize);
                Marshal.WriteIntPtr(data, OwnerOffset, hwndOwner);
                Marshal.WriteIntPtr(data, DevModeOffset, devMode);
                Marshal.WriteIntPtr(data, DevNamesOffset, devNames);
                Marshal.WriteInt32(data, FlagsOffset, PD_PRINTSETUP);
                bool accepted = PrintDlg(data);
                // The dialog can have replaced the memory.
                devMode = Marshal.ReadIntPtr(data, DevModeOffset);
                devNames = Marshal.ReadIntPtr(data, DevNamesOffset);
                if (!accepted)
                {
                    int error = CommDlgExtendedError();
                    if (error != 0)
                        System.Diagnostics.Trace.TraceWarning($"The Print Setup dialog failed with error 0x{error:X}.");
                    return false;
                }
                if (devNames != 0)
                    printer.SetHdevnames(devNames);
                if (devMode != 0)
                {
                    printer.SetHdevmode(devMode);
                    PageSettings.SetHdevmode(devMode);
                }
                return true;
            }
            finally
            {
                if (devMode != 0)
                    GlobalFree(devMode);
                if (devNames != 0)
                    GlobalFree(devNames);
                Marshal.FreeHGlobal(data);
            }
        }
    }
}
#else
using System.ComponentModel;

namespace DrSounds.WFC
{
    /// <summary>The Print Setup dialog, like the MFC <c>CPrintDialog</c> class with <c>bPrintSetupOnly</c>.</summary>
    [ToolboxItem(false)]
    public class WFCPrintSetupDialog : CommonDialog
    {
        /// <summary>Gets or sets the settings that the dialog shows and changes. They include the printer.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public PageSettings PageSettings { get; set; } = new();

        /// <inheritdoc/>
        public override void Reset() => PageSettings = new PageSettings();

        /// <inheritdoc/>
        protected override bool RunDialog(IntPtr hwndOwner)
        {
            using PageSetupDialog dialog = new() { PageSettings = PageSettings, PrinterSettings = PageSettings.PrinterSettings };
            return dialog.ShowDialog() == DialogResult.OK;
        }
    }
}
#endif
