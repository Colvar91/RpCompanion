using RpCompanion.Models;
using RpCompanion.Windows;

namespace RpCompanion.Localization;

/// <summary>Sprache der Oberfläche. Wird als Zahl gespeichert: neue Werte nur am Ende anfügen.</summary>
public enum UiLanguage
{
    /// <summary>Wie das Spiel.</summary>
    Auto,
    German,
    English,
    French,
    Japanese,
}

/// <summary>
/// Alle sichtbaren Texte. Jeder Eintrag nennt die vier Sprachen des Spiels
/// nebeneinander: Deutsch, Englisch, Französisch, Japanisch.
/// </summary>
public static class L
{
    /// <summary>Die tatsächlich verwendete Sprache, nie <see cref="UiLanguage.Auto"/>.</summary>
    public static UiLanguage Current { get; set; } = UiLanguage.English;

    /// <summary>Kürzel für sprachabhängige Dateien.</summary>
    public static string Code => Current switch
    {
        UiLanguage.German => "de",
        UiLanguage.French => "fr",
        UiLanguage.Japanese => "ja",
        _ => "en",
    };

    private static string T(string de, string en, string fr, string ja) => Current switch
    {
        UiLanguage.German => de,
        UiLanguage.French => fr,
        UiLanguage.Japanese => ja,
        _ => en,
    };

    // Chatfenster und Menü
    public static string EditTab(string name) => T(
        $"Tab \"{name}\" bearbeiten", $"Edit tab \"{name}\"", $"Modifier l'onglet « {name} »", $"タブ「{name}」を編集");

    public static string NewTab => T("Neuer Tab", "New tab", "Nouvel onglet", "新しいタブ");

    public static string ClearChat => T("Chat leeren", "Clear chat", "Vider le chat", "チャットを消去");

    public static string CloseWindow => T(
        "Fenster schließen (/rpchat)", "Close window (/rpchat)", "Fermer la fenêtre (/rpchat)", "ウィンドウを閉じる (/rpchat)");

    public static string OptionsButton => T("Optionen", "Options", "Options", "オプション");

    public static string Unread(int count) => T(
        $"{count} ungelesen", $"{count} unread", $"{count} non lu(s)", $"未読 {count}件");

    public static string MoreTells(int count) => T(
        $"Weitere Flüstergespräche: {count}", $"More conversations: {count}",
        $"Autres conversations : {count}", $"その他の会話：{count}件");

    public static string MoreTabs(int count) => T(
        $"Weitere Tabs: {count}", $"More tabs: {count}", $"Autres onglets : {count}", $"その他のタブ：{count}件");

    public static string CloseConversation => T(
        "Gespräch schließen", "Close conversation", "Fermer la conversation", "会話を閉じる");

    public static string MessengerTitle => T("Messenger", "Messenger", "Messagerie", "メッセンジャー");

    public static string UseMessenger => T(
        "Messenger benutzen", "Use the messenger", "Utiliser la messagerie", "メッセンジャーを使う");

    public static string UseMessengerHint => T(
        "Jede Person, mit der du flüsterst, bekommt ein eigenes Fenster mit Verlauf und Antwortzeile. Im Chatfenster steht Geflüstertes dann nicht mehr.",
        "Everyone you exchange tells with gets a window of their own with history and a reply line. Tells no longer show in the chat window.",
        "Chaque personne avec qui vous échangez des messages privés a sa propre fenêtre, avec historique et ligne de réponse. Ils n'apparaissent plus dans la fenêtre de chat.",
        "Tellの相手ごとに、履歴と返信欄のある専用ウィンドウが開きます。Tellはチャットウィンドウに表示されなくなります。");

    public static string MessengerWaits => T(
        "Im Kampf und in Inhalten nicht aufklappen", "Don't pop up in combat or duties",
        "Ne pas s'ouvrir en combat ni en mission", "戦闘中とコンテンツ中は自動で開かない");

    public static string MessengerWaitsHint => T(
        "Neue Gespräche zählt dann nur der Knopf im Chat. Die Fenster gehen danach auf.",
        "New conversations then only show as a number on the button in the chat. Their windows open afterwards.",
        "Les nouvelles conversations sont alors seulement comptées sur le bouton du chat. Leurs fenêtres s'ouvrent ensuite.",
        "新しい会話はチャットのボタンに件数だけ表示され、終わった後にウィンドウが開きます。");

    public static string MessengerNote => T(
        "Der Knopf mit den Sprechblasen in der Tab-Leiste zeigt alle Gespräche. Der Strich oben im Fenster klappt es zu, das Kreuz beendet das Gespräch.",
        "The button with the speech bubbles in the tab bar lists all conversations. The dash at the top of a window minimizes it, the cross ends the conversation.",
        "Le bouton aux bulles dans la barre d'onglets affiche toutes les conversations. Le tiret en haut d'une fenêtre la réduit, la croix ferme la conversation.",
        "タブバーの吹き出しボタンですべての会話を表示します。ウィンドウ上部の横線で最小化、×で会話を閉じます。");

    public static string MessengerOn => T(
        "Messenger einschalten", "Turn on the messenger", "Activer la messagerie", "メッセンジャーをオンにする");

    public static string MessengerOff => T(
        "Messenger ausschalten", "Turn off the messenger", "Désactiver la messagerie", "メッセンジャーをオフにする");

    public static string NoConversations => T(
        "Noch keine Gespräche. Rechtsklick auf einen Namen im Chat, dann \"Flüstern\".",
        "No conversations yet. Right-click a name in the chat, then \"Tell\".",
        "Aucune conversation. Clic droit sur un nom dans le chat, puis « Privé ».",
        "会話はまだありません。チャットの名前を右クリックして「Tell」を選んでください。");

    public static string You => T("Du", "You", "Vous", "自分");

    public static string PersonActions => T("Aktionen", "Actions", "Actions", "操作");

    public static string MinimizeConversation => T("Zuklappen", "Minimize", "Réduire", "最小化");

    public static string KeepInputFocus => T(
        "Nach dem Senden im Eingabefeld bleiben", "Stay in the input field after sending",
        "Rester dans le champ de saisie après l'envoi", "送信後も入力欄にとどまる");

    public static string NextTab => T("Nächster Tab", "Next tab", "Onglet suivant", "次のタブ");

    public static string NextTabHint => T("Oder Strg+Bild ab.", "Or Ctrl+Page Down.", "Ou Ctrl+Page suiv.", "Ctrl+PageDownでも可。");

    public static string PreviousTab => T("Voriger Tab", "Previous tab", "Onglet précédent", "前のタブ");

    public static string PreviousTabHint => T("Oder Strg+Bild auf.", "Or Ctrl+Page Up.", "Ou Ctrl+Page préc.", "Ctrl+PageUpでも可。");

    public static string KeyControl => T("Strg", "Ctrl", "Ctrl", "Ctrl");

    public static string KeyShift => T("Umschalt", "Shift", "Maj", "Shift");

    public static string PseudonymWord => T("Person", "Person", "Personne", "人物");

    public static string HideNames => T(
        "Namen verbergen (für Screenshots)", "Hide names (for screenshots)",
        "Masquer les noms (pour les captures d'écran)", "名前を隠す（スクリーンショット用）");

    public static string HideNamesShort => T(
        "Namen verbergen (Screenshot)", "Hide names (screenshot)", "Masquer les noms (capture)", "名前を隠す（スクショ用）");

    public static string ShowNames => T("Namen wieder zeigen", "Show names again", "Réafficher les noms", "名前を表示する");

    public static string HideNamesHint => T(
        "Jede Person heißt dann \"Person A\", \"Person B\" und so weiter, auch wenn ihr Name im Text steht. Du selbst bist immer \"Person A\". Nur die Anzeige ändert sich.",
        "Everyone becomes \"Person A\", \"Person B\" and so on, also where their name appears in the text. You are always \"Person A\". Only the display changes.",
        "Chacun devient « Personne A », « Personne B », etc., même dans le texte. Vous êtes toujours « Personne A ». Seul l'affichage change.",
        "全員が「人物 A」「人物 B」…と表示され、本文中の名前も置き換わります。自分は常に「人物 A」です。表示だけが変わります。");

    public static string NamesHidden => T(
        "Namen sind verborgen. Klicken, um sie wieder zu zeigen.", "Names are hidden. Click to show them again.",
        "Les noms sont masqués. Cliquez pour les réafficher.", "名前を隠しています。クリックで表示します。");

    public static string PartRejected => T(
        "Das Spiel hat einen Teil abgelehnt", "The game rejected a part", "Le jeu a refusé une partie", "ゲームが一部を受け付けませんでした");

    public static string HideGilAdverts => T(
        "Werbung für Gil und Carries ausblenden", "Hide gil and carry adverts",
        "Masquer les pubs de gils et de carries", "ギル販売や代行業者の宣伝を隠す");

    // Verlauf und Ansprache
    public static string SaveHistory => T(
        "Chatverlauf als Textdateien speichern", "Save chat history to text files", "Enregistrer le chat dans des fichiers texte", "チャットログをテキストに保存");

