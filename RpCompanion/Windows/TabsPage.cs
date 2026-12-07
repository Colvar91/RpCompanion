using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RpCompanion.Models;
using RpCompanion.Services;

namespace RpCompanion.Windows;

/// <summary>Einstellungsseite: Tabs anlegen, umbenennen, sortieren, löschen und ihre Kanäle wählen.</summary>
public sealed class TabsPage
{
    private static readonly (string Label, Func<ChatTab> Create)[] Presets =
    [
        ("Leerer Tab", ChatTab.Empty),
        ("Rollenspiel", ChatTab.Roleplay),
        ("Gruppe", ChatTab.Group),
        ("Flüstern", ChatTab.Tell),
        ("Community", ChatTab.Community),
        ("Alle Kanäle", ChatTab.All),
        ("System", ChatTab.SystemMessages),
    ];

    private static readonly (string Title, (ChatChannelKind Kind, string Label)[] Channels)[] Groups =
    [
        ("Rollenspiel",
        [
            (ChatChannelKind.Say, "Sagen"),
            (ChatChannelKind.Yell, "Rufen"),
            (ChatChannelKind.Shout, "Schreien"),
            (ChatChannelKind.CustomEmote, "Emotes (/em)"),
            (ChatChannelKind.StandardEmote, "Spiel-Emotes"),
        ]),
        ("Gruppe und privat",
        [
            (ChatChannelKind.Party, "Gruppe"),
            (ChatChannelKind.Alliance, "Allianz"),
            (ChatChannelKind.PvpTeam, "PvP-Team"),
            (ChatChannelKind.Tell, "Flüstern"),
        ]),
        ("Community",
        [
            (ChatChannelKind.FreeCompany, "Freie Gesellschaft"),
            (ChatChannelKind.NoviceNetwork, "Neulingenhilfe"),
        ]),
        ("Sonstiges",
        [
            (ChatChannelKind.Echo, "Echo"),
            (ChatChannelKind.System, "System, Kampflog und Übriges"),
        ]),
    ];

    private readonly Configuration configuration;
    private readonly Action saveConfiguration;

    private Guid selectedId;

    public TabsPage(Configuration configuration, Action saveConfiguration)
    {
        this.configuration = configuration;
        this.saveConfiguration = saveConfiguration;
    }

    public void Select(Guid tabId) => selectedId = tabId;

    public void Add(ChatTab tab)
    {
        configuration.Tabs.Add(tab);
        saveConfiguration();
        Select(tab.Id);
    }

    public void Draw()
    {
        configuration.EnsureTabs();
        var selected = configuration.Tabs.FirstOrDefault(tab => tab.Id == selectedId)
            ?? configuration.Tabs[0];
        selectedId = selected.Id;

        using (var list = ImRaii.Child("##list", new Vector2(160 * ImGuiHelpers.GlobalScale, 0), true))
        {
            if (list.Success)
                DrawList(selected);
        }

        ImGui.SameLine();

        using var details = ImRaii.Child("##details", Vector2.Zero, false);
        if (details.Success)
        {
            // Eigene ID je Tab, damit Eingabefelder nicht den Text eines anderen behalten.
            using var id = ImRaii.PushId(selected.Id.ToString());
            DrawDetails(selected);
        }
    }

    private void DrawList(ChatTab selected)
    {
        if (ImGui.Button("+ Neuer Tab"))
            ImGui.OpenPopup("##presets");

        using (var popup = ImRaii.Popup("##presets"))
        {
            if (popup.Success)
            {
                foreach (var (label, create) in Presets)
                {
                    if (ImGui.Selectable(label))
                        Add(create());
                }
            }
        }

        ImGui.Separator();

        foreach (var tab in configuration.Tabs)
        {
            if (ImGui.Selectable($"{tab.Name}###{tab.Id}", tab.Id == selected.Id))
                selectedId = tab.Id;
        }
    }

