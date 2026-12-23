namespace RpCompanion.Models;

/// <summary>Womit Chat, Snooper und Schreibfenster geschrieben sind. Die Zahlen stehen in den Einstellungen.</summary>
public enum ChatFont
{
    /// <summary>In jeder Größe scharf; wer in Dalamud eine eigene Schrift gewählt hat, sieht diese.</summary>
    NotoSans = 0,

    /// <summary>Die Schrift, die in Dalamud eingestellt ist.</summary>
    Dalamud = 1,

    /// <summary>Schmal wie im Chat von WoW, siehe <see cref="Services.NarrowFont"/>.</summary>
    ArialNarrow = 2,
}
