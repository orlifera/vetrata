namespace Vetrata.Core;

public enum KeyAction { None, Open, OpenBack, Next, Previous, Up, Down, Choose, Cancel }

/// What a key means. Everything it does not know is passed on.
///
/// Two rules keep keys from getting stuck in other programs. The release of a key is kept from them only if its press was.
/// And Alt always goes through, both ways.
public sealed class Keys
{
    public const int Tab = 0x09, Return = 0x0D, Escape = 0x1B, Left = 0x25, Up = 0x26, Right = 0x27, Down = 0x28;
    /// A held key repeats within a second. After a longer silence it is a new press, and the release was missed.
    const long Repeat = 1200;
    readonly long[] kept = new long[256];
    volatile bool open;
    public bool Open { get => open; set => open = value; }

    static bool Alt(int k) => k is 0x12 or 0xA4 or 0xA5;
    static bool Shift(int k) => k is 0x10 or 0xA0 or 0xA1;
    static bool Modifier(int k) => Alt(k) || Shift(k) || k is 0x11 or 0xA2 or 0xA3 or 0x5B or 0x5C;
    /// Whether Read needs to know about Shift and the others. Asking Windows for them on every key would be a waste.
    public bool Cares(int key, bool up) => !up && (open || key == Tab);

    /// `alt`, `shift` and `other` (Ctrl or Windows) are held. `down`: Windows already had this key as pressed. `now` is in milliseconds, never 0.
    /// Keep means that nobody else gets the key.
    public (KeyAction Action, bool Keep) Read(int key, bool up, bool alt, bool shift, bool other, bool down, long now)
    {
        if (key is < 0 or > 255) return (KeyAction.None, false);
        if (up)
        {
            if (kept[key] != 0) { kept[key] = 0; return (KeyAction.None, true); }
            if (open && Alt(key)) { open = false; return (KeyAction.Choose, false); }
            return (KeyAction.None, false);
        }
        if (!open)
        {
            // Still held after it closed the board: not for the window that is now in front.
            if (kept[key] != 0 && now - kept[key] < Repeat) { kept[key] = now; return (KeyAction.None, true); }
            kept[key] = 0;
            if (key != Tab || !alt || other) return (KeyAction.None, false);
            if (!down) kept[key] = now; open = true; return (shift ? KeyAction.OpenBack : KeyAction.Open, true);
        }
        if (Alt(key)) return (KeyAction.None, false);
        if (!alt) { open = false; return (KeyAction.Choose, false); } // the release of Alt was missed
        if (down && Modifier(key)) return (KeyAction.None, false); // held since before the board opened
        if (!down) kept[key] = now;
        bool back = shift || kept[0x10] != 0 || kept[0xA0] != 0 || kept[0xA1] != 0;
        switch (key)
        {
            case Tab: return (back ? KeyAction.Previous : KeyAction.Next, true);
            case Right: return (KeyAction.Next, true);
            case Left: return (KeyAction.Previous, true);
            case Up: return (KeyAction.Up, true);
            case Down: return (KeyAction.Down, true);
            case Return: open = false; return (KeyAction.Choose, true);
            case Escape: open = false; return (KeyAction.Cancel, true);
            default: return (KeyAction.None, true);
        }
    }
}
