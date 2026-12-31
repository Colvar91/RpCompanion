using System.Runtime.InteropServices;
using System.Text;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Befehle wie "/friendlist add" nehmen keinen Namen an, nur Platzhalter wie &lt;t&gt;. Hier
/// gibt es einen eigenen, für den das Spiel den gewünschten Namen einsetzt; so geht der Befehl
/// auch bei jemandem, der nicht in der Nähe ist.
/// </summary>
public sealed unsafe class NamePlaceholder : IDisposable
{
    private const int BufferSize = 128;

    // Der Aufruf, mit dem das Spiel einen Platzhalter in einem Befehl zum Namen auflöst. In
    // FFXIVClientStructs hat er noch keinen Namen; ChatTwo benutzt dieselbe Stelle.
    private const string ResolveSignature = "E8 ?? ?? ?? ?? 48 85 C0 0F 84 ?? ?? ?? ?? 48 8B D0 49 8D 4F";

    private delegate nint Resolve(nint module, byte* placeholder, byte unknown1, byte unknown2);

    private readonly IPluginLog log;
    private readonly Hook<Resolve>? hook;

    // Zufällig, damit ihn niemand aus Versehen schreibt.
    private readonly string placeholder = $"<{Guid.NewGuid():N}>";
    private readonly byte[] placeholderBytes;
    private readonly nint buffer = Marshal.AllocHGlobal(BufferSize);
    private string? name;

    public NamePlaceholder(IGameInteropProvider interop, IPluginLog log)
    {
        this.log = log;
        placeholderBytes = Encoding.UTF8.GetBytes(placeholder);

        try
        {
            hook = interop.HookFromSignature<Resolve>(ResolveSignature, Detour);
            hook.Enable();
        }
        catch (Exception ex)
        {
            // Etwa nach einem Spielupdate: Das Plugin soll trotzdem laufen.
            log.Warning(ex, "Freundschaftsanfragen und Schwarze Liste gehen nur bei Personen in der Nähe.");
        }
    }

    /// <summary>Ob der nächste Befehl diese Person nennen kann.</summary>
    public bool Works(PlayerLink player) => hook is not null && FullName(player) is not null;

    /// <summary>Der Platzhalter für den nächsten Befehl; null, wenn es nicht geht. Er gilt nur einmal.</summary>
    public string? For(PlayerLink player)
    {
        name = hook is null ? null : FullName(player);
        return name is null ? null : placeholder;
    }

    public void Dispose()
    {
        hook?.Dispose();
        Marshal.FreeHGlobal(buffer);
    }

    // Ohne die Welt träfe es womöglich jemand anderen, der genauso heißt.
    private static string? FullName(PlayerLink player) =>
        player.World is { Length: > 0 } world && Encoding.UTF8.GetByteCount($"{player.Name}@{world}") < BufferSize
            ? $"{player.Name}@{world}"
            : null;

    private nint Detour(nint module, byte* text, byte unknown1, byte unknown2)
    {
        try
        {
            if (name is { } wanted && text != null
                && MemoryMarshal.CreateReadOnlySpanFromNullTerminated(text).SequenceEqual(placeholderBytes))
            {
                name = null;
                var target = new Span<byte>((void*)buffer, BufferSize);
                target[Encoding.UTF8.GetBytes(wanted, target)] = 0;
                return buffer;
            }
        }
        catch (Exception ex)
        {
            log.Error(ex, "Platzhalter konnte nicht aufgelöst werden.");
        }

        return hook!.Original(module, text, unknown1, unknown2);
    }
}
