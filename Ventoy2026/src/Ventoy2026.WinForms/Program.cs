using Ventoy2026.Core.Localization;
using Ventoy2026.WinForms.Forms;
using Ventoy2026.WinForms.Services;

namespace Ventoy2026.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.Dark);

        var localization = new LocalizationService();
        var cliClient = new VentoyCliClient();

        Application.Run(new MainForm(cliClient, localization));
    }
}
