using System.Drawing.Imaging;

namespace Ventoy2026.WindowTests;

/// <summary>Answers the message boxes of this thread one by one, and keeps what they said.</summary>
internal sealed class MessageBoxes : IDisposable
{
    private const uint ButtonClick = 0x00F5;
    private const int TextId = 0xFFFF;

    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 150 };
    private readonly Queue<Answer> _answers = new();
    private readonly string? _folder;
    private nint _answered;
    private int _pictures;

    /// <summary>Starts watching.</summary>
    /// <param name="folder">Folder for the pictures, or null.</param>
    public MessageBoxes(string? folder)
    {
        _folder = folder;
        _timer.Tick += (_, _) => AnswerOne();
        _timer.Start();
    }

    /// <summary>Gets what each box said.</summary>
    public List<string> Texts { get; } = [];

    /// <summary>Prepares the answers of the next boxes. A box without one is closed with its safest button.</summary>
    /// <param name="answers">Answers, in order.</param>
    public void Expect(IEnumerable<Answer> answers)
    {
        Texts.Clear();
        _answers.Clear();
        foreach (var answer in answers)
        {
            _answers.Enqueue(answer);
        }
    }

    /// <summary>Saves the whole screen.</summary>
    /// <param name="name">Name of the picture, or null for the next number.</param>
    public void SavePicture(string? name = null)
    {
        if (_folder is null)
        {
            return;
        }

        var bounds = SystemInformation.VirtualScreen;
        using var picture = new Bitmap(bounds.Width, bounds.Height);
        using (var canvas = Graphics.FromImage(picture))
        {
            canvas.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        }

        picture.Save(Path.Combine(_folder, $"{name ?? $"{++_pictures:00}"}.png"), ImageFormat.Png);
    }

    /// <inheritdoc />
    public void Dispose() => _timer.Dispose();

    private static nint FindBox()
    {
        nint found = 0;
        NativeMethods.EnumThreadWindows(NativeMethods.GetCurrentThreadId(), Visit, 0);
        return found;

        bool Visit(nint window, nint state)
        {
            if (NativeMethods.IsWindowVisible(window) && NativeMethods.ReadClass(window) == "#32770")
            {
                found = window;
            }

            return found == 0;
        }
    }

    private static nint FindButton(nint box, Answer answer)
    {
        int[] ids = answer switch
        {
            Answer.Yes => [(int)DialogResult.Yes],
            Answer.No => [(int)DialogResult.No],
            _ => [(int)DialogResult.OK, (int)DialogResult.Cancel]
        };
        return ids.Select(id => NativeMethods.GetDlgItem(box, id)).FirstOrDefault(button => button != 0);
    }

    private void AnswerOne()
    {
        var box = FindBox();
        if (box == 0 || box == _answered)
        {
            return;
        }

        _answered = box;
        Texts.Add(NativeMethods.ReadText(NativeMethods.GetDlgItem(box, TextId)));
        SavePicture();
        var button = _answers.TryDequeue(out var answer) ? FindButton(box, answer) : 0;
        if (button == 0)
        {
            Texts.Add("(this box or its button was not expected)");
            button = new[] { Answer.No, Answer.Accept }.Select(other => FindButton(box, other)).First(other => other != 0);
        }

        NativeMethods.PostMessage(button, ButtonClick, 0, 0);
    }
}
