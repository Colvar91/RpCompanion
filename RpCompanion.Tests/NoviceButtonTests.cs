using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Tests;

/// <summary>Der Neulings-Knopf unten im Chat.</summary>
public static class NoviceButtonTests
{
    public static void Run()
    {
        Check.Equal("Neulings-Knopf: sonst keiner", NoviceButtons.For(isMember: false, isEligible: false), NoviceButton.None);
        Check.Equal("Neulings-Knopf: teilnehmen", NoviceButtons.For(isMember: false, isEligible: true), NoviceButton.Join);
        Check.Equal("Neulings-Knopf: Liste", NoviceButtons.For(isMember: true, isEligible: true), NoviceButton.Members);

        // Wer "Neuling" mit /nastatus ausblendet, ist trotzdem noch dabei.
        Check.Equal("Neulings-Knopf: ohne Status", NoviceButtons.For(isMember: true, isEligible: false), NoviceButton.Members);

        Check.Equal("Neulings-Knopf: anfangs an", new Configuration().ShowNoviceButton, true);
    }
}