    public static string SaveHistoryHint => T(
        "Auch was andere schreiben, samt Flüstern. Die Dateien bleiben auf deinem Rechner.", "Includes what others write, tells too. The files stay on your computer.", "Contient aussi les messages des autres, privés compris. Les fichiers restent sur votre ordinateur.", "他の人の発言（Tellを含む）も保存します。ファイルはこのPCにのみ置かれます。");

    public static string OpenFolder => T(
        "Ordner öffnen", "Open folder", "Ouvrir le dossier", "フォルダーを開く");

    public static string MentionHeading => T(
        "Ansprache", "Mentions", "Mentions", "呼びかけ");

    public static string OwnNameHeading => T("Dein Name", "Your name", "Votre nom", "あなたの名前");

    public static string SoundHeading => T("Ton", "Sound", "Son", "効果音");

    public static string SoundHint => T(
        "Klicken spielt ihn ab. Es sind die Töne <se.1> bis <se.16> des Spiels.",
        "Click to play it. These are the game's sounds <se.1> to <se.16>.",
        "Cliquez pour l'écouter. Ce sont les sons <se.1> à <se.16> du jeu.",
        "クリックで再生します。ゲームの効果音<se.1>～<se.16>です。");

    public static string HighlightMentions => T(
        "Nachrichten mit deinem Namen hervorheben", "Highlight messages with your name", "Surligner les messages avec votre nom", "自分の名前を含む発言を強調");

    public static string HighlightMentionsHint => T(
        "Klickst du in den Chat oder fängst an zu schreiben, gelten sie als gelesen.",
        "Clicking into the chat or starting to write marks them as read.",
        "Cliquer dans le chat ou commencer à écrire les marque comme lus.",
        "チャットをクリックするか入力を始めると既読になります。");

    public static string MentionWords => T("Weitere Namen", "More names", "Autres noms", "その他の名前");

    public static string MentionWordsHint => T(
        "Etwa Spitznamen, mit Komma getrennt.",
        "Nicknames for example, separated by commas.",
        "Des surnoms par exemple, séparés par des virgules.",
        "あだ名など。カンマで区切ってください。");

    public static string NotificationSound => T(
        "Ton bei Ansprache und Flüstern", "Sound for mentions and tells", "Son pour mentions et messages privés", "呼びかけ・Tellの効果音");

    public static string SoundOff => T(
        "Kein Ton", "No sound", "Aucun son", "なし");

    // Lange Nachrichten
    public static string LongMessagesHeading => T("Lange Nachrichten", "Long messages", "Longs messages", "長いメッセージ");

    public static string ContinuationMarkLabel => T(
        "Fortsetzung kennzeichnen", "Mark the continuation", "Signaler la suite", "続きの表示");

    public static string MarkName(ContinuationMark mark) => mark switch
    {
        ContinuationMark.Ellipsis => T("… am Ende", "… at the end", "… à la fin", "末尾に …"),
        ContinuationMark.Arrow => T("→ am Ende", "→ at the end", "→ à la fin", "末尾に →"),
        ContinuationMark.Guillemet => T("» am Ende", "» at the end", "» à la fin", "末尾に »"),
        ContinuationMark.Numbered => T("Nummeriert (1/3)", "Numbered (1/3)", "Numérotées (1/3)", "番号付き (1/3)"),
        _ => T("Nicht kennzeichnen", "Don't mark", "Ne pas signaler", "表示しない"),
    };

    public static string ContinuationMarkHint => T(
        "Wer RP Companion nicht hat, sieht so, dass noch ein Teil folgt. Mit RP Companion verschwindet das Zeichen, sobald die Teile zusammengesetzt sind; auch von Hand nummerierte Teile anderer setzt es zusammen.",
        "Players without RP Companion can tell that another part follows. With RP Companion the mark disappears once the parts are put together; it also joins parts that others numbered by hand.",
        "Les joueurs sans RP Companion voient ainsi qu'une suite arrive. Avec RP Companion, le signe disparaît dès que les parties sont réunies ; il réunit aussi les parties que d'autres ont numérotées à la main.",
        "RP Companionを使っていない人にも続きがあることが分かります。RP Companionでは、分割されたメッセージがまとまると記号は消えます。他の人が手で番号を付けたメッセージもまとめます。");

    public static string PartPause => T(
        "Pause zwischen den Teilen", "Pause between parts", "Pause entre les parties", "送信の間隔");

    public static string PartPauseHint => T(
        "Zu schnell gesendete Teile stehen zwar in deinem Chat, kommen bei anderen aber womöglich nicht an. Fehlt ihnen etwas, stell die Pause länger.",
        "Parts sent too quickly show up in your chat but may not reach others. If they are missing something, make the pause longer.",
        "Des parties envoyées trop vite s'affichent dans votre chat mais peuvent ne pas arriver chez les autres. S'il leur manque quelque chose, allongez la pause.",
        "送信が速すぎると、自分のチャットには表示されても相手に届かないことがあります。届いていない場合は間隔を長くしてください。");

    public static string SplitPointsHint => T(
        "Lange Nachrichten werden dort geteilt, wo sie sich am besten lesen: am Satzende, nicht mitten in einer *Handlung*, Rede oder einem übersetzten Begriff. Im Schreibfenster zeigt ein goldener Strich, wo der nächste Teil beginnt.",
        "Long messages are split where they read best: at the end of a sentence, not in the middle of an *action*, speech or auto-translate phrase. In the writing window a golden line shows where the next part begins.",
        "Les longs messages sont découpés là où ils se lisent le mieux : en fin de phrase, pas au milieu d'une *action*, d'une réplique ou d'une expression traduite. Dans la fenêtre d'écriture, un trait doré montre où commence la partie suivante.",
        "長いメッセージは最も読みやすい位置で分割されます。文末で区切り、*行動*、セリフ、定型文の途中では区切りません。作成ウィンドウでは、次の部分が始まる位置に金色の線が表示されます。");

    public static string PartStartsHere(int part, int count) => T(
        $"Hier beginnt Teil {part} von {count}", $"Part {part} of {count} starts here",
        $"Ici commence la partie {part} sur {count}", $"ここから{count}件中{part}件目");

    // Reichweite
    public static string RangeHeading => T("Chat-Reichweite", "Chat range", "Portée du chat", "チャットの範囲");

    public static string ChatRangeMenu => T(
        "Chat-Reichweite …", "Chat range …", "Portée du chat…", "チャットの範囲…");

    public static string LimitChatRange => T(
        "Nur Nachrichten aus der Nähe zeigen", "Only show messages from nearby",
        "N'afficher que les messages proches", "近くの発言だけを表示");

    public static string ChatRangeSlider => T("Reichweite", "Range", "Portée", "範囲");

    /// <summary>Zahlenformat des Reglers, %d steht für die Yalm.</summary>
    public static string RangeFormat => T("%d Yalm", "%d yalms", "%d yalms", "%dm");

    public static string RangeValue(int yalms) => T(
        $"{yalms} Yalm", $"{yalms} yalms", $"{yalms} yalms", $"{yalms}m");

    public static string ShowRangeCircle => T(
        "Reichweite im Spiel als Kreis zeigen", "Show the range as a circle in the game",
        "Afficher la portée par un cercle en jeu", "範囲をゲーム内に円で表示");

    public static string LimitChatRangeHint => T(
        "Gilt für Sagen, Rufen, Schreien und Emotes und zählt ab dort, wo jemand beim Schreiben stand. Deine eigenen Nachrichten und alles mit deinem Namen bleiben sichtbar. Während du den Regler bewegst, zeigt ein Kreis um deinen Charakter, wie weit die Reichweite geht.",
        "Applies to say, yell, shout and emotes, measured from where someone stood when they wrote. Your own messages and anything with your name stay visible. While you move the slider, a circle around your character shows how far it reaches.",
        "S'applique à Dire, Crier, Hurler et aux emotes, mesuré là où la personne se tenait en écrivant. Vos propres messages et tout ce qui contient votre nom restent visibles. Quand vous déplacez le curseur, un cercle autour de votre personnage montre la portée.",
        "Say・Yell・Shout・エモートに適用され、発言した時点の位置で判定します。自分の発言と自分の名前を含む発言は常に表示されます。スライダーを動かしている間、キャラクターの周りに範囲が円で表示されます。");

    public static string RangeButton(int yalms) => T(
        $"Nur aus der Nähe: {yalms} Yalm. Klicken zum Einstellen.", $"Only from nearby: {yalms} yalms. Click to adjust.",
        $"Seulement à proximité : {yalms} yalms. Cliquez pour régler.", $"近くのみ：{yalms}m。クリックで調整します。");

    public static string CharactersHeading => T("Charaktere", "Characters", "Personnages", "キャラクター");

    public static string TakeOverFrom => T(
        "Einstellungen übernehmen von", "Copy settings from", "Reprendre les réglages de", "設定のコピー元");

    public static string TakeOverFromHint => T(
        "Ersetzt alle Einstellungen dieses Charakters, auch Tabs und Farben. Die Namen, auf die der Chat achtet, bleiben.",
        "Replaces this character's settings with those of the chosen one, including tabs and colours. The names the chat looks out for stay.",
        "Remplace les réglages de ce personnage par ceux du personnage choisi, onglets et couleurs compris. Les noms que le chat surveille restent.",
        "タブや色を含め、このキャラクターの設定を選んだキャラクターの設定で置き換えます。チャットが反応する名前はそのまま残ります。");

