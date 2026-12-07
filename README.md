<p align="center">
  <img src="docs/banner.webp" alt="RP Companion – Deine Geschichte, deine Stimme" width="900">
</p>

# RP Companion

Ein Chatfenster für Rollenspieler in Final Fantasy XIV, als Plugin für Dalamud.

<p align="center">
  <img src="docs/chat.webp" alt="Vorschau: Emotes in Orange, wörtliche Rede in Weiß, schon beim Tippen gefärbt" width="900">
  <br>
  <sub>Gezeichnete Vorschau mit erfundenen Figuren</sub>
</p>

> **Frühe Version.** Vieles ist noch wenig im Spiel erprobt. Fehler bitte als
> [Issue](https://github.com/Colvar91/RpCompanion/issues) melden.

## Funktionen

- Ersetzt den Chat des Spiels durch ein eigenes Fenster
- Oberfläche auf Deutsch, Englisch, Französisch und Japanisch, passend zur Spielsprache
- Eigene Tabs mit frei wählbaren Kanälen, Schriftgröße und festem Sendekanal
- RP-Farben: Emotes orange mit weißer wörtlicher Rede; `*Handlungen*` und `<Handlungen>` orange
- Lange Nachrichten bis 10.000 Zeichen, automatisch in mehrere Nachrichten geteilt
  und im Verlauf als ein Block angezeigt

## Installation

Voraussetzung ist [XIVLauncher](https://goatcorp.github.io/) mit aktiviertem Dalamud.

1. Im Spiel `/xlsettings` öffnen und den Reiter **Experimental** wählen.
2. Unter **Custom Plugin Repositories** diese Adresse eintragen, mit **+** hinzufügen und speichern:

   ```
   https://raw.githubusercontent.com/Colvar91/RpCompanion/master/repo.json
   ```

3. `/xlplugins` öffnen, nach **RP Companion** suchen und installieren.

## Befehle

| Befehl      | Wirkung                          |
|-------------|----------------------------------|
| `/rpchat`   | Chatfenster öffnen oder schließen |
| `/rpconfig` | Einstellungen                    |

## Hinweise

- Plugins von Drittanbietern sind nach den Nutzungsbedingungen von FINAL FANTASY XIV
  nicht erlaubt. Die Nutzung erfolgt auf eigenes Risiko.
- Eine lange Nachricht wird nach einmal Enter als mehrere Nachrichten mit kurzen
  Pausen gesendet. Der Versand lässt sich abbrechen. Bitte nimm in öffentlichen
  Kanälen Rücksicht auf andere.
- Dieses Plugin ist kein Teil des offiziellen Dalamud-Repositorys und steht in
  keiner Verbindung zu Square Enix.
