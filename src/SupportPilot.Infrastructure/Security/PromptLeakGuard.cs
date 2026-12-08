using System.Text;

namespace SupportPilot.Infrastructure.Security;

public sealed class PromptLeakGuard
{
    private readonly string[] _markers;
    private readonly int _holdBack;
    private readonly StringBuilder _text = new();
    private int _released;

    public PromptLeakGuard(IEnumerable<string> markers)
    {
        ArgumentNullException.ThrowIfNull(markers);

        _markers = [.. markers.Where(m => !string.IsNullOrWhiteSpace(m))];
        _holdBack = _markers.Length == 0 ? 0 : _markers.Max(m => m.Length) - 1;
    }

    public bool LeakDetected { get; private set; }

    public string Text => _text.ToString();

    public string Append(string delta)
    {
        ArgumentNullException.ThrowIfNull(delta);

        if (LeakDetected)
        {
            return string.Empty;
        }

        _text.Append(delta);
        var text = _text.ToString();
        if (_markers.Any(m => text.Contains(m, StringComparison.OrdinalIgnoreCase)))
        {
            LeakDetected = true;
            return string.Empty;
        }

        return Release(Math.Max(_released, text.Length - _holdBack));
    }

    public string Flush() => LeakDetected ? string.Empty : Release(_text.Length);

    private string Release(int until)
    {
        if (until > 0 && until < _text.Length && char.IsHighSurrogate(_text[until - 1]))
        {
            until--;
        }

        if (until <= _released)
        {
            return string.Empty;
        }

        var ready = _text.ToString(_released, until - _released);
        _released = until;
        return ready;
    }
}
