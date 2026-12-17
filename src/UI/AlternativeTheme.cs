namespace UI;

// Optional source pack. The same controls and settings models serve both themes.
public sealed partial class StylePack
{
    public static StylePack Alternative { get; } = new("Alternative",
        0x1E2126, 0x262A30, 0x2D3239, 0x15181C, 0x464C56, 0xE6E8EB, 0x969CA2, 0xECD46E, 0x2F6092, 0xBF4A3A, 16);
}
