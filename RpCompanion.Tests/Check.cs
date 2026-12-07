namespace RpCompanion.Tests;

/// <summary>Minimale Prüfhilfe: zählt Fehler und gibt sie aus.</summary>
public static class Check
{
    public static int Passed { get; private set; }

    public static int Failed { get; private set; }

    public static void Equal<T>(string name, T actual, T expected)
    {
        if (EqualityComparer<T>.Default.Equals(actual, expected))
        {
            Passed++;
            return;
        }

        Failed++;

        // Zufallstests könnten sonst tausende Zeilen ausgeben.
        if (Failed <= 20)
            Console.WriteLine($"FEHLER {name}\n  ist:  {actual}\n  soll: {expected}");
    }

    public static void True(string name, bool condition) => Equal(name, condition, true);
}