    public static string ChooseCharacter => T(
        "Charakter wählen", "Choose a character", "Choisir un personnage", "キャラクターを選択");

    public static string TakeOver => T("Übernehmen (Strg)", "Apply (Ctrl)", "Appliquer (Ctrl)", "適用 (Ctrl)");

    public static string TakenOver => T("Übernommen", "Applied", "Appliqué", "適用しました");

    public static string CharactersWithoutName(int count) => count == 1
        ? T(
            "Ein weiterer Charakter fehlt hier noch. Er erscheint, sobald du dich einmal mit ihm eingeloggt hast.",
            "One more character is not listed yet. It appears once you have logged in with it.",
            "Un autre personnage ne figure pas encore ici. Il apparaîtra dès que vous vous serez connecté avec lui.",
            "まだ表示されていないキャラクターが1人います。そのキャラクターで一度ログインすると表示されます。")
        : T(
            $"{count} weitere Charaktere fehlen hier noch. Sie erscheinen, sobald du dich einmal mit ihnen eingeloggt hast.",
            $"{count} more characters are not listed yet. They appear once you have logged in with them.",
            $"{count} autres personnages ne figurent pas encore ici. Ils apparaîtront dès que vous vous serez connecté avec eux.",
            $"まだ表示されていないキャラクターが{count}人います。それぞれのキャラクターで一度ログインすると表示されます。");

    public static string SettingsFor => T(
        "Einstellungen für", "Settings for", "Réglages de", "設定の対象：");

    public static string LookName(Look look) => look switch
    {
        Look.Compact => T("Kompakt", "Compact", "Compact", "コンパクト"),
        Look.Game => T("Wie im Spiel", "Like the game", "Comme le jeu", "ゲーム風"),
        _ => "RP Companion",
    };

    public static string LookHint(Look look) => look switch
    {
        Look.Compact => T(
            "Eckig und mit weniger Abstand, so passt mehr Text hinein.",
            "Square and with less spacing, so more text fits.",
            "Carré et moins espacé : plus de texte y tient.",
            "角ばっていて余白が少なく、より多くの文字が入ります。"),
        Look.Game => T(
            "Dunkel und durchscheinend, ohne Rahmen, Tabs unten.",
            "Dark and see-through, no frame, tabs at the bottom.",
            "Sombre et transparent, sans cadre, onglets en bas.",
            "枠のない半透明の黒い背景。タブは下にあります。"),
        _ => T(
            "Nachtblau und gerundet, mit goldenem Rand.",
            "Night blue and rounded, with a golden edge.",
            "Bleu nuit et arrondi, avec un bord doré.",
            "夜空のような青に丸い角、金色の縁取り。"),
    };

    public static string GameLookHint => T(
        "Die Bildlaufleiste steht links, größer gezogen wird am Griff oben rechts. Auch die Schrift des Spiels bekommst du unten mit \"Schrift aus Dalamud\".",
        "The scrollbar is on the left, and the grip in the top right corner changes the size. For the game's font as well, choose \"Font from Dalamud\" below.",
        "La barre de défilement est à gauche et la poignée en haut à droite change la taille. Pour la police du jeu, choisissez « Police de Dalamud » ci-dessous.",
        "スクロールバーは左側にあり、大きさは右上のつまみで変更します。ゲームのフォントにするには、下の「Dalamudのフォント」を選んでください。");

    // Vorschau und RP-Zeichen
    public static string ShowInputPreview => T(
        "Lange Nachrichten über der Eingabe zeigen", "Show long messages above the input",
        "Afficher les longs messages au-dessus de la saisie", "長いメッセージを入力欄の上に表示");

    public static string ShowInputPreviewHint => T(
        "Nur ohne Schreibfenster. Höchstens ein Drittel des Chats hoch, der Rest scrollt.",
        "Only without the writing window. At most a third of the chat high, the rest scrolls.",
        "Seulement sans la fenêtre d'écriture. Au plus un tiers du chat, le reste défile.",
        "作成ウィンドウを使わないときのみ。高さはチャットの3分の1まで、残りはスクロールします。");

    public static string HideRpMarkers => T("RP-Zeichen ausblenden", "Hide RP markers", "Masquer les marqueurs RP", "RP記号を隠す");

    public static string HideRpMarkersHint => T(
        "Nur in der Anzeige: Die Farbe zeigt weiter, was Handlung und was Rede ist. Gesendet wird mit den Zeichen.",
        "Display only: the colours still show action and speech. Messages are sent with the markers.",
        "Affichage seulement : les couleurs distinguent toujours action et paroles. Les messages partent avec les marqueurs.",
        "表示のみ。行動と発言は色で区別されます。送信時は記号が残ります。");

    // Snooper
    public static string SnooperTitle => T("Snooper", "Snooper", "Espion", "スヌーパー");

    public static string SnooperButton => T(
        "Snooper: nur zeigen, was dein Ziel sagt und tut", "Snooper: show only what your target says and does",
        "Espion : n'afficher que ce que dit et fait votre cible", "スヌーパー：ターゲットの発言と行動だけを表示");

    public static string SnooperHint => T(
        "Visiere jemanden an, um nur seine Emotes und Worte zu sehen.",
        "Target someone to see only their emotes and words.",
        "Ciblez quelqu'un pour ne voir que ses emotes et ses paroles.",
        "誰かをターゲットすると、その人のエモートと発言だけが表示されます。");

    public static string SnooperNothingYet(string name) => T(
        $"Noch nichts von {name}.", $"Nothing from {name} yet.",
        $"Rien de {name} pour l'instant.", $"{name}の発言はまだありません。");

    public static string SnooperPin => T(
        "Festhalten: folgt nicht mehr dem Ziel", "Pin: stop following the target",
        "Épingler : ne suit plus la cible", "固定：ターゲットに追従しない");

    public static string SnooperUnpin => T(
        "Loslassen: folgt wieder dem Ziel", "Unpin: follow the target again",
        "Détacher : suit de nouveau la cible", "固定解除：再びターゲットに追従");

    public static string SnooperClose => T(
        "Snooper schließen", "Close the snooper", "Fermer l'espion", "スヌーパーを閉じる");

    public static string SnooperResize => T(
        "Ziehen, um die Höhe zu ändern. Doppelklick: wieder Platz für 1000 Zeichen.",
        "Drag to change the height. Double-click: room for 1000 characters again.",
        "Faites glisser pour changer la hauteur. Double-clic : de nouveau la place pour 1000 caractères.",
        "ドラッグで高さを変更。ダブルクリックで1000文字分の高さに戻します。");

    public static string CommandSnoop => T(
        "Snooper ein- oder ausblenden", "Show or hide the snooper",
        "Afficher ou masquer l'espion", "スヌーパーの表示切替");

    // Trennlinien im Gruppenverlauf
    public static string NewGroup => T("Neue Gruppe", "New party", "Nouvelle équipe", "新しいパーティ");

    public static string NewContent(string name) => T(
        $"Neuer Inhalt: {name}", $"New duty: {name}", $"Nouveau contenu : {name}", $"新しいコンテンツ：{name}");

    // Großes Schreibfenster
    public static string UseWritingWindow => T(
        "Zum Schreiben ein eigenes Fenster öffnen", "Open a separate window for writing",
        "Écrire dans une fenêtre à part", "入力用のウィンドウを開く");

    public static string UseWritingWindowHint => T(
        "Groß und frei verschiebbar, gut für lange Emotes. Gilt nicht im Messenger.",
        "Large and free to move, good for long emotes. Not used in the messenger.",
        "Grande et déplaçable, idéale pour les longs emotes. Sans effet dans la messagerie.",
        "大きく、自由に動かせます。長いエモートに便利です。メッセンジャーでは使われません。");

    public static string ShowCommandHelp => T(
        "Beim Tippen von Befehlen (/) Vorschläge und Erklärung zeigen",
        "Show suggestions and help while typing commands (/)",
        "Proposer et expliquer les commandes pendant la saisie (/)",
        "コマンド（/）の入力中に候補と説明を表示する");

    public static string TranslateLabel => T("Übersetzbare Begriffe", "Auto-translate", "Traduction automatique", "定型文辞書");

    public static string TranslateHint => T(
        "Ein Wort schreiben und Tab drücken, oder Tab ohne Wort für alle Kategorien. Jeder liest den Begriff in der Sprache seines Spiels.",
        "Type a word and press Tab, or press Tab without a word for all categories. Everyone reads the phrase in their own game language.",
        "Écrivez un mot puis Tab, ou Tab sans mot pour toutes les catégories. Chacun lit l'expression dans la langue de son jeu.",
        "単語を入力してTabを押すか、何も入力せずにTabを押すとカテゴリ一覧が開きます。相手にはそのゲームの言語で表示されます。");

    public static string SuggestionHint => T(
        "Tab: weiter, Umschalt+Tab: zurück",
        "Tab: next, Shift+Tab: previous",
        "Tab : suivant, Maj+Tab : précédent",
        "Tab：次へ、Shift+Tab：前へ");