    private void DrawDetails(ChatTab tab)
    {
        DrawOrderButtons(tab);

        var name = tab.Name;
        if (ImGui.InputText("Name", ref name, 64))
            tab.Name = name;
        if (ImGui.IsItemDeactivatedAfterEdit())
            saveConfiguration();

        DrawSendChannel(tab);
        DrawFontSize(tab);

        var showUnread = tab.ShowUnread;
        if (ImGui.Checkbox("Ungelesene Nachrichten zählen", ref showUnread))
        {
            tab.ShowUnread = showUnread;
            saveConfiguration();
        }

        ImGui.Separator();
        ImGui.TextUnformatted("Angezeigte Kanäle");

        if (ImGui.SmallButton("Alle"))
        {
            tab.Channels.UnionWith(Enum.GetValues<ChatChannelKind>());
            saveConfiguration();
        }

        ImGui.SameLine();
        if (ImGui.SmallButton("Keine"))
        {
            tab.Channels.Clear();
            saveConfiguration();
        }

        foreach (var (title, channels) in Groups)
        {
            ImGui.Spacing();
            ImGui.TextDisabled(title);
            foreach (var (kind, label) in channels)
                DrawChannelCheckbox(tab, kind, label);
        }

        DrawNumberedChannels(tab, "Kontaktkreise", ChatChannelKind.Ls1);
        DrawNumberedChannels(tab, "Weltübergreifende Kontaktkreise", ChatChannelKind.Cwls1);
    }

    private void DrawOrderButtons(ChatTab tab)
    {
        var tabs = configuration.Tabs;
        var index = tabs.IndexOf(tab);

        if (ImGui.ArrowButton("##left", ImGuiDir.Left) && index > 0)
            Move(index, index - 1);

        ImGui.SameLine();
        if (ImGui.ArrowButton("##right", ImGuiDir.Right) && index < tabs.Count - 1)
            Move(index, index + 1);

        ImGui.SameLine();
        ImGui.TextDisabled($"Position {tabs.IndexOf(tab) + 1} von {tabs.Count}");

        ImGui.SameLine();

        // Der letzte Tab bleibt; Strg verhindert versehentliches Löschen.
        var canDelete = tabs.Count > 1 && ImGui.GetIO().KeyCtrl;
        using (ImRaii.Disabled(!canDelete))
        {
            if (ImGui.Button("Löschen (Strg)"))
            {
                tabs.Remove(tab);
                saveConfiguration();
            }
        }
    }

    private void Move(int from, int to)
    {
        var tabs = configuration.Tabs;
        (tabs[from], tabs[to]) = (tabs[to], tabs[from]);
        saveConfiguration();
    }

    private void DrawSendChannel(ChatTab tab)
    {
        const string gameChannel = "Kanal des Spiels";
        var preview = tab.SendCommand.Length == 0 ? gameChannel : SendChannels.LabelFor(tab.SendCommand);

        using var combo = ImRaii.Combo("Schreibt in", preview);
        if (!combo.Success)
            return;

        if (ImGui.Selectable(gameChannel, tab.SendCommand.Length == 0))
        {
            tab.SendCommand = string.Empty;
            saveConfiguration();
        }

        foreach (var channel in SendChannels.All)
        {
            if (ImGui.Selectable($"{channel.Label}  ({channel.Command})", tab.SendCommand == channel.Command))
            {
                tab.SendCommand = channel.Command;
                saveConfiguration();
            }
        }
    }

    private void DrawFontSize(ChatTab tab)
    {
        using var combo = ImRaii.Combo("Schriftgröße", ChatFonts.Label(tab.FontSize));
        if (!combo.Success)
            return;

        foreach (var size in ChatFonts.Sizes)
        {
            if (ImGui.Selectable(ChatFonts.Label(size), size == tab.FontSize))
            {
                tab.FontSize = size;
                saveConfiguration();
            }
        }
    }

    private void DrawNumberedChannels(ChatTab tab, string title, ChatChannelKind first)
    {
        ImGui.Spacing();
        ImGui.TextDisabled(title);

        for (var i = 0; i < 8; i++)
        {
            if (i % 4 != 0)
                ImGui.SameLine();

            DrawChannelCheckbox(tab, first + i, $"{i + 1}##{first}{i}");
        }
    }

    private void DrawChannelCheckbox(ChatTab tab, ChatChannelKind kind, string label)
    {
        var enabled = tab.Channels.Contains(kind);
        if (!ImGui.Checkbox(label, ref enabled))
            return;

        if (enabled)
            tab.Channels.Add(kind);
        else
            tab.Channels.Remove(kind);

        saveConfiguration();
    }
}
