namespace RpCompanion.Models;

/// <summary>Womit Chat, Snooper und Schreibfenster geschrieben sind. Die Zahlen stehen in den Einstellungen.</summary>
public enum ChatFont
{
    /// <summary>In jeder Größe scharf; wer in Dalamud eine eigene Schrift gewählt hat, sieht diese.</summary>
    NotoSans = 0,

    /// <summary>Die Schrift, die in Dalamud eingestellt ist.</summary>
    Dalamud = 1,

    // 2 war in der Beta 0.5.21.0 eine andere Schrift und bleibt frei.
    AtkinsonHyperlegible = 3,
    OpenSans = 4,
    FiraSans = 5,
    RobotoCondensed = 6,

    /// <summary>Mit Serifen, wie in einem Buch.</summary>
    Gelasio = 7,

    /// <summary>Für Menschen mit Legasthenie; kommt nur mit dem Legasthenie-Modus, nicht zur Auswahl.</summary>
    OpenDyslexic = 8,
}