    public static string PhraseHint => T(
        "Pfeiltasten: wählen, Enter: einfügen, Esc: zurück",
        "Arrow keys: choose, Enter: insert, Esc: back",
        "Flèches : choisir, Entrée : insérer, Échap : retour",
        "矢印キー：選択、Enter：入力、Esc：戻る");

    public static string CategoryHint => T(
        "Pfeiltasten: wählen, Enter: öffnen, Esc: zurück",
        "Arrow keys: choose, Enter: open, Esc: back",
        "Flèches : choisir, Entrée : ouvrir, Échap : retour",
        "矢印キー：選択、Enter：開く、Esc：戻る");

    // Der Legasthenie-Modus. Ihn gibt es nur, wenn das Plugin Deutsch spricht, deshalb nur auf Deutsch.

    public static string DyslexiaHeading => "Lesen und Schreiben";

    public static string AboutDyslexiaPage => "Damit Lesen und Schreiben leichter fallen.";

    public static string DyslexiaMode => "Legasthenie-Modus";

    public static string DyslexiaModeHint =>
        "Mit Rechtschreibhilfe, größerer Schrift und mehr Abstand. Gilt für alle deine Charaktere, aber nur, wenn das Plugin auf Deutsch ist.";

    public static string SpellingHelp => "Rechtschreibhilfe";

    public static string SpellingHelpHint =>
        "Unterstreicht beim Schreiben, was falsch aussieht. Tab oder ein Rechtsklick auf das Wort zeigt, was du gemeint haben könntest.";

    public static string EasyReading => "Leichter lesen";

    public static string EasyReadingHint =>
        "Zeigt die Schrift im Chat etwas größer und mit mehr Platz zwischen Buchstaben und Zeilen.";

    public static string OwnWords => "Eigene Wörter";

    public static string OwnWordsHint => "Gelten immer als richtig. Trenne sie mit Komma.";

    public static string LearnWord(string word) => $"„{word}“ stimmt so";

    public static string SpellingTooltip => "Tab oder Rechtsklick zeigt Vorschläge.";

    public static string DyslexiaFontHint(ChatFont current) => current == ChatFont.OpenDyslexic
        ? "Gerade OpenDyslexic. Du kannst jede andere nehmen."
        : $"Gerade {FontName(current)}. OpenDyslexic ist für Menschen mit Legasthenie gemacht.";

    // Menü zu Namen, Links und Nachrichten
    public static string TellNotToSelf => T(
        "Flüstern (nicht an dich selbst)", "Tell (not to yourself)",
        "Message privé (pas à soi-même)", "Tell（自分には送れません）");

    public static string InviteToParty => T(
        "In die Gruppe einladen", "Invite to party", "Inviter dans l'équipe", "パーティに誘う");

    public static string TargetPlayer => T(
        "Anvisieren", "Target", "Cibler", "ターゲットする");

    public static string Examine => T(
        "Untersuchen", "Examine", "Examiner", "調べる");

    public static string AdventurerPlate => T(
        "Abenteurerpass", "Adventurer plate", "Carte de personnage", "アドベンチャラープレート");

    public static string AdventurerPlateNotYet => T(
        "Geht, sobald die Person etwas schreibt oder in deiner Nähe ist.",
        "Available once this person writes something or is near you.",
        "Disponible dès que cette personne écrit quelque chose ou se trouve près de vous.",
        "相手が発言するか、近くに来ると開けます。");

    public static string BlockFunctions => T(
        "Blockfunktionen", "Block functions", "Fonctions de blocage", "ブロック機能");

    public static string AddToBlacklist => T(
        "Auf die Schwarze Liste", "Add to blacklist", "Ajouter à la liste noire", "ブラックリストに登録する");

    public static string AddToMuteList => T(
        "Auf die Stumme Liste", "Add to mute list", "Ajouter à la liste muette", "ミュートリストに登録する");

    public static string RemoveFromMuteList => T(
        "Von Stummer Liste entfernen", "Remove from mute list", "Enlever de la liste muette", "ミュートリストの登録解除");

    public static string AddToTermFilter => T(
        "Zum Wortfilter hinzufügen", "Add to term filters", "Ajouter au filtre de mots", "ワードフィルターに登録する");

    public static string Report => T(
        "Melden", "Report", "Signaler", "報告");

    public static string ReportHint => T(
        "Öffnet den Kundendienst des Spiels. Name, Welt, Uhrzeit und Nachricht werden kopiert, dort kannst du sie mit Strg+V einfügen.",
        "Opens the game's Support Desk. Name, world, time and message are copied, so you can paste them there with Ctrl+V.",
        "Ouvre « Services et aide » du jeu. Nom, Monde, heure et message sont copiés : collez-les avec Ctrl+V.",
        "ゲームのサポートデスクを開きます。名前、ワールド、時刻、メッセージがコピーされるので、Ctrl+Vで貼り付けられます。");

    public static string FriendRequest => T(
        "Freundschaftsanfrage senden", "Send friend request", "Envoyer une demande d'ami", "フレンド申請");

    public static string CopyName => T(
        "Name kopieren", "Copy name", "Copier le nom", "名前をコピー");

    public static string CopySelection => T(
        "Markierten Text kopieren", "Copy selected text", "Copier le texte sélectionné", "選択したテキストをコピー");

    public static string CopyMessage => T(
        "Nachricht kopieren", "Copy message", "Copier le message", "メッセージをコピー");

    public static string TryOn => T(
        "Anprobieren", "Try on", "Essayer", "試着する");

    public static string FindInInventory => T(
        "Im Inventar suchen", "Search inventory", "Chercher dans l'inventaire", "所持品を検索");

    public static string SearchRecipe => T(
        "Rezept suchen", "Search recipe", "Chercher la recette", "製作手帳で検索");

    public static string LinkInChat => T(
        "Im Chat verlinken", "Link in chat", "Lier dans le chat", "チャットにリンク");

    public static string ShowOnMap => T(
        "Auf der Karte zeigen", "Show on map", "Afficher sur la carte", "マップに表示");

    public static string ShowPartyListing => T(
        "Gruppengesuch ansehen", "View party listing", "Voir l'annonce d'équipe", "パーティ募集を表示");

    public static string OpenInBrowser => T(
        "Im Browser öffnen", "Open in browser", "Ouvrir dans le navigateur", "ブラウザで開く");

    public static string CopyAddress => T(
        "Adresse kopieren", "Copy address", "Copier l'adresse", "アドレスをコピー");

    // Tooltip eines Gegenstands
    public static string ItemLevel(int level) => T(
        $"Gegenstandsstufe {level}", $"Item level {level}", $"Niveau d'objet {level}", $"アイテムレベル {level}");

    public static string RequiredLevel(int level) => T(
        $"ab Stufe {level}", $"level {level}", $"niveau {level}", $"Lv {level}～");

    // Eingabezeile
    public static string WhisperHint(string name) => T(
        $"An {name} ...", $"To {name} ...", $"À {name} ...", $"{name} へ ...");

    public static string InputHint => T(
        "Nachricht schreiben ...", "Write a message ...", "Écrire un message ...", "メッセージを入力 ...");

    public static string Channel => T("Kanal", "Channel", "Canal", "チャンネル");

    public static string UseGameChannel => T(
        "Kanal des Spiels verwenden", "Use the game's channel", "Utiliser le canal du jeu", "ゲームのチャンネルを使う");

    public static string GameChannel => T("Kanal des Spiels", "Game's channel", "Canal du jeu", "ゲームのチャンネル");

    public static string MessageCount(int count) => T(
        $"{count} Nachr.", $"{count} msgs", $"{count} messages", $"{count}通");

    public static string Cancel => T("Abbrechen", "Cancel", "Annuler", "中止");

    public static string SendingPart(int sent, int total) => T(
        $"Sende Teil {sent} von {total} ...",
        $"Sending part {sent} of {total} ...",
        $"Envoi de la partie {sent} sur {total} ...",
        $"送信中 {sent}/{total} ...");

    // Senden
    public static string EmptyMessage => T(
        "Die Nachricht ist leer.", "The message is empty.", "Le message est vide.", "メッセージが空です。");

    public static string UnsentInHistory => T(
        "Der Rest liegt im Eingabeverlauf (Pfeil hoch).",
        "The rest is in your input history (arrow up).",
        "Le reste est dans l'historique de saisie (flèche haut).",
        "残りは入力履歴にあります（↑キー）。");

    public static string StillSending => T(
        "Es wird noch gesendet. Warte kurz oder brich den Versand ab.",
        "Still sending. Wait a moment or cancel.",
        "Envoi en cours. Patientez ou annulez.",
        "送信中です。しばらく待つか、中止してください。");

    public static string ForbiddenCharacters(string which) => T(
        $"Diese Zeichen lässt der Spielchat nicht zu: {which}",
        $"The game chat does not allow these characters: {which}",
        $"Le chat du jeu refuse ces caractères : {which}",
        $"ゲームのチャットで使用できない文字が含まれています：{which}");

    public static string SendFailed => T(
        "Senden fehlgeschlagen.", "Sending failed.", "Échec de l'envoi.", "送信に失敗しました。");

