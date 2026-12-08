using FFXIVClientStructs.FFXIV.Client.UI;

namespace RpCompanion.Services;

/// <summary>Die Chat-Töne des Spiels, wie &lt;se.1&gt; bis &lt;se.16&gt;.</summary>
public static class GameSound
{
    public const int Count = 16;

    public static void Play(int number)
    {
        if (number is >= 1 and <= Count)
            UIGlobals.PlayChatSoundEffect((uint)number);
    }
}
