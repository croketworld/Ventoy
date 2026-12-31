using System.Diagnostics;
using System.Reflection;
using Ventoy2026.Core.Localization;
using Ventoy2026.WinForms.Forms;
using Ventoy2026.WinForms.Services;

namespace Ventoy2026.WindowTests;

/// <summary>Installs on each simulated drive from the real window and checks every message box.</summary>
internal static class Program
{
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(60);

    /// <summary>Usage: Ventoy2026.WindowTests.exe [simulated console] [folder for the pictures] [es or en, or nothing for both].</summary>
    /// <param name="args">Arguments.</param>
    /// <returns>0 if everything is right.</returns>
    [STAThread]
    public static int Main(string[] args)
    {
        if (Environment.GetEnvironmentVariable("VENTOY_DISPOSABLE_WINDOWS") != "1")
        {
            Console.WriteLine("It opens windows: it only runs with VENTOY_DISPOSABLE_WINDOWS=1.");
            return 2;
        }

        if (args is not [var console, var pictures, .. var only] || !File.Exists(console) || !IsSimulated(console))
        {
            Console.WriteLine("Give the simulated console and a folder for the pictures.");
            return 2;
        }

        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.Dark);
        var wrong = 0;
        AppLanguage[] languages = only is ["es"] ? [AppLanguage.Spanish] : only is ["en"] ? [AppLanguage.English] : [AppLanguage.Spanish, AppLanguage.English];
        foreach (var language in languages)
        {
            var folder = Directory.CreateDirectory(Path.Combine(pictures, language.ToString())).FullName;
            wrong += CheckWindow(console, language, folder);
        }

        Console.WriteLine(wrong == 0 ? "Everything is right." : $"{wrong} wrong.");
        return wrong == 0 ? 0 : 1;
    }

    /// <summary>The real console is never used here: it would see the drives of this computer.</summary>
    private static bool IsSimulated(string console)
    {
        using var program = Process.Start(new ProcessStartInfo(console, ["list", "--json"]) { RedirectStandardOutput = true });
        return program?.StandardOutput.ReadToEnd().Contains("SIMULADO 1", StringComparison.Ordinal) == true;
    }

    private static int CheckWindow(string console, AppLanguage language, string folder)
    {
        var texts = new LocalizationService(language);
        var wrong = 1;
        using var form = new MainForm(new VentoyCliClient(console), texts);
        using var boxes = new MessageBoxes(folder);
        form.Shown += async (_, _) =>
        {
            wrong = await CheckCasesAsync(form, texts, boxes) + await CheckLanguagesAsync(form, texts, boxes);
            form.Close();
        };
        Application.Run(form);
        return wrong;
    }

    private static async Task<int> CheckCasesAsync(MainForm form, LocalizationService texts, MessageBoxes boxes)
    {
        var drives = Get<ComboBox>(form, "_cmbInstallDrive");
        var install = Get<Button>(form, "_btnInstallRun");
        var tabs = Get<Control>(form, "_tabs");
        if (!await WaitAsync(() => tabs.Enabled && drives.Items.Count == 6))
        {
            Console.WriteLine($"WRONG {texts.CurrentLocaleCode}: the drives are not in the list.");
            return 1;
        }

        var wrong = 0;
        foreach (var item in InstallCase.Create(texts))
        {
            drives.SelectedIndex = item.Drive;
            boxes.Expect(item.Boxes.Select(box => box.Answer));
            install.PerformClick();
            var ended = await WaitAsync(() => tabs.Enabled && drives.Items.Count == 6 && boxes.Texts.Count >= item.Boxes.Count);
            var isRight = ended
                && boxes.Texts.Count == item.Boxes.Count
                && item.Boxes.Zip(boxes.Texts).All(pair => pair.Second.Contains(pair.First.Text, StringComparison.Ordinal))
                && !boxes.Texts.Any(text => text.Contains("Y/N", StringComparison.Ordinal));
            Console.WriteLine($"{(isRight ? "ok   " : "WRONG")} {texts.CurrentLocaleCode} {item.Name}");
            if (!isRight)
            {
                wrong++;
                boxes.Texts.ForEach(text => Console.WriteLine($"      {text}"));
            }
        }

        return wrong;
    }

    /// <summary>Changes the language with the window open: every text must change, except those equal in both.</summary>
    private static async Task<int> CheckLanguagesAsync(MainForm form, LocalizationService texts, MessageBoxes boxes)
    {
        string[] equal = ["Ventoy 2026", "https://", "Dry-Run", "OpenSSH Server:", "Windows 11 LabConfig:", "Alias", "Def.", "#", "Ventoy", "GPT", "NTFS", "FAT32", "UDF", "ventoy2026 "];
        Get<Label>(form, "_lblStage").Name = "stage";
        var first = await SeeTabsAsync(form, texts, boxes);
        var list = Get<ComboBox>(form, "_cmbLanguage");
        list.SelectedIndex = list.Items.Cast<string>().ToList().FindIndex(item => item.Contains(texts.CurrentLanguage == AppLanguage.Spanish ? "en-GB" : "es-ES", StringComparison.Ordinal));
        var second = await SeeTabsAsync(form, texts, boxes);
        var same = first.Zip(second).Where(pair => pair.First == pair.Second && !equal.Any(text => pair.First.StartsWith(text, StringComparison.Ordinal))).Select(pair => pair.First).ToList();
        // Windows takes a lone & as the mark of a key and hides it.
        same.AddRange(first.Concat(second).Where(text => text.Contains('&', StringComparison.Ordinal)));
        var isRight = first.Count == second.Count && first.Count > 60 && same.Count == 0;
        Console.WriteLine($"{(isRight ? "ok   " : "WRONG")} {texts.CurrentLocaleCode} {first.Count} texts change with the language");
        same.ForEach(text => Console.WriteLine($"      {text}"));
        return isRight ? 0 : 1;
    }

    private static async Task<List<string>> SeeTabsAsync(MainForm form, LocalizationService texts, MessageBoxes boxes)
    {
        var tabs = Get<TabControl>(form, "_tabs");
        for (var index = 0; index < tabs.TabCount; index++)
        {
            tabs.SelectedIndex = index;
            await Task.Delay(400);
            boxes.SavePicture($"{texts.CurrentLocaleCode}-{index + 1}");
        }

        return [.. TextsOf(form).Where(text => text.Any(char.IsLetter))];
    }

    private static IEnumerable<string> TextsOf(Control control)
    {
        var own = control switch
        {
            ListView list => list.Columns.Cast<ColumnHeader>().Select(column => column.Text),
            // What the last operation said stays as it was.
            Label { Name: "stage" } => [],
            Label or ButtonBase or TabPage or Form => [control.Text],
            _ => []
        };
        return own.Concat(control.Controls.Cast<Control>().SelectMany(TextsOf));
    }

    private static T Get<T>(MainForm form, string field)
        where T : Control =>
        (T)typeof(MainForm).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(form)!;

    private static async Task<bool> WaitAsync(Func<bool> condition)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.Elapsed > LongestWait)
            {
                return false;
            }

            await Task.Delay(100);
        }

        // Another box may still come.
        await Task.Delay(400);
        return condition();
    }
}