    public static string SendFailedSeeLog => T(
        "Senden fehlgeschlagen, Details in /xllog.",
        "Sending failed, see /xllog for details.",
        "Échec de l'envoi, détails dans /xllog.",
        "送信に失敗しました。詳細は /xllog を確認してください。");

    public static string SendingCancelled => T(
        "Versand abgebrochen.", "Sending cancelled.", "Envoi annulé.", "送信を中止しました。");

    public static string LoggedOut => T("Ausgeloggt.", "Logged out.", "Déconnecté.", "ログアウトしました。");

    public static string ChannelChanged => T(
        "Der Kanal wurde gewechselt.", "The channel was changed.", "Le canal a changé.", "チャンネルが変更されました。");

    public static string SentSoFar(string reason, int sent, int total) => T(
        $"{reason} Gesendet: {sent} von {total}.",
        $"{reason} Sent: {sent} of {total}.",
        $"{reason} Envoyés : {sent} sur {total}.",
        $"{reason} 送信済み: {sent}/{total}");

    public static string TooLong(int maximum) => T(
        $"Höchstens {maximum} Zeichen.",
        $"At most {maximum} characters.",
        $"{maximum} caractères au maximum.",
        $"最大{maximum}文字です。");

    public static string CommandCannotSplit(string command) => T(
        $"Der Befehl {command} kann nicht auf mehrere Nachrichten verteilt werden.",
        $"The command {command} cannot be split into several messages.",
        $"La commande {command} ne peut pas être répartie sur plusieurs messages.",
        $"コマンド {command} は分割して送信できません。");

    public static string LongTellNeedsName => T(
        "Lange Flüsternachrichten bitte mit /tell Vorname Nachname@Welt senden.",
        "Please send long tells with /tell Firstname Lastname@World.",
        "Pour un long message privé, utilisez /tell Prénom Nom@Monde.",
        "長いTellは /tell 名 姓@ワールド で送信してください。");

    public static string CannotSplit => T(
        "Die Nachricht lässt sich nicht aufteilen.",
        "The message cannot be split.",
        "Impossible de découper le message.",
        "メッセージを分割できません。");

    // Einstellungen: Seiten und Suche
    public static string GroupChat => T("Chat", "Chat", "Chat", "チャット");

    public static string GroupAppearance => T("Aussehen", "Appearance", "Apparence", "外観");

    public static string GroupPlugin => T("Plugin", "Plugin", "Plugin", "プラグイン");

    public static string PageWriting => T("Schreiben", "Writing", "Écriture", "入力");

    public static string PageMentions => T(
        "Ansprache und Flüstern", "Mentions and tells", "Mentions et privés", "呼びかけとTell");

    public static string PageFilters => T(
        "Reichweite und Filter", "Range and filters", "Portée et filtres", "範囲とフィルター");

    public static string PageTabs => T("Chat-Tabs", "Chat tabs", "Onglets", "チャットタブ");

    public static string PageStyle => T("Stil und Schrift", "Style and font", "Style et police", "スタイルとフォント");

    public static string MessagesHeading => T("Nachrichten", "Messages", "Messages", "メッセージ");

    public static string PageGeneral => T("Allgemein", "General", "Général", "全般");

    public static string PageChanges => T("Änderungen", "Changelog", "Nouveautés", "更新履歴");

    public static string PageHelp => T("Hilfe und Info", "Help and about", "Aide et infos", "ヘルプと情報");

    public static string AboutChatPage => T(
        "Was in jeder Zeile steht und wie sich das Fenster verhält.",
        "What each line shows and how the window behaves.",
        "Ce que chaque ligne affiche et le comportement de la fenêtre.",
        "各行に表示するものと、ウィンドウの動作。");

    public static string AboutWritingPage => T(
        "Eingabe, Vorschläge und lange Nachrichten.",
        "Input, suggestions and long messages.",
        "Saisie, suggestions et longs messages.",
        "入力、候補、長いメッセージの設定。");

    public static string AboutTabsPage => T(
        "Was in welchem Tab steht und wohin er schreibt.",
        "What each tab shows and where it writes to.",
        "Ce que chaque onglet affiche et où il écrit.",
        "各タブに表示する内容と発言先。");

    public static string AboutMentionsPage => T(
        "Damit dir nicht entgeht, wenn dich jemand anspricht.",
        "So you don't miss it when someone talks to you.",
        "Pour ne pas manquer quand on s'adresse à vous.",
        "話しかけられたことを見逃さないために。");

    public static string AboutFiltersPage => T(
        "Nur hören, wer in der Nähe ist, und Werbung loswerden.",
        "Only hear who is nearby, and get rid of adverts.",
        "N'entendre que ceux qui sont proches, et sans publicité.",
        "近くにいる人の発言だけを表示し、宣伝を隠します。");

    public static string AboutStylePage => T(
        "So sieht dein Chat aus.",
        "How your chat looks.",
        "L'apparence de votre chat.",
        "チャットの見た目を選びます。");

    public static string AboutColorsPage => T(
        "Jede Art von Nachricht in deiner Farbe.",
        "Every kind of message in your colour.",
        "Chaque type de message dans votre couleur.",
        "メッセージの種類ごとに色を選べます。");

    public static string AboutGeneralPage => T(
        "Sprache, Charaktere und Verlauf.",
        "Language, characters and history.",
        "Langue, personnages et historique.",
        "言語、キャラクター、ログの設定。");

    public static string AboutChangesPage => T(
        "Was mit welcher Version kam.",
        "What came with each version.",
        "Ce que chaque version a apporté.",
        "各バージョンの変更点。");

    public static string AboutHelpPage => T(
        "Tasten, Befehle und Unterstützung.",
        "Keys, commands and support.",
        "Touches, commandes et soutien.",
        "キー操作、コマンド、応援について。");

    public static string SearchHint => T("Suchen", "Search", "Rechercher", "検索");

    public static string SearchClear => T("Suche leeren", "Clear search", "Effacer la recherche", "検索を消去");

    public static string SearchTitle => T("Suche", "Search", "Recherche", "検索");

    public static string SearchHits(int count) => T(
        $"Treffer: {count}",
        $"Results: {count}",
        $"Résultats : {count}",
        $"{count}件");

    public static string SearchNothing(string text) => T(
        $"Nichts zu \"{text}\" gefunden",
        $"Nothing found for \"{text}\"",
        $"Rien trouvé pour « {text} »",
        $"「{text}」は見つかりませんでした");

    public static string SearchNothingHint => T(
        "Versuch es mit einem anderen Wort, etwa \"Farbe\" oder \"Ton\".",
        "Try another word, such as \"colour\" or \"sound\".",
        "Essayez un autre mot, par exemple « couleur » ou « son ».",
        "「色」や「効果音」など、別の言葉で試してください。");

    // Einstellungen: Allgemeines
    public static string SupportOnKoFi => T(
        "Colvar auf Ko-fi unterstützen",
        "Support Colvar on Ko-fi",
        "Soutenir Colvar sur Ko-fi",
        "Ko-fi で Colvar を応援");

    public static string ChatWindowHeading => T("Chatfenster", "Chat window", "Fenêtre de chat", "チャットウィンドウ");

    public static string WindowHeading => T("Fenster", "Window", "Fenêtre", "ウィンドウ");

    public static string KeyboardHeading => T("Tastatur", "Keyboard", "Clavier", "キーボード");

    public static string FilterHeading => T("Filter", "Filters", "Filtres", "フィルター");

    public static string SentBefore => T(
        "Zuletzt Gesendetes zurückholen", "Bring back what you sent", "Reprendre un message envoyé", "送信した内容を呼び出す");

    public static string SentBeforeHint => T(
        "Im Eingabefeld, mit ↓ wieder vor. Im Schreibfenster zusammen mit Alt.",
        "In the input field, ↓ goes forward again. In the writing window together with Alt.",
        "Dans le champ de saisie, ↓ pour avancer. Dans la fenêtre d'écriture, avec Alt.",
        "入力欄で使えます。↓で新しいほうへ戻ります。作成ウィンドウではAltと一緒に押します。");

    public static string InputHeading => T("Eingabe", "Input", "Saisie", "入力欄");

    public static string LockWindow => T("Fenster sperren", "Lock window", "Verrouiller la fenêtre", "ウィンドウを固定");

    public static string LockWindowHint => T(
        "Kein versehentliches Verschieben oder Größenändern.",
        "No accidental moving or resizing.",
        "Plus de déplacement ni de redimensionnement accidentel.",
        "うっかり移動したりサイズを変えたりしません。");

    public static string ShowNoviceButton => T(
        "Neulings-Knopf zeigen", "Show the Novice Network button", "Afficher le bouton du réseau des novices",
        "ビギナーチャンネルのボタンを表示");

    public static string ShowNoviceButtonHint => T(
        "Der Setzling unten im Chat, wie im Spiel. Nur Mentoren, Neulinge und Rückkehrer sehen ihn.",
        "The sprout at the bottom of the chat, as in the game. Only mentors, New Adventurers and Returners see it.",
        "La jeune pousse en bas du chat, comme dans le jeu. Seuls les mentors, les novices et les joueurs rappelés la voient.",
        "ゲームと同じ、チャット下部の若葉ボタンです。メンター、ビギナー、リターナーにだけ表示されます。");

