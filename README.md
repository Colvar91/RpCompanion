<p align="center">
  <img src="docs/readme-hero-3.webp" alt="RP Companion – Your story, your voice" width="820">
</p>

<p align="center">
  <b>The chat window for roleplayers in Final Fantasy XIV.</b><br>
  A <a href="https://goatcorp.github.io/">Dalamud</a> plugin in English, German, French and Japanese.
</p>

<p align="center">
  <a href="#installation"><img src="docs/readme-button-install-3.webp" alt="Install" width="190"></a>&nbsp;
  <a href="https://discord.gg/qP6JB7nsZZ"><img src="docs/readme-button-discord-3.webp" alt="Discord" width="190"></a>&nbsp;
  <a href="https://ko-fi.com/colvar"><img src="docs/readme-button-kofi-3.webp" alt="Support on Ko-fi" width="190"></a>
</p>

## Features

<p align="center">
  <img src="docs/readme-write-3.webp" alt="Write freely: a long emote is coloured as it is typed, a golden line shows where part two starts, and after one press of Enter both messages appear as one post" width="820">
  <img src="docs/readme-messenger-3.webp" alt="Tells like a messenger: a small number appears on a button in the chat, the conversation opens in a window of its own with history and reply line, and the dash at the top folds it away again" width="820">
  <img src="docs/readme-tells-3.webp" alt="Never miss your name: a message that mentions you lights up, and a tell opens in its own tab" width="408">
  <img src="docs/readme-snooper-3.webp" alt="The snooper: a window above the chat shows only what your target says and does" width="408">
  <img src="docs/readme-range-3.webp" alt="Within earshot: a slider and a circle around your character limit the chat to people nearby, from 2 to 50 yalms" width="408">
  <img src="docs/readme-people-3.webp" alt="Right-click a name: the menu opens the adventurer plate of someone far away and holds invites, friend requests, block functions and report" width="408">
  <img src="docs/readme-names-3.webp" alt="Ready for screenshots: every name, your own included, becomes a stand-in such as Person A, also inside the text" width="408">
  <img src="docs/readme-look-3.webp" alt="Feels like home: the same chat in RP Companion's night blue and in a look like the game's own chat" width="408">
</p>

<p align="center"><sub>Illustrated previews with fictional characters</sub></p>

### And there is more

**Writing**
- `*actions*`, `<actions>` and `[actions]` each get their own colour if you like. Hide the markers so only the colours
  stay, or keep tabs such as your FC or party plain.
- Long posts are cut where they read best, even for players without the plugin. If you like, each part ends with `…` or
  is numbered `(1/3)`.
- Auto-translate like in the game: type a word and press Tab, or press Tab without a word to browse all categories.
- Commands are suggested and explained as you type `/`.

**Chat**
- Your own tabs and channels, with an optional sound when someone mentions you.
- It takes over from the game's chat: Enter, `/` and "Tell" from the game's menus land here.
- Messenger windows wait while you are in combat or a duty and open afterwards.
- Gil and carry adverts stay out. Invitations to venues still get through.
- Hover a linked item to see what it is.
- Save the chat history to text files if you want to keep a scene. They stay on your computer.

**People**
- The snooper includes earlier messages. Pin it to stay with one person.
- The chat range covers say, yell, shout and emotes.
- "Report" opens the game's Support Desk and copies name, world, time and message for you to paste.

**Your style**
- A colour of its own for every channel and kind of message, damage, healing and buffs included.
- Pick a chat font: several easy-to-read ones are [included](RpCompanion/fonts).
- The settings have a search and a live preview.
- Each character keeps their own settings, and you can copy them from one to another.

## Installation

You need [XIVLauncher](https://goatcorp.github.io/) with Dalamud enabled.

1. In game, open `/xlsettings` and select the **Experimental** tab.
2. Under **Custom Plugin Repositories**, enter this address, add it with **+** and save:

   ```
   https://raw.githubusercontent.com/Colvar91/RpCompanion/master/repo.json
   ```

3. Open `/xlplugins`, search for **RP Companion** and install it.
4. A small window then walks you through the most important settings. You can open it again later in the settings
   under **General**.

| Command     | Effect                        |
|-------------|-------------------------------|
| `/rpchat`   | Open or close the chat window |
| `/rpsnoop`  | Show or hide the snooper      |
| `/rpconfig` | Settings                      |

> [!IMPORTANT]
> **Installed through the shared list `Colvar91/PluginRepo`?** It is no longer updated. Delete
> RP Companion in `/xlplugins`, replace the shared link with the one above and install it again.
> Your settings stay.

## Good to know

- **Early version:** much of it has seen little testing in game. Bugs, questions and ideas are welcome on
  [Discord](https://discord.gg/qP6JB7nsZZ) or as an [issue](https://github.com/Colvar91/RpCompanion/issues).
- Third-party tools are not permitted by the FINAL FANTASY XIV terms of service. Use this plugin at your own risk.
- Long posts go out as several messages with short pauses, and you can cancel sending. Please be considerate
  in public channels.
- Not part of the official Dalamud repository and not affiliated with Square Enix.
