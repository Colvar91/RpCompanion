<p align="center">
  <img src="docs/banner-en-2.webp" alt="RP Companion – Your story, your voice" width="900">
</p>

<p align="center">
  <b>A chat window for roleplayers in Final Fantasy XIV.</b><br>
  It colours your roleplay as you type, sends long posts in one go and keeps your scene in focus.<br>
  A <a href="https://goatcorp.github.io/">Dalamud</a> plugin.
</p>

<p align="center">
  <a href="#features"><b>Features</b></a> &nbsp;·&nbsp;
  <a href="#installation"><b>Installation</b></a> &nbsp;·&nbsp;
  <a href="#commands"><b>Commands</b></a> &nbsp;·&nbsp;
  <a href="#good-to-know"><b>Good to know</b></a> &nbsp;·&nbsp;
  <a href="https://discord.gg/qP6JB7nsZZ"><b>Discord</b></a> &nbsp;·&nbsp;
  <a href="https://ko-fi.com/colvar"><b>Support on Ko-fi</b></a>
</p>

<p align="center">
  <img src="docs/chat-en-5.webp" alt="Animated preview in five chapters: a long emote in the writing window, mentions, tells and item tooltips, the snooper and scenes, party dividers with a coloured battle log, and hidden names" width="800">
  <br>
  <sub>Illustrated previews with fictional characters</sub>
</p>

> [!NOTE]
> **Early version.** Much of it has seen little testing in game. Please report bugs on
> [Discord](https://discord.gg/qP6JB7nsZZ) or as an
> [issue](https://github.com/Colvar91/RpCompanion/issues). Questions and ideas are welcome there too.

## Features

### Write freely

The writing window wraps your text and colours it while you type: emotes in orange, speech in
white, `*actions*`, `<actions>` and `[actions]` marked – the last one handy for emotes in party
chat. Each marker can have its own colour, the markers can be hidden so only the colours stay,
and tabs such as your FC or party can stay plain. Posts of up to 10,000 characters are sent with a single
press of Enter. The splitter plans the whole post at once and cuts where it reads best, even for players
without the plugin: at the end of a sentence or between an action and speech, never inside an
auto-translate phrase, a placeholder like `<t>` or an emoji, and without leaving a lone word behind. A golden
line in the writing window shows where. If you like, each part ends with `…` or is numbered `(1/3)`.
In the chat they appear as one block again, without the marks.

<p align="center">
  <img src="docs/feature-writing.webp" alt="The writing window colours a long emote as it is typed and shows that it will be sent as two messages" width="800">
</p>

### Your chat, your way

- Takes over from the game's chat: Enter, `/` and "Tell" from the game's menus land in this window
- Your own tabs and channels, and a tab for each tell conversation
- Messages that mention you stand out, with an optional sound
- Hover a linked item to see what it is
- Auto-translate phrases: type a word and press Tab. Commands are suggested and explained as you type `/`
- Looks like the game's own chat if you like: dark and see-through, the tabs at the bottom

<p align="center">
  <img src="docs/feature-chat.webp" alt="Chat tabs with a tell conversation, an item tooltip and a highlighted mention" width="800">
</p>

### Scenes and the snooper

- **Snooper:** a window docked above the chat that shows only what your target says and does,
  earlier messages included. Pin it to stay with that person.
- **Scenes:** mark your roleplay partners and hide everyone else in public channels.
- **Chat range:** only see say, yell, shout and emotes from people within a radius you choose.
  A circle around your character shows the range while you adjust it, or all the time if you like.

<p align="center">
  <img src="docs/feature-scenes.webp" alt="The snooper above the chat follows one person; in the chat, scene partners are marked and a stranger is hidden" width="800">
</p>

### Party and combat

- A divider in the party history whenever a new party forms or you enter a duty
- A coloured battle log for damage, healing, buffs and more, each colour adjustable

<p align="center">
  <img src="docs/feature-party.webp" alt="A divider for a new duty and party, followed by party chat and a coloured battle log" width="800">
</p>

### Ready for screenshots

Hide every name with one click. Other players get stand-in names such as "Person A": in the chat,
inside the text and in the snooper. Your own name stays.

<p align="center">
  <img src="docs/feature-names.webp" alt="All names replaced by stand-in names, in the chat, inside an emote and in the snooper" width="800">
</p>

The interface is available in **English, German, French and Japanese**. Everything else is
listed on the changelog page in the plugin's settings.

## Installation

You need [XIVLauncher](https://goatcorp.github.io/) with Dalamud enabled.

1. In game, open `/xlsettings` and select the **Experimental** tab.
2. Under **Custom Plugin Repositories**, enter this address, add it with **+** and save:

   ```
   https://raw.githubusercontent.com/Colvar91/RpCompanion/master/repo.json
   ```

3. Open `/xlplugins`, search for **RP Companion** and install it.

> [!IMPORTANT]
> **Installed through the shared list `Colvar91/PluginRepo`?** That list is no longer updated.
> To keep getting updates, delete RP Companion in `/xlplugins`, replace the shared link with the one
> above, then install RP Companion again. Your settings stay. If you only remove the shared link,
> Dalamud stops loading the plugin.

## Commands

| Command     | Effect                          |
|-------------|---------------------------------|
| `/rpchat`   | Open or close the chat window   |
| `/rpsnoop`  | Show or hide the snooper        |
| `/rpconfig` | Settings                        |

## Good to know

- Third-party tools are not permitted by the FINAL FANTASY XIV terms of service.
  Use this plugin at your own risk.
- A long message is sent as several messages with short pauses after a single press
  of Enter. You can cancel sending. Please be considerate of others in public channels.
- This plugin is not part of the official Dalamud repository and is not affiliated
  with Square Enix.