    public static string HistoryHeading => T("Verlauf", "History", "Historique", "ログ");

    public static string MessagesInMemory => T(
        "Nachrichten im Speicher", "Messages kept", "Messages conservés", "保持するメッセージ数");

    // Die Überschrift bleibt auch in fremder Sprache auffindbar.
    public static string LanguageHeading => T("Sprache / Language", "Language", "Langue / Language", "言語 / Language");

    public static string LanguageAutomatic => T(
        "Wie das Spiel", "Same as the game", "Comme le jeu", "ゲームと同じ");

    // Einstellungen: Aussehen
    public static string StyleHeading => T("Stil", "Style", "Style", "スタイル");

    public static string Opacity => T(
        "Deckkraft des Chatfensters", "Chat window opacity", "Opacité de la fenêtre de chat", "チャットの不透明度");

    public static string GameOpacityHint => T(
        "Im Spiel-Look gilt ein eigener Wert für den dunklen Hintergrund, bei 100 % ganz schwarz.",
        "The game look has its own value for the dark background; at 100 % it is completely black.",
        "L'apparence du jeu a sa propre valeur pour le fond sombre ; à 100 % il est entièrement noir.",
        "ゲーム風の見た目では、暗い背景に別の値が使われます。100%で完全な黒になります。");

    public static string ShowTimestamps => T(
        "Zeitstempel anzeigen", "Show timestamps", "Afficher l'heure", "時刻を表示");

    public static string ShowWorldNames => T(
        "Servernamen anzeigen", "Show world names", "Afficher le nom du monde", "ワールド名を表示");

    public static string FontSizeHint => T(
        "Stellst du für jeden Tab unter \"Chat-Tabs\" ein.",
        "Set for each tab under \"Chat tabs\".",
        "Se règle par onglet dans « Onglets ».",
        "「チャットタブ」でタブごとに設定します。");

    public static string ChatFontLabel => T("Schrift im Chat", "Chat font", "Police du chat", "チャットのフォント");

    public static string FontName(ChatFont font) => font switch
    {
        ChatFont.Dalamud => T("Schrift aus Dalamud", "Font from Dalamud", "Police de Dalamud", "Dalamudのフォント"),
        ChatFont.AtkinsonHyperlegible => "Atkinson Hyperlegible",
        ChatFont.OpenSans => "Open Sans",
        ChatFont.FiraSans => "Fira Sans",
        ChatFont.RobotoCondensed => "Roboto Condensed",
        ChatFont.Gelasio => "Gelasio",
        ChatFont.OpenDyslexic => "OpenDyslexic",
        _ => "Noto Sans",
    };

    public static string FontHint(ChatFont font) => font switch
    {
        ChatFont.AtkinsonHyperlegible => T(
            "Vom Braille Institute für gute Lesbarkeit entworfen: Ähnliche Zeichen wie I, l und 1 lassen sich leicht unterscheiden.",
            "Designed by the Braille Institute for legibility: similar characters such as I, l and 1 are easy to tell apart.",
            "Conçue par le Braille Institute pour la lisibilité : les caractères proches comme I, l et 1 se distinguent facilement.",
            "Braille Instituteが読みやすさを重視して設計したフォントです。I、l、1のような似た文字も見分けやすくなっています。"),
        ChatFont.OpenSans => T(
            "Schlicht und offen, angenehm bei langen Texten.",
            "Plain and open, comfortable for long texts.",
            "Simple et ouverte, agréable pour les longs textes.",
            "シンプルでゆったりした書体です。長い文章に向いています。"),
        ChatFont.FiraSans => T(
            "Etwas kräftiger, auch klein gut zu lesen.",
            "A little stronger, easy to read even when small.",
            "Un peu plus marquée, lisible même en petit.",
            "やや力強く、小さいサイズでも読みやすい書体です。"),
        ChatFont.RobotoCondensed => T(
            "Schmal, so passt mehr Text in eine Zeile.",
            "Narrow, so more text fits on a line.",
            "Étroite, pour faire tenir plus de texte sur une ligne.",
            "幅が狭く、1行により多くの文字が入ります。"),
        ChatFont.Gelasio => T(
            "Mit Serifen, wie in einem Buch.",
            "With serifs, like in a book.",
            "Avec empattements, comme dans un livre.",
            "本のようなセリフ体（明朝風）です。"),
        ChatFont.OpenDyslexic => T(
            "Für Menschen mit Legasthenie entworfen: Die Buchstaben sind unten dicker und stehen weit auseinander.",
            "Designed for people with dyslexia: the letters are heavier at the bottom and widely spaced.",
            "Conçue pour les personnes dyslexiques : les lettres sont plus épaisses en bas et bien espacées.",
            "ディスレクシア（読み書き障害）の方のために設計されたフォントです。文字の下側が太く、間隔も広めです。"),
        ChatFont.Dalamud => T(
            "Die Schrift, die du in Dalamud eingestellt hast. Die Spielschrift gibt es nur in wenigen Größen, dazwischen wirkt sie verwaschen.",
            "The font you set in Dalamud. The game's font only exists in a few sizes and looks blurry in between.",
            "La police choisie dans Dalamud. La police du jeu n'existe qu'en quelques tailles et paraît floue entre celles-ci.",
            "Dalamudで設定したフォントです。ゲームのフォントは一部のサイズしかなく、その間ではぼやけて見えます。"),
        _ => T(
            "In jeder Größe scharf. Hast du in Dalamud eine eigene Schrift gewählt, gilt stattdessen diese.",
            "Sharp at every size. If you picked your own font in Dalamud, that one is used instead.",
            "Nette à toutes les tailles. Si vous avez choisi votre propre police dans Dalamud, c'est elle qui est utilisée.",
            "どの文字サイズでも鮮明です。Dalamudで独自のフォントを選んでいる場合は、そちらが使われます。"),
    };

    public static string ColorsHeading => T("Farben", "Colours", "Couleurs", "色");

    public static string SpeechColorsHeading => T("Reden und Handeln", "Speaking and acting", "Paroles et actions", "会話と行動");

    public static string ChannelColorsHeading => T("Kanäle", "Channels", "Canaux", "チャンネル");

    public static string ColorName(ChatColor color) => color switch
    {
        ChatColor.Speech => T("Sagen und wörtliche Rede", "Say and spoken words", "Dire et paroles", "Say・セリフ"),
        ChatColor.Emote => T("Emotes und Handlungen", "Emotes and actions", "Emotes et actions", "エモート・動作"),
        ChatColor.Yell => Yell,
        ChatColor.Shout => Shout,
        ChatColor.GameEmote => GameEmotes,
        ChatColor.Party => Party,
        ChatColor.Alliance => Alliance,
        ChatColor.PvpTeam => PvpTeam,
        ChatColor.Tell => Tell,
        ChatColor.FreeCompany => FreeCompany,
        ChatColor.NoviceNetwork => NoviceNetwork,
        ChatColor.Linkshell => Linkshells,
        ChatColor.CrossWorldLinkshell => CrossWorldLinkshells,
        >= ChatColor.Ls1 and <= ChatColor.Ls8 => Linkshell(color - ChatColor.Ls1 + 1),
        >= ChatColor.Cwls1 and <= ChatColor.Cwls8 => CrossWorldLinkshell(color - ChatColor.Cwls1 + 1),
        ChatColor.System => SystemMessages,
        ChatColor.Echo => Echo,
        ChatColor.Error => ErrorMessages,
        ChatColor.CompanyNotice => CompanyNotices,
        ChatColor.NoviceNotice => NoviceNotices,
        ChatColor.Loot => LootMessages,
        ChatColor.Experience => ExperienceMessages,
        ChatColor.Crafting => CraftingMessages,
        ChatColor.Npc => NpcMessages,
        ChatColor.Dice => DiceMessages,
        ChatColor.Retainer => RetainerMessages,
        ChatColor.PartyFinder => PartyFinderMessages,
        ChatColor.Signs => SignMessages,
        ChatColor.Orchestrion => OrchestrionMessages,
        ChatColor.MessageBook => MessageBookMessages,
        ChatColor.Glamour => GlamourMessages,
        ChatColor.Alarm => AlarmMessages,
        ChatColor.Other => OtherMessages,
        ChatColor.BattleSystem => T("Kampfmeldungen", "Battle messages", "Messages de combat", "バトルのお知らせ"),
        ChatColor.Damage => T("Schaden", "Damage", "Dégâts", "ダメージ"),
        ChatColor.Miss => T("Verfehlt", "Missed attacks", "Attaques manquées", "ミス"),
        ChatColor.BattleAction => T("Aktionen", "Actions", "Actions", "アクション"),
        ChatColor.BattleItem => T("Gegenstände", "Items", "Objets", "アイテム"),
        ChatColor.Healing => T("Heilung", "Healing", "Soins", "回復"),
        ChatColor.Buff => T("Stärkungen", "Beneficial effects", "Effets bénéfiques", "強化効果"),
        ChatColor.Debuff => T("Schwächungen", "Detrimental effects", "Effets néfastes", "弱体効果"),
        ChatColor.MarkerStar => T("*Sternchen*", "*Asterisks*", "*Astérisques*", "*アスタリスク*"),
        ChatColor.MarkerAngle => T("<Spitze Klammern>", "<Angle brackets>", "<Chevrons>", "<山かっこ>"),
        ChatColor.MarkerSquare => T("[Eckige Klammern]", "[Square brackets]", "[Crochets]", "[角かっこ]"),
        ChatColor.MarkerQuote => T("\"Rede\"", "\"Speech\"", "\"Paroles\"", "\"セリフ\""),
        _ => "?",
    };

