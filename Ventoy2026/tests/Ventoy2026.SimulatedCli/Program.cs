using System.Text;
using Ventoy2026.Cli.Cli;
using Ventoy2026.Cli.Ui;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Services;
using Ventoy2026.SimulatedCli;

Console.OutputEncoding = Encoding.UTF8;
var command = CommandLineParser.Parse(args);
var texts = new LocalizationService();
if (!string.IsNullOrWhiteSpace(command.LanguageOverride))
{
    texts.TrySetLanguage(command.LanguageOverride);
}

var orchestrator = new VentoyOrchestrator(texts, new SimulatedDetector(), SimulatedBackend.Create(texts, command.DriveTarget));
return await new CommandExecutor(orchestrator, new ConsoleRenderer(texts)).ExecuteAsync(command);
