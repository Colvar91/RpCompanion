<p align="center">
  <img src="docs/banner-en-2.webp" alt="RP Companion – Your story, your voice" width="900">
</p>

# RP Companion

A chat window for roleplayers in Final Fantasy XIV, built as a Dalamud plugin.

<p align="center">
  <img src="docs/chat-en-3.webp" alt="Preview: RP colours, a highlighted mention, an item tooltip, a long emote typed in the writing window, the snooper above the chat, a scene, party dividers with a coloured battle log, hidden names and a tell in its own tab" width="900">
  <br>
  <sub>Illustrated preview with fictional characters</sub>
</p>

> **Early version.** Much of it has seen little testing in game. Please report bugs as an
> [issue](https://github.com/Colvar91/RpCompanion/issues).

## Features

- Replaces the game's chat with its own window: Enter, `/` and "Tell" from the game's menus land there
- RP colouring: emotes in orange with spoken words in white, `*actions*` and `<actions>` in orange,
  already while you type
- A writing window that wraps and colours your text as you type
- Long messages of up to 10,000 characters, split at the end of a sentence and shown as one block
- Your own tabs and channels, with a separate tab for each tell conversation
- Scenes: add your roleplay partners and hide everyone else in public channels
- Highlights messages that mention you, with an optional sound
- Interface in English, German, French and Japanese

Everything else is listed on the changelog page in the plugin's settings.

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