    public static string GameColorsHeading => T(
        "Meldungen des Spiels", "Game messages", "Messages du jeu", "ゲームからのお知らせ");

    /// <summary>Die Farbe aller Kontaktkreise, neben den einzelnen von 1 bis 8.</summary>
    public static string AllOfThem => T("Alle", "All", "Tous", "すべて");

    public static string LinkshellColorsHint => T(
        "\"Alle\" gilt für jeden Kontaktkreis, der keine eigene Farbe hat.",
        "\"All\" applies to every linkshell without its own colour.",
        "« Tous » s'applique à chaque linkshell sans couleur propre.",
        "「すべて」は、専用の色がないリンクシェルに使われます。");

    public static string GameColorsHint => T(
        "Eine eigene Farbe für Systemmeldungen gilt auch für alle anderen hier, die keine haben.",
        "Your own colour for system messages also applies to all others here that have none.",
        "Votre couleur pour les messages système s'applique aussi à tous les autres ici qui n'en ont pas.",
        "システムメッセージに色を設定すると、専用の色がない他の項目にも使われます。");

    public static string BattleColorsHeading => T("Kampflog", "Battle log", "Journal de combat", "バトルログ");

    public static string MarkerColorsHeading => T("RP-Zeichen", "RP markers", "Marqueurs RP", "RP記号");

    public static string MarkerColorsHint => T(
        "Ohne eigene Wahl wie Emotes und Handlungen. Rede wird nur in Emotes gefärbt, mit eigener Farbe in allen Kanälen.",
        "Unless set, like emotes and actions. Speech is only coloured in emotes, with its own colour in every channel.",
        "Sans choix, comme les emotes et actions. Les paroles ne sont colorées que dans les emotes ; avec leur propre couleur, dans tous les canaux.",
        "未設定ならエモート・動作と同じ色です。セリフはエモート内だけ色が付き、専用の色を選ぶと全チャンネルで付きます。");

    public static string RpColorsInTab => T(
        "RP-Farben: Handlungen und Rede einfärben", "RP colours: colour actions and speech",
        "Couleurs RP : colorer actions et paroles", "RPカラー：行動とセリフに色を付ける");

    public static string Reset => T("Zurücksetzen", "Reset", "Réinitialiser", "戻す");

    public static string ResetAllColors => T(
        "Alle Farben zurücksetzen", "Reset all colours", "Réinitialiser toutes les couleurs", "すべての色を戻す");

    public static string SampleAction => T("Aria lächelt. ", "Aria smiles. ", "Aria sourit. ", "Ariaは微笑んだ。");

    public static string SampleSpeech => T(
        "\"Schön, dich zu sehen.\"", "\"Good to see you.\"", "\"Ravie de te voir.\"", "\"会えて嬉しい\"");

    public static string SampleFarewell => T("Bis später! ", "See you later! ", "À plus tard ! ", "またね！");

    public static string SampleWave => T("*winkt*", "*waves*", "*salue*", "*手を振る*");

    public static string SampleParty => T(
        "Treffen wir uns in der Taverne?", "Shall we meet at the tavern?", "On se retrouve à la taverne ?", "酒場で会いませんか？");

    public static string SampleTell => T(
        "Ich halte dir einen Platz frei.", "I'll save you a seat.", "Je te garde une place.", "席を取っておくね。");

    // Ersteinrichtung
    public static string SetupHeading => T(
        "Ersteinrichtung", "First-time setup", "Première configuration", "初期設定");

    public static string SetupAgain => T(
        "Ersteinrichtung öffnen", "Open the first-time setup", "Ouvrir la première configuration", "初期設定を開く");

    public static string SetupAgainHint => T(
        "Die wichtigsten Einstellungen Schritt für Schritt. Was du nicht änderst, bleibt, wie es ist.",
        "The most important settings step by step. What you don't change stays as it is.",
        "Les réglages les plus importants, étape par étape. Ce que vous ne changez pas reste tel quel.",
        "重要な設定を順番に確認します。変更しない項目はそのまま残ります。");

    public static string SetupWelcome => T("Willkommen!", "Welcome!", "Bienvenue !", "ようこそ！");

    public static string AboutSetupWelcome => T(
        "In wenigen Schritten passt der Chat zu dir.",
        "A few steps and the chat suits you.",
        "Quelques étapes et le chat vous convient.",
        "いくつかの手順で、チャットを自分好みにします。");

    public static string SetupWelcomeNote => T(
        "Was du hier wählst, gilt sofort, du siehst es gleich am Chat. In den Einstellungen (/rpconfig) kannst du später alles ändern.",
        "Whatever you choose applies at once, and you can see it in the chat right away. You can change everything later in the settings (/rpconfig).",
        "Vos choix s'appliquent aussitôt et se voient directement dans le chat. Tout reste modifiable plus tard dans les réglages (/rpconfig).",
        "選んだ内容はすぐにチャットへ反映されます。後から設定画面（/rpconfig）ですべて変更できます。");

    public static string SetupFontSizeHint => T(
        "Gilt für alle Tabs.", "Applies to all tabs.", "S'applique à tous les onglets.", "すべてのタブに適用されます。");

    public static string AboutSetupChat => T(
        "Was im Chat zu sehen ist.", "What the chat shows.", "Ce que le chat affiche.", "チャットに表示する内容。");

    public static string SetupTabs => T("Deine Tabs", "Your tabs", "Vos onglets", "使うタブ");

    public static string SetupTabsHint => T(
        "\"RP\" zeigt Sagen, Rufen, Schreien, Emotes und Würfeln, \"Community\" deine Freie Gesellschaft und die Kontaktkreise. Mindestens einer bleibt.",
        "\"RP\" shows say, yell, shout, emotes and dice rolls, \"Community\" your Free Company and linkshells. At least one stays.",
        "« RP » affiche Dire, Crier, Hurler, les emotes et les dés, « Communauté » votre compagnie libre et les linkshells. Il en reste au moins un.",
        "「RP」はSay・Yell・Shout・エモート・ダイス、「コミュニティ」はフリーカンパニーとリンクシェルを表示します。少なくとも1つは残ります。");

    public static string SetupTabsNote => T(
        "Eigene Tabs mit frei gewählten Kanälen legst du in den Einstellungen unter \"Chat-Tabs\" an.",
        "You can add tabs of your own with any channels in the settings under \"Chat tabs\".",
        "Vous pouvez créer vos propres onglets, avec les canaux de votre choix, dans les réglages sous « Onglets ».",
        "好きなチャンネルを選んだ独自のタブは、設定の「チャットタブ」で作れます。");

    public static string SetupWriting => T(
        "Schreiben und Flüstern", "Writing and tells", "Écriture et messages privés", "入力とTell");

    public static string AboutSetupWriting => T(
        "Wo du schreibst und wo Geflüstertes steht.",
        "Where you write and where tells show up.",
        "Où vous écrivez et où s'affichent les messages privés.",
        "文章を書く場所と、Tellを表示する場所。");

    public static string SetupDone => T("Fertig!", "All set!", "C'est prêt !", "準備完了！");

    public static string AboutSetupDone => T(
        "Viel Spaß beim Rollenspiel.", "Enjoy your roleplay.", "Bon jeu de rôle !", "ロールプレイを楽しんでください。");

    public static string SetupDoneNote => T(
        "Ein Rechtsklick auf einen Namen im Chat öffnet Flüstern, Einladen und mehr. Zu den Einstellungen führt auch das Zahnrad in der Tab-Leiste.",
        "Right-click a name in the chat for tells, invites and more. The gear in the tab bar also leads to the settings.",
        "Un clic droit sur un nom dans le chat permet d'envoyer un message privé, d'inviter et plus encore. L'engrenage de la barre d'onglets mène aussi aux réglages.",
        "チャットの名前を右クリックすると、Tellやパーティへの誘いなどを選べます。タブバーの歯車からも設定を開けます。");

    public static string AllSettings => T("Alle Einstellungen", "All settings", "Tous les réglages", "すべての設定");

    public static string SetupNext => T("Weiter", "Next", "Suivant", "次へ");

    public static string SetupBack => T("Zurück", "Back", "Retour", "戻る");

    public static string SetupSkip => T("Überspringen", "Skip", "Passer", "スキップ");

    public static string SetupSkipHint => T(
        "Alles steht auch in den Einstellungen (/rpconfig).",
        "Everything is in the settings as well (/rpconfig).",
        "Tout se trouve aussi dans les réglages (/rpconfig).",
        "すべて設定画面（/rpconfig）でも変更できます。");

