namespace RpCompanion.Models;

/// <summary>Wie groß der Griff einer Bildlaufleiste ist und wo er steht.</summary>
public static class ScrollThumb
{
    /// <param name="track">Länge der Leiste.</param>
    /// <param name="view">Sichtbare Höhe des Verlaufs.</param>
    /// <param name="scroll">Scrollstand, 0 ganz oben.</param>
    /// <param name="scrollMax">Größter Scrollstand.</param>
    /// <param name="minimum">So kurz wird der Griff höchstens, damit man ihn noch trifft.</param>
    /// <returns>Abstand des Griffs vom oberen Ende der Leiste und seine Länge.</returns>
    public static (float Top, float Length) Place(float track, float view, float scroll, float scrollMax, float minimum)
    {
        if (track <= 0)
            return (0, 0);

        if (scrollMax <= 0)
            return (0, track);

        var length = Math.Clamp(track * view / (view + scrollMax), Math.Min(minimum, track), track);
        return ((track - length) * Math.Clamp(scroll / scrollMax, 0, 1), length);
    }

    /// <summary>Der Scrollstand, wenn das obere Ende des Griffs bei <paramref name="top"/> liegt.</summary>
    public static float ScrollFor(float top, float track, float length, float scrollMax)
    {
        var room = track - length;
        return room <= 0 ? 0 : Math.Clamp(top / room, 0, 1) * scrollMax;
    }
}
