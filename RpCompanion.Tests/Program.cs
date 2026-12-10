using RpCompanion.Tests;

HighlightSegmenterTests.Run();
TextLayoutTests.Run();
MessageSplitterTests.Run();
SplitterSentenceTests.Run();
MessageMergerTests.Run();
TabAndConfigurationTests.Run();
LocalizationTests.Run();
ScreenBoundsTests.Run();
InputAndColorTests.Run();
LinkAndConversationTests.Run();
AdvertFilterTests.Run();
ActCommandTests.Run();
DuplicateTests.Run();
HistoryTests.Run();
NameMaskTests.Run();
SceneAndEditorTests.Run();
BugfixTests.Run();
FreeSpaceTests.Run();

Console.WriteLine(Check.Failed == 0
    ? $"Alle {Check.Passed} Prüfungen bestanden."
    : $"{Check.Failed} Prüfungen fehlgeschlagen, {Check.Passed} bestanden.");

return Check.Failed == 0 ? 0 : 1;