    public static string SetupFinish => T("Los geht's", "Let's go", "C'est parti", "はじめる");

    // Einstellungen: Über und Befehle
    public static string CommandsHeading => T("Befehle", "Commands", "Commandes", "コマンド");

    public static string CurrentVersion => T("Aktuell", "Current", "Actuelle", "現在");

    public static string CommandChat => T(
        "Chatfenster öffnen oder schließen",
        "Open or close the chat window",
        "Ouvrir ou fermer la fenêtre de chat",
        "チャットウィンドウの表示切替");

    public static string CommandChatHint => T(
        "Solange es offen ist, ersetzt es den Original-Chat des Spiels.",
        "While it is open, it replaces the game's own chat.",
        "Tant qu'elle est ouverte, elle remplace le chat d'origine du jeu.",
        "開いている間は、ゲーム本来のチャットの代わりになります。");

    public static string CommandSettings => T("Diese Einstellungen", "These settings", "Ces réglages", "この設定画面");

    public static string HelpSettings => T(
        "Öffnet die Einstellungen von RP Companion.",
        "Opens the RP Companion settings.",
        "Ouvre les réglages de RP Companion.",
        "RP Companionの設定を開きます。");

    // Tab-Editor
    public static string EmptyTab => T("Leerer Tab", "Empty tab", "Onglet vide", "空のタブ");

    public static string AllChannels => T("Alle Kanäle", "All channels", "Tous les canaux", "すべてのチャンネル");

    public static string TabName => T("Name", "Name", "Nom", "名前");

    public static string WritesTo => T("Schreibt in", "Writes to", "Écrit dans", "発言先");

    public static string FontSize => T("Schriftgröße", "Font size", "Taille du texte", "文字サイズ");

    public static string DefaultSize => T("Standard", "Default", "Par défaut", "標準");

    public static string MessageGap => T(
        "Abstand zwischen Nachrichten", "Space between messages", "Espace entre les messages", "メッセージの間隔");

    public static string MessageGapHint => T(
        "Mehr Luft zwischen den einzelnen Beiträgen, damit sich die Emotes mehrerer Leute leichter auseinanderhalten lassen. Aufgeteilte lange Nachrichten bleiben zusammen.",
        "More room between posts, so that the emotes of several people are easier to tell apart. Long messages sent in parts stay together.",
        "Plus d'espace entre les messages, pour mieux distinguer les emotes de plusieurs personnes. Les longs messages envoyés en plusieurs parties restent groupés.",
        "投稿の間に余白を入れ、複数の人のエモートを見分けやすくします。分割して送られた長いメッセージはひとまとまりのままです。");

    public static string CountUnread => T(
        "Ungelesene Nachrichten zählen", "Count unread messages", "Compter les messages non lus", "未読を数える");

    public static string ShownChannels => T(
        "Angezeigte Kanäle", "Shown channels", "Canaux affichés", "表示するチャンネル");

    public static string TabHeading => T("Dieser Tab", "This tab", "Cet onglet", "このタブ");

    public static string ChannelCount(int count) => T(
        $"Kanäle: {count}",
        $"Channels: {count}",
        $"Canaux : {count}",
        $"{count}チャンネル");

    public static string DragTab => T("Ziehen zum Sortieren", "Drag to reorder", "Glisser pour réordonner", "ドラッグで並べ替え");

    public static string SelectAll => T("Alle", "All", "Tous", "すべて");

    public static string SelectNone => T("Keine", "None", "Aucun", "なし");

    public static string Delete => T("Löschen (Strg)", "Delete (Ctrl)", "Supprimer (Ctrl)", "削除 (Ctrl)");

    // Kanäle und Gruppen
    public static string Say => T("Sagen", "Say", "Dire", "Say");

    public static string Yell => T("Rufen", "Yell", "Crier", "Yell");

    public static string Shout => T("Schreien", "Shout", "Hurler", "Shout");

    public static string Emote => T("Emote", "Emote", "Emote", "エモート");

    public static string CustomEmotes => T("Emotes (/em)", "Emotes (/em)", "Emotes (/em)", "エモート (/em)");

    public static string GameEmotes => T("Spiel-Emotes", "Game emotes", "Emotes du jeu", "ゲーム内エモート");

    public static string Party => T("Gruppe", "Party", "Équipe", "パーティ");

    public static string Alliance => T("Allianz", "Alliance", "Alliance", "アライアンス");

    public static string PvpTeam => T("PvP-Team", "PvP team", "Équipe JcJ", "PvPチーム");

    public static string Tell => T("Flüstern", "Tell", "Messages privés", "Tell");

    public static string FreeCompany => T(
        "Freie Gesellschaft", "Free Company", "Compagnie libre", "フリーカンパニー");

    public static string NoviceNetwork => T(
        "Neulings-Chat", "Novice Network", "Réseau des novices", "ビギナーチャンネル");

    public static string Linkshells => T("Kontaktkreise", "Linkshells", "Linkshells", "リンクシェル");

    public static string Linkshell(int number) => T(
        $"Kontaktkreis {number}", $"Linkshell {number}", $"Linkshell {number}", $"リンクシェル{number}");

    public static string CrossWorldLinkshells => T(
        "Welten-Kontaktkreise", "Cross-world Linkshells", "Linkshells inter-Monde", "クロスワールドリンクシェル");

    public static string CrossWorldLinkshell(int number) => T(
        $"Welten-Kontaktkreis {number}", $"Cross-world Linkshell {number}", $"Linkshell inter-Monde {number}", $"CWLS{number}");

    public static string Echo => T("Echo", "Echo", "Écho", "エコー");

    public static string SystemMessages => T(
        "Systemmeldungen", "System messages", "Messages système", "システムメッセージ");

    public static string ErrorMessages => T("Fehlermeldungen", "Error messages", "Messages d'erreur", "エラーメッセージ");

    public static string CompanyNotices => T(
        "FC: Anmeldungen und Mitteilungen", "FC logins and notices", "CL : connexions et annonces", "FCのログイン・お知らせ");

    public static string LootMessages => T("Beute", "Loot", "Butin", "戦利品");

    public static string ExperienceMessages => T(
        "Erfahrung und Stufen", "Experience and levels", "Expérience et niveaux", "経験値・レベル");

    public static string CraftingMessages => T(
        "Handwerk und Sammeln", "Crafting and gathering", "Artisanat et récolte", "製作・採集");

    public static string NpcMessages => T("NPCs", "NPCs", "PNJ", "NPC");

    public static string DiceMessages => T("Würfeln (/random)", "Dice rolls (/random)", "Dés (/random)", "ダイス（/random）");

    public static string RetainerMessages => T(
        "Verkäufe der Gehilfen", "Retainer sales", "Ventes des servants", "リテイナーの販売");

    public static string PartyFinderMessages => T("Gruppensuche", "Party finder", "Recherche d'équipe", "パーティ募集");

    public static string SignMessages => T("Zielmarkierungen", "Target signs", "Marqueurs de cible", "ターゲットマーカー");

    public static string OrchestrionMessages => T("Orchestrion", "Orchestrion", "Orchestrion", "オーケストリオン");

    public static string MessageBookMessages => T("Nachrichtenbuch", "Message book", "Livre de messages", "メッセージブック");

    public static string GlamourMessages => T("Projektionen", "Glamours", "Mirages", "ミラージュプリズム");

    public static string AlarmMessages => T("Wecker", "Alarms", "Alarmes", "アラーム");

    // Dieselben Hinweise wie am Knopf des Spiels.
    public static string JoinNoviceNetwork => T(
        "Am Neulings-Chat teilnehmen", "Join Novice Network", "Rejoindre le réseau des novices", "ビギナーチャンネルに参加");

    public static string NoviceMembers => T(
        "Teilnehmerliste des Neulings-Chats anzeigen", "Novice Network List", "Réseau des novices",
        "ビギナーチャンネル参加者リスト");

    public static string NoviceNotices => T(
        "Neulings-Chat: Hinweise", "Novice Network notices", "Réseau des novices : annonces", "ビギナーチャンネルのお知らせ");

    public static string OtherMessages => T("Alles andere", "Everything else", "Tout le reste", "上記以外");

    public static string GroupRoleplay => T("Rollenspiel", "Roleplay", "Jeu de rôle", "ロールプレイ");

    public static string GroupPartyAndPrivate => T(
        "Gruppe und privat", "Party and private", "Équipe et privé", "パーティ・個人");

    public static string GroupCommunity => T("Community", "Community", "Communauté", "コミュニティ");

    public static string GroupOther => T("Sonstiges", "Other", "Divers", "その他");

    /// <summary>Name eines mitgelieferten Tabs.</summary>
    public static string PresetName(TabPreset preset) => preset switch
    {
        TabPreset.All => T("Alle", "All", "Tous", "すべて"),
        TabPreset.Roleplay => "RP",
        TabPreset.Group => Party,
        TabPreset.Tell => T("Flüstern", "Tell", "Privé", "Tell"),
        TabPreset.Community => GroupCommunity,
        TabPreset.System => T("System", "System", "Système", "システム"),
        TabPreset.New => NewTab,
        _ => "Tab",
    };
}
