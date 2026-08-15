namespace MacroPad.Infrastructure.Platform.X11;

public sealed class ModifierTracker(Action<uint>? releaseAction = null) : IDisposable
{
    private readonly List<uint> _heldKeycodes = [];

    public void RecordPress(uint keycode)
    {
        if (!_heldKeycodes.Contains(keycode))
        {
            _heldKeycodes.Add(keycode);
        }
    }

    public void RecordRelease(uint keycode)
    {
        _heldKeycodes.Remove(keycode);
    }

    public void ReleaseAll(Action<uint>? customReleaseAction = null)
    {
        var action = customReleaseAction ?? releaseAction;
        if (action is null)
        {
            _heldKeycodes.Clear();
            return;
        }

        var keysToRelease = _heldKeycodes.ToList();
        foreach (var keycode in keysToRelease)
        {
            try
            {
                action(keycode);
            }
            catch
            {
                // Best effort release
            }
        }

        _heldKeycodes.Clear();
    }

    public void Dispose()
    {
        ReleaseAll();
    }
}
