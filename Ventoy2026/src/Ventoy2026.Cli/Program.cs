using System.Text;
using Ventoy2026.Cli.Cli;
using Ventoy2026.Cli.Ui;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Services;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

try
{
    Console.Title = "Ventoy 2026 by CroketWorld";
}
catch (IOException)
{
    // Safe fallback for non-interactive terminals
}
catch (PlatformNotSupportedException)
{
    // Safe fallback for non-interactive terminals
}

var parsed = CommandLineParser.Parse(args);
var localization = new LocalizationService();

if (!string.IsNullOrWhiteSpace(parsed.LanguageOverride))
{
    localization.TrySetLanguage(parsed.LanguageOverride);
}

var orchestrator = new VentoyOrchestrator(localization, bootMenu: parsed.BootMenu);

// Closing in the middle of a write would leave the drive broken and the installer working on its own.
Console.CancelKeyPress += (_, eventArgs) =>
{
    if (orchestrator.Backend.IsWriting)
    {
        eventArgs.Cancel = true;
        ConsoleRenderer.WriteError(localization.T("install.no_interrupt"));
    }
};

var renderer = new ConsoleRenderer(localization);

if (parsed.Kind == CliCommandKind.Interactive)
{
    var menu = new InteractiveMenu(orchestrator, renderer, dryRun: parsed.DryRun);
    try
    {
        await menu.RunAsync();
        return 0;
    }
    catch (EndOfStreamException)
    {
        // There is nobody to answer the menu.
        return 1;
    }
}

var executor = new CommandExecutor(orchestrator, renderer);
return await executor.ExecuteAsync(parsed);
