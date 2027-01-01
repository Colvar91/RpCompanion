using RpCompanion.Models;
using RpCompanion.Windows;

namespace RpCompanion.Services;

/// <summary>Sammelt vor einem Update alles ein, was der Chat gerade weiß, und verteilt es danach wieder.</summary>
public sealed class SessionKeeper(
    ChatLogService chatLog,
    ChatSender chatSender,
    ChatWindow chatWindow,
    WhisperWindows whisperWindows,
    ReadMentions readMentions,
    InputHistory written,
    NameMask nameMask,
    Snooper snooper,
    PersonIds personIds)
{
    /// <summary>Erst, wenn das Plugin ausgeht: Ein laufender Versand hört auf, und Entwürfe ziehen um.</summary>
    public SessionSnapshot Keep(ulong character)
    {
        // Was noch nicht raus ist, wird wieder ein Entwurf.
        chatSender.Interrupt();

        // Vor dem Chatfenster: Es bekommt die Entwürfe der Flüsterfenster.
        var places = whisperWindows.Keep();
        var entries = chatLog.GetEntries();
        return chatWindow.Keep(new SessionSnapshot
        {
            Character = character,
            LastId = chatLog.LastId,
            Entries = entries,
            ReadMentions = readMentions.Among(entries),
            WhisperWindows = places,
            Sent = written.Keep(),
            Pseudonyms = nameMask.Keep(),
            Snooped = snooper.Person is { } person ? new KeptPerson(person.Name, person.World) : null,
            SnooperPinned = snooper.Pinned,
            Persons = personIds.Keep(),
        });
    }

    public void Restore(SessionSnapshot session)
    {
        chatLog.Restore(session.Entries);
        readMentions.Restore(session.ReadMentions);
        personIds.Restore(session.Persons);
        nameMask.Restore(session.Pseudonyms);
        snooper.Restore(session.Snooped, session.SnooperPinned);
        written.Restore(session.Sent);
        whisperWindows.Restore(session.WhisperWindows);
        chatWindow.Restore(session);
    }
}
