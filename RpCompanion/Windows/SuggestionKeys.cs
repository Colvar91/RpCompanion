using Dalamud.Bindings.ImGui;
using RpCompanion.Models;

namespace RpCompanion.Windows;

/// <summary>
/// Gibt Pfeiltasten, Enter und Escape der offenen Liste mit Begriffen, wie im Spiel. Das
/// Textfeld darf sie dann nicht sehen: Enter und Escape nähmen ihm den Fokus, und Enter
/// verschickte die halbe Nachricht. Jedes Feld braucht sein eigenes Exemplar.
/// </summary>
public sealed class SuggestionKeys(InputCompletion completion)
{
    private static readonly ImGuiKey[] Keys =
    [
        ImGuiKey.UpArrow, ImGuiKey.DownArrow, ImGuiKey.PageUp, ImGuiKey.PageDown,
        ImGuiKey.Enter, ImGuiKey.KeypadEnter, ImGuiKey.Escape,
    ];

    // Tasten, die der Liste galten, bis zum Loslassen. Sonst sendete ihre Wiederholung, sobald
    // sich die Liste geschlossen hat.
    private readonly HashSet<ImGuiKey> taken = [];
    private readonly List<(ImGuiKey Key, float Duration)> hidden = [];

    /// <summary>Direkt vor dem Textfeld aufrufen, danach immer <see cref="GiveBack"/>.</summary>
    /// <param name="fieldActive">Ob im Feld geschrieben wird.</param>
    public void Take(bool fieldActive)
    {
        hidden.Clear();
        taken.RemoveWhere(key => !ImGui.IsKeyDown(key));

        var open = fieldActive && completion.ChoosesPhrase;
        if (open)
        {
            foreach (var key in Keys)
            {
                // Halten blättert weiter; Enter und Escape zählen je Druck nur einmal.
                if (ImGui.IsKeyPressed(key, key is not (ImGuiKey.Enter or ImGuiKey.KeypadEnter or ImGuiKey.Escape)))
                {
                    taken.Add(key);
                    Press(key);
                }
            }
        }

        foreach (var key in Keys)
        {
            if (open || taken.Contains(key))
                Hide(key);
        }
    }

    /// <summary>Direkt nach dem Textfeld: Alle anderen sehen die Tasten wieder.</summary>
    public void GiveBack()
    {
        foreach (var (key, duration) in hidden)
            ImGuiP.GetKeyData(key).DownDuration = duration;

        hidden.Clear();
    }

    private void Press(ImGuiKey key)
    {
        switch (key)
        {
            case ImGuiKey.UpArrow:
                completion.Move(-1);
                break;
            case ImGuiKey.DownArrow:
                completion.Move(1);
                break;
            case ImGuiKey.PageUp:
                completion.Page(-1);
                break;
            case ImGuiKey.PageDown:
                completion.Page(1);
                break;
            case ImGuiKey.Escape:
                completion.Back();
                break;
            default:
                completion.Accept();
                break;
        }
    }

    // Eine negative Dauer heißt für ImGui: nicht gedrückt.
    private void Hide(ImGuiKey key)
    {
        var data = ImGuiP.GetKeyData(key);
        hidden.Add((key, data.DownDuration));
        data.DownDuration = -1f;
    }
}
