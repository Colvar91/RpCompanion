<p align="center">
  <img src="docs/banner-en-2.webp" alt="RP Companion – Your story, your voice" width="900">
</p>

# RP Companion

A chat window for roleplayers in Final Fantasy XIV, built as a Dalamud plugin.

<p align="center">
  <img src="docs/chat-en-2.webp" alt="Preview: chat tabs and a tell conversation, an item tooltip, a highlighted mention and the writing window colouring a long emote as it is typed" width="900">
  <br>
  <sub>Illustrated preview with fictional characters</sub>
</p>

> **Early version.** Much of it has seen little testing in game. Please report bugs as an
> [issue](https://github.com/Colvar91/RpCompanion/issues).

## Features

- Replaces the game's chat with its own window; Enter, `/` and "Tell" from the game's menus land there
- Game windows such as your inventory, map and tooltips stay above the chat, just as with the game's own chat
- Interface in English, German, French and Japanese, following your game's language
- Custom tabs with your choice of channels, font size and a fixed channel to write to
- RP colouring: emotes in orange with spoken words in white; `*actions*` and `<actions>` in orange,
  already coloured while you type
- A movable writing window that wraps and colours your text as you type (can be switched off)
- Long messages of up to 10,000 characters, split into several messages automatically,
  preferably at the end of a sentence, and shown as one block in your history
- A tab for each tell conversation, separated from your other tabs
- Item links: add them to your message from the game's menu, hover them in the chat for details
- Click or right-click names, items, map flags, party listings and web addresses for the usual actions
- Hides gil seller adverts and the "end" that LMeter sends to ACT (both can be switched off)
- Highlights messages that mention you, with an optional sound
- Add your roleplay partners to a scene and hide everyone else in public channels
- Your chat is back after a restart, crash, relog or plugin update
- Saves your chat to text files on your computer, if you switch it on
- Hide other people's names for screenshots: everyone becomes "Person A", "Person B" and so on
- Repeated messages are combined into one line with a counter
- World names behind player names can be shown or hidden
- Your own chat colours, and the arrow keys bring back what you sent before
- Ctrl+Tab switches tabs; optionally the input stays active after sending
- A changelog page in the settings shows what changed in each version
- Stays out of the way during cutscenes, on the title screen and in character selection

## Installation

You need [XIVLauncher](https://goatcorp.github.io/) with Dalamud enabled.

1. In game, open `/xlsettings` and select the **Experimental** tab.
2. Under **Custom Plugin Repositories**, enter this address, add it with **+** and save:

   ```
   https://raw.githubusercontent.com/Colvar91/RpCompanion/master/repo.json
   ```

3. Open `/xlplugins`, search for **RP Companion** and install it.

## Commands

| Command     | Effect                          |
|-------------|---------------------------------|
| `/rpchat`   | Open or close the chat window   |
| `/rpconfig` | Settings                        |

## Please note

- Third-party tools are not permitted by the FINAL FANTASY XIV terms of service.
  Use this plugin at your own risk.
- A long message is sent as several messages with short pauses after a single press
  of Enter. You can cancel sending. Please be considerate of others in public channels.
- This plugin is not part of the official Dalamud repository and is not affiliated
  with Square Enix.
