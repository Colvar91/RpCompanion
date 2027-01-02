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
NameMaskTests.Run();
TooltipPlacementTests.Run();
BattleColorTests.Run();
EditorTests.Run();
BugfixTests.Run();
SnooperAndDividerTests.Run();
PartEchoTests.Run();
MarkerColorTests.Run();
FeedbackTests.Run();
TabOverflowTests.Run();
CharacterSettingsTests.Run();
CompletionTests.Run();
SpellingTests.Run();
ChatFontsTests.Run();
GameLookTests.Run();
ChatRangeTests.Run();
SplitterIntelligenceTests.Run();
SettingsWindowTests.Run();
MessengerTests.Run();
PersonMenuTests.Run();
SetupTests.Run();
TextSelectionTests.Run();
SessionTests.Run();
NoviceButtonTests.Run();

Console.WriteLine(Check.Failed == 0
    ? $"Alle {Check.Passed} Prüfungen bestanden."
    : $"{Check.Failed} Prüfungen fehlgeschlagen, {Check.Passed} bestanden.");

return Check.Failed == 0 ? 0 : 1;
