namespace MacroPad.Infrastructure.Platform.X11;

public interface IX11NativeDriver
{
    bool IsAvailable { get; }
    uint KeysymFromKeyName(string keyName);
    uint KeycodeFromKeysym(uint keysym);
    void PressKey(uint keycode);
    void ReleaseKey(uint keycode);
    void Flush();
}

public sealed record KeyEventLog(string KeysymName, uint Keycode, bool IsPress);

public sealed class MockX11Driver : IX11NativeDriver
{
    private readonly Dictionary<string, uint> _keyMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ctrl"] = 10, ["control"] = 10, ["control_l"] = 10,
        ["alt"] = 20, ["alt_l"] = 20,
        ["shift"] = 30, ["shift_l"] = 30,
        ["super"] = 40, ["meta"] = 40, ["super_l"] = 40,
        ["t"] = 50, ["a"] = 51, ["b"] = 52, ["c"] = 53,
        ["enter"] = 60, ["space"] = 61, ["tab"] = 62
    };

    private readonly HashSet<uint> _currentlyHeld = [];

    public List<KeyEventLog> Events { get; } = [];
    public string? ThrowOnKey { get; set; }
    public bool IsAvailable => true;

    public uint KeysymFromKeyName(string keyName)
    {
        return _keyMap.TryGetValue(keyName, out var code) ? code : 999;
    }

    public uint KeycodeFromKeysym(uint keysym) => keysym;

    public void PressKey(uint keycode)
    {
        var keyName = _keyMap.FirstOrDefault(x => x.Value == keycode).Key ?? keycode.ToString();
        if (ThrowOnKey is not null && string.Equals(keyName, ThrowOnKey, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Mock driver simulated failure on key '{keyName}'");
        }

        _currentlyHeld.Add(keycode);
        Events.Add(new KeyEventLog(keyName, keycode, IsPress: true));
    }

    public void ReleaseKey(uint keycode)
    {
        var keyName = _keyMap.FirstOrDefault(x => x.Value == keycode).Key ?? keycode.ToString();
        _currentlyHeld.Remove(keycode);
        Events.Add(new KeyEventLog(keyName, keycode, IsPress: false));
    }

    public void Flush() { }

    public bool AreAllKeysReleased() => _currentlyHeld.Count == 0;
}
