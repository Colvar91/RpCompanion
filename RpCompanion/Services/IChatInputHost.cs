namespace RpCompanion.Services;

/// <summary>Das eigene Chatfenster aus Sicht der Steuerung des Original-Chats.</summary>
public interface IChatInputHost
{
    /// <summary>Soll das Fenster gerade den Original-Chat ersetzen?</summary>
    bool WantsToReplaceNativeChat { get; }

    /// <summary>
    /// Wahr, wenn das Fenster sichtbar ist und kein ImGui-Textfeld gerade tippt,
    /// Enter also in unser Eingabefeld führen darf.
    /// </summary>
    bool CanTakeEnter { get; }

    void FocusInput();

    /// <summary>Wahr, wenn das Fenster gerade auf dem Bildschirm ist.</summary>
    bool IsShown { get; }

    /// <summary>Im Verlauf ist Text markiert; Strg+C kopiert dann ihn.</summary>
    bool HasSelectedText { get; }

    /// <summary>Hängt Text an die Eingabe an und setzt den Cursor dahinter.</summary>
    void InsertText(string text);
}
