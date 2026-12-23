using System.Numerics;

namespace RpCompanion.Models;

/// <summary>Wo die Fenster des Messengers beim ersten Mal aufgehen.</summary>
public static class WhisperPlacement
{
    // Sind alle Plätze belegt, liegt die nächste Runde so weit versetzt darüber.
    private const float Offset = 30;

    /// <summary>
    /// Neben dem Chat, auf der Seite mit mehr Platz: das erste auf seiner Höhe, die weiteren
    /// darüber oder darunter, je nachdem, wo der Bildschirm weitergeht, dann in der nächsten Spalte.
    /// </summary>
    /// <param name="number">Das wievielte Fenster, ab 0.</param>
    /// <param name="size">Größe eines Fensters in Pixeln.</param>
    public static Vector2 Start(int number, Vector2 size, ScreenArea screen, ScreenArea chat, float scale)
    {
        var gap = 10 * scale;
        var step = size + new Vector2(gap);
        var screenEnd = screen.Position + screen.Size;
        var chatEnd = chat.Position + chat.Size;

        var roomRight = screenEnd.X - chatEnd.X;
        var roomLeft = chat.Position.X - screen.Position.X;
        var right = roomRight >= roomLeft;
        var columns = Math.Max(1, (int)(Math.Max(roomRight, roomLeft) / step.X));

        var top = Math.Max(screen.Position.Y, Math.Min(chat.Position.Y, screenEnd.Y - size.Y));
        var roomAbove = top - screen.Position.Y;
        var roomBelow = screenEnd.Y - top - size.Y;
        var up = roomAbove > roomBelow;
        var rows = 1 + (int)(Math.Max(0, Math.Max(roomAbove, roomBelow)) / step.Y);

        var place = number % (rows * columns);
        var (column, row) = (place / rows, place % rows);
        var x = right ? chatEnd.X + gap + column * step.X : chat.Position.X - step.X - column * step.X;
        var y = top + (up ? -row : row) * step.Y;
        var round = number / (rows * columns) * Offset * scale;
        return ScreenBounds.Clamp(new Vector2(x, y) + new Vector2(round), size, [screen]);
    }
}
