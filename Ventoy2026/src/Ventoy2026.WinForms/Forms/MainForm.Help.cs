using System.ComponentModel;
using System.Diagnostics;

namespace Ventoy2026.WinForms.Forms;

public sealed partial class MainForm
{
    private void WireHelpEvents()
    {
        _lnkWebsite.LinkClicked += (_, _) => OpenExternalUrl("https://croket.tech");
    }

    private static void OpenExternalUrl(string url)
    {
        var info = new ProcessStartInfo(url) { UseShellExecute = true };
        TryStartShellProcess(info);
    }

    private static void TryStartShellProcess(ProcessStartInfo info)
    {
        try { Process.Start(info); }
        catch (Win32Exception) { }
        catch (InvalidOperationException) { }
    }
}
