using Dalamud.Bindings.ImGui;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>Klicks auf Nachrichten und ihre Links. Jedes Fenster braucht seine eigene Instanz.</summary>
public sealed class MessageClicks(ChatMenu menu, ChatActions actions)
{
    // Rechte Taste auf dem Verlauf gedrückt; Kameradrehen beginnt woanders.
    private bool rightPressed;

    /// <summary>Nach dem Zeichnen der Nachrichten im selben Fensterbereich aufrufen.</summary>
    /// <param name="entry">Die Nachricht unter dem Mauszeiger, sonst null.</param>
    /// <param name="link">Der Link unter dem Mauszeiger, sonst null.</param>
    /// <param name="whisper">Öffnet das Flüstergespräch mit dieser Person.</param>
    /// <param name="selected">Liefert den markierten Text; null, wenn hier nichts markiert ist.</param>
    public void Handle(ChatEntry? entry, ChatLink? link, Action<PlayerLink> whisper, Func<string>? selected)
    {
        if (entry is not null)
        {
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Right))
                rightPressed = true;

            HandleClick(link, entry, selected);
        }

        if (ImGui.IsMouseReleased(ImGuiMouseButton.Right))
            rightPressed = false;

        menu.Draw(whisper);
    }

    /// <summary>
    /// Rechtsklick öffnet das Menü. Linksklick zeigt Karte und Gruppensuche direkt,
    /// bei Namen, Gegenständen und Webadressen ebenfalls das Menü.
    /// </summary>
    private void HandleClick(ChatLink? link, ChatEntry entry, Func<string>? selected)
    {
        if (ImGui.IsMouseReleased(ImGuiMouseButton.Right))
        {
            if (rightPressed && ImGui.GetMouseDragDelta(ImGuiMouseButton.Right).LengthSquared() == 0)
                menu.Open(link, entry, selected?.Invoke());

            return;
        }

        // Wer mit der Maus das Fenster verschiebt oder Text markiert, klickt nichts an.
        if (link is null || !ImGui.IsMouseReleased(ImGuiMouseButton.Left)
            || ImGui.GetMouseDragDelta(ImGuiMouseButton.Left).LengthSquared() > 0)
        {
            return;
        }

        switch (link)
        {
            case MapLink map:
                actions.ShowOnMap(map);
                break;
            case PartyLink party:
                actions.ShowPartyListing(party);
                break;
            default:
                menu.Open(link, entry);
                break;
        }
    }
}
