using Dalamud.Game.ClientState;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using RpCompanion.Localization;
using RpCompanion.Models;

namespace RpCompanion.Services;

/// <summary>
/// Setzt im Gruppenverlauf Trennlinien, wenn eine neue Gruppe beginnt oder man einen
/// Inhalt (Dungeon, Prüfung, Raid …) betritt.
/// </summary>
public sealed class GroupWatcher : IDisposable
{
    // Die Gruppe wird einmal je Sekunde angesehen; das genügt für eine Trennlinie.
    private const long CheckEvery = 1000;

    private readonly IClientState clientState;
    private readonly IFramework framework;
    private readonly IPartyList partyList;
    private readonly IPlayerState playerState;
    private readonly ICondition condition;
    private readonly ChatLogService chatLog;
    private readonly IPluginLog log;
    private readonly GroupChange group = new();
    private long lastCheck;

    public GroupWatcher(
        IClientState clientState,
        IFramework framework,
        IPartyList partyList,
        IPlayerState playerState,
        ICondition condition,
        ChatLogService chatLog,
        IPluginLog log)
    {
        this.clientState = clientState;
        this.framework = framework;
        this.partyList = partyList;
        this.playerState = playerState;
        this.condition = condition;
        this.chatLog = chatLog;
        this.log = log;

        clientState.ZoneInit += OnZoneInit;
        framework.Update += OnUpdate;
    }

    public void Dispose()
    {
        framework.Update -= OnUpdate;
        clientState.ZoneInit -= OnZoneInit;
    }

    private void OnZoneInit(ZoneInitEventArgs args)
    {
        try
        {
            if (args.ContentFinderCondition.RowId == 0 || args.ContentFinderCondition.ValueNullable is not { } content)
                return;

            var name = Dividers.Capitalize(content.Name.ExtractText().Trim());
            if (name.Length > 0)
                chatLog.AddDivider(L.NewContent(name));
        }
        catch (Exception ex)
        {
            log.Error(ex, "Trennlinie für den Inhalt konnte nicht gesetzt werden.");
        }
    }

    private void OnUpdate(IFramework framework)
    {
        var now = Environment.TickCount64;
        if (now - lastCheck < CheckEvery)
            return;

        lastCheck = now;

        // Nicht schon, wenn Dalamud das Ausloggen meldet: Dann steht die alte Gruppe noch da.
        if (!clientState.IsLoggedIn)
        {
            group.Reset();
            return;
        }

        // Während eines Ladebildschirms kann die Gruppe kurz leer erscheinen.
        if (!playerState.IsLoaded
            || condition[ConditionFlag.BetweenAreas] || condition[ConditionFlag.BetweenAreas51])
        {
            return;
        }

        try
        {
            if (group.Update(Others()))
                chatLog.AddDivider(L.NewGroup);
        }
        catch (Exception ex)
        {
            log.Error(ex, "Gruppe konnte nicht gelesen werden.");
        }
    }

    /// <summary>Die anderen Mitglieder der eigenen Gruppe, auch über Welten hinweg.</summary>
    private unsafe List<ulong> Others()
    {
        var own = playerState.ContentId;
        var others = new List<ulong>();
        for (var i = 0; i < partyList.Length; i++)
        {
            if (partyList[i] is { } member && member.ContentId != own)
                others.Add(member.ContentId);
        }

        // Gruppen über mehrere Welten führt das Spiel getrennt.
        var crossRealm = InfoProxyCrossRealm.Instance();
        if (others.Count == 0 && crossRealm != null && crossRealm->IsInCrossRealmParty
            && crossRealm->LocalPlayerGroupIndex < crossRealm->GroupCount)
        {
            ref var ownGroup = ref crossRealm->CrossRealmGroups[crossRealm->LocalPlayerGroupIndex];
            for (var i = 0; i < ownGroup.GroupMemberCount; i++)
            {
                var id = ownGroup.GroupMembers[i].ContentId;
                if (id != own)
                    others.Add(id);
            }
        }

        return others;
    }
}
