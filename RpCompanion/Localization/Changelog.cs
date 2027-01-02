namespace RpCompanion.Localization;

/// <summary>Eine Änderung in allen vier Sprachen.</summary>
public sealed record Change(string De, string En, string Fr, string Ja)
{
    public string Text => L.Current switch
    {
        UiLanguage.German => De,
        UiLanguage.French => Fr,
        UiLanguage.Japanese => Ja,
        _ => En,
    };
}

public sealed record Release(string Version, DateOnly Date, params Change[] Changes);

/// <summary>
/// Was sich je Version geändert hat, neueste zuerst. Vor jeder Veröffentlichung oben
/// ergänzen; die Tests verlangen, dass der oberste Eintrag zur Versionsnummer passt.
/// </summary>
public static class Changelog
{
    public static readonly IReadOnlyList<Release> Releases =
    [
        new("0.5.32.0", new DateOnly(2027, 1, 2),
            new Change(
                "Die Einstellungen sind neu sortiert: erst das Aussehen, dann Lesen und Schreiben, zuletzt das Plugin selbst. Was zusammengehört, steht jetzt auf einer Seite, etwa Ansprache, Messenger und Ton. Deine Einstellungen bleiben, wie sie sind.",
                "The settings are sorted anew: appearance first, then reading and writing, and the plugin itself last. What belongs together is now on one page, such as mentions, the messenger and the sound. Your settings stay as they are.",
                "Les réglages sont réorganisés : d'abord l'apparence, puis la lecture et l'écriture, enfin le plugin lui-même. Ce qui va ensemble se trouve sur une même page, comme les mentions, la messagerie et le son. Vos réglages restent tels quels.",
                "設定画面を整理し直しました。最初に外観、次に読み書き、最後にプラグイン自体の設定が並びます。呼びかけ・メッセンジャー・効果音のように関連する項目は1ページにまとまりました。設定内容はそのままです。"),
            new Change(
                "Neu: Unter „Hilfe und Info“ stehen alle Tasten und Befehle beisammen. Auch die Ersteinrichtung öffnest du dort noch einmal.",
                "New: “Help and about” lists all keys and commands in one place. You can also open the first-time setup again there.",
                "Nouveau : « Aide et infos » réunit toutes les touches et commandes. Vous pouvez aussi y rouvrir la première configuration.",
                "新機能：「ヘルプと情報」にキー操作とコマンドをまとめました。初期設定もここからもう一度開けます。"),
            new Change(
                "Der Legasthenie-Modus hat in den Einstellungen eine eigene Seite, solange das Plugin auf Deutsch ist.",
                "Dyslexia mode has its own settings page while the plugin is in German.",
                "Le mode dyslexie a sa propre page dans les réglages lorsque le plugin est en allemand.",
                "プラグインがドイツ語のとき、ディスレクシア（読み書き障害）モードが専用の設定ページになりました。"),
            new Change(
                "Das Zahnrad öffnet die Einstellungen dort, wo du zuletzt warst.",
                "The gear opens the settings where you left off.",
                "L'engrenage ouvre les réglages là où vous les aviez laissés.",
                "歯車を押すと、前回開いていたページから設定が開きます。")),
        new("0.5.31.0", new DateOnly(2027, 1, 2),
            new Change(
                "Neu: Der Neulings-Knopf des Spiels ist unten im Chat. Mit dem Setzling nimmst du am Neulings-Chat teil oder öffnest die Teilnehmerliste. Ihn sehen Mentoren, Neulinge und Rückkehrer; abschalten lässt er sich in den Einstellungen unter „Chatfenster“.",
                "New: the game's Novice Network button is now at the bottom of the chat. The sprout lets you join the Novice Network or opens its member list. Mentors, New Adventurers and Returners see it; you can turn it off in the settings under “Chat window”.",
                "Nouveau : le bouton du réseau des novices du jeu se trouve en bas du chat. La jeune pousse vous fait rejoindre le réseau ou ouvre la liste des participants. Elle est visible pour les mentors, les novices et les joueurs rappelés ; vous pouvez la désactiver dans les paramètres, sous « Fenêtre de chat ».",
                "新機能：ゲームのビギナーチャンネルボタンがチャットの下部に付きました。若葉を押すとビギナーチャンネルに参加したり、参加者リストを開いたりできます。メンター、ビギナー、リターナーに表示され、設定の「チャットウィンドウ」でオフにできます。")),
        new("0.5.30.4", new DateOnly(2027, 1, 2),
            new Change(
                "Behoben: Was du aus Word oder dem Browser in den Chat einfügst, behält in der Zwischenablage jetzt Bilder und Formatierung und lässt sich danach woanders ganz normal einfügen.",
                "Fixed: what you paste into the chat from Word or a browser now keeps its pictures and formatting in the clipboard, so you can still paste it normally elsewhere.",
                "Corrigé : ce que vous collez dans le chat depuis Word ou un navigateur garde maintenant ses images et sa mise en forme dans le presse-papiers, et peut ensuite être collé normalement ailleurs.",
                "修正：Wordやブラウザからチャットに貼り付けても、クリップボードの画像や書式が失われなくなり、ほかの場所にもそのまま貼り付けられます。"),
            new Change(
                "Behoben: Lange Nachrichten mit einem langen Link erscheinen jetzt auch dann als ein Block, wenn Text direkt am Link klebt oder auf Japanisch geschrieben ist.",
                "Fixed: long messages with a long link now also appear as one block when text touches the link or is written in Japanese.",
                "Corrigé : les longs messages contenant un long lien s'affichent maintenant en un seul bloc même si du texte touche le lien ou est écrit en japonais.",
                "修正：長いリンクを含む長いメッセージは、リンクのすぐ前後に文字がある場合や日本語の場合でも、1つにまとまって表示されます。"),
            new Change(
                "Behoben: Die Umstellung auf Sommer- oder Winterzeit bringt lange Nachrichten nicht mehr durcheinander.",
                "Fixed: switching to or from daylight saving time no longer mixes up long messages.",
                "Corrigé : le passage à l'heure d'été ou d'hiver ne perturbe plus les longs messages.",
                "修正：夏時間と冬時間の切り替えで、長いメッセージの表示が乱れなくなりました。"),
            new Change(
                "Behoben: War das Plugin beim Ausloggen ausgeschaltet, kam der alte Chat danach wieder.",
                "Fixed: if the plugin was turned off while you logged out, the old chat came back afterwards.",
                "Corrigé : si le plugin était désactivé pendant la déconnexion, l'ancien chat réapparaissait ensuite.",
                "修正：プラグインを無効にしたままログアウトすると、あとで古いチャットが再び表示されることがありました。")),
        new("0.5.30.3", new DateOnly(2027, 1, 2),
            new Change(
                "Behoben: Beim Einfügen mit Strg+V verschwinden Emojis und unsichtbare Zeichen jetzt aus dem Text, statt als � stehen zu bleiben. Tabulatoren werden zu Leerzeichen.",
                "Fixed: when pasting with Ctrl+V, emoji and invisible characters are now removed from the text instead of staying as �. Tabs become spaces.",
                "Corrigé : lors d'un collage avec Ctrl+V, les emojis et les caractères invisibles sont maintenant retirés du texte au lieu de rester sous forme de �. Les tabulations deviennent des espaces.",
                "修正：Ctrl+Vで貼り付けたとき、絵文字や見えない文字が「�」として残らず、取り除かれるようになりました。タブは空白になります。"),
            new Change(
                "Lässt der Spielchat Zeichen nicht zu, steht jetzt dabei, welche es sind.",
                "If the game chat does not allow certain characters, the message now names them.",
                "Si le chat du jeu refuse certains caractères, le message indique maintenant lesquels.",
                "ゲームのチャットで使用できない文字がある場合、どの文字かが表示されるようになりました。"),
            new Change(
                "Behoben: Lange Nachrichten mit einem sehr langen Link erscheinen wieder als ein Block.",
                "Fixed: long messages with a very long link appear as one block again.",
                "Corrigé : les longs messages contenant un très long lien s'affichent à nouveau en un seul bloc.",
                "修正：とても長いリンクを含む長いメッセージが、再び1つにまとまって表示されます。"),
            new Change(
                "Behoben: Im Legasthenie-Modus stockte das Spiel bei den ersten Verbesserungen kurz. Außerdem kennt er mehr Wörter aus Emotes, etwa „achselzuckend“, „tränenüberströmt“ und „Schwertknauf“.",
                "Fixed: in the German dyslexia mode, the first corrections made the game stutter briefly. It also knows more German words used in emotes.",
                "Corrigé : dans le mode dyslexie allemand, les premières corrections provoquaient une brève saccade. Il connaît aussi davantage de mots allemands utilisés dans les emotes.",
                "修正：ドイツ語向けのディスレクシアモードで、最初の修正候補を出すときにゲームが一瞬止まることがありました。エモートでよく使うドイツ語の単語も増えました。")),
        new("0.5.30.2", new DateOnly(2027, 1, 2),
            new Change(
                "Behoben: Emojis und seltene Schriftzeichen aus einer Eingabehilfe (IME) konnten das Spiel abstürzen lassen. Das Spiel kennt sie nicht, deshalb verschwinden sie jetzt einfach aus dem Textfeld.",
                "Fixed: emoji and rare characters from an input method (IME) could crash the game. The game does not support them, so they are now simply removed from the text field.",
                "Corrigé : les emojis et caractères rares saisis avec une méthode d'entrée (IME) pouvaient faire planter le jeu. Le jeu ne les connaît pas, ils sont donc simplement retirés du champ.",
                "修正：IMEから絵文字や特殊な漢字を入力すると、ゲームが強制終了することがありました。ゲームで使えない文字のため、入力欄から自動的に取り除かれます。"),
            new Change(
                "Behoben: Im Legasthenie-Modus ruckelte das Spiel, wenn in einem sehr langen Text viele unbekannte Wörter standen.",
                "Fixed: in the German dyslexia mode, very long texts with many unknown words slowed the game down.",
                "Corrigé : dans le mode dyslexie allemand, les textes très longs avec beaucoup de mots inconnus ralentissaient le jeu.",
                "修正：ドイツ語向けのディスレクシアモードで、知らない単語の多い長い文章を入力するとゲームが重くなることがありました。"),
            new Change(
                "Behoben: „… stimmt so“ wirkt jetzt auch bei Wörtern mit geschwungenem Apostroph, und das Feld „Eigene Wörter“ schneidet lange Listen nicht mehr ab.",
                "Fixed: in the German dyslexia mode, learned words with a curly apostrophe are accepted, and long word lists are no longer cut off.",
                "Corrigé : dans le mode dyslexie allemand, les mots appris avec une apostrophe courbe sont acceptés et les longues listes ne sont plus coupées.",
                "修正：ドイツ語向けのディスレクシアモードで、曲がったアポストロフィを含む単語も登録でき、長い単語リストが途中で切れなくなりました。"),
            new Change(
                "Behoben: Die Rechtschreibhilfe prüft nach „/tell <t>“ jetzt auch das erste Wort.",
                "Fixed: the German spelling help now also checks the first word after \"/tell <t>\".",
                "Corrigé : l'aide à l'orthographe allemande vérifie aussi le premier mot après « /tell <t> ».",
                "修正：ドイツ語のつづりチェックが「/tell <t>」の直後の単語も確認するようになりました。")),
        new("0.5.30.1", new DateOnly(2027, 1, 2),
            new Change(
                "Neu: „Leichter lesen“ im Legasthenie-Modus gilt jetzt für jede Schrift im Chat und macht sie größer und luftiger.",
                "New: in the German dyslexia mode, easier reading now works with every chat font.",
                "Nouveau : dans le mode dyslexie allemand, la lecture facilitée fonctionne avec toutes les polices du chat.",
                "新機能：ドイツ語向けのディスレクシアモードの読みやすい表示が、チャットのすべてのフォントで使えるようになりました。"),
            new Change(
                "Neu: OpenDyslexic steht mit in der Auswahl unter „Stil und Schrift“.",
                "New: OpenDyslexic can be chosen as the chat font under \"Style and font\".",
                "Nouveau : OpenDyslexic peut être choisie comme police du chat sous « Style et police ».",
                "新機能：チャットのフォントとしてOpenDyslexicを選べるようになりました。")),
        new("0.5.30.0", new DateOnly(2027, 1, 1),
            new Change(
                "Neu: der Legasthenie-Modus, unter „Allgemein“. Beim Schreiben unterstreicht er, was falsch aussieht, und Tab oder ein Rechtsklick auf das Wort zeigt, was du gemeint haben könntest. Auf Wunsch steht der Chat in der Schrift OpenDyslexic, etwas größer und mit mehr Platz. Es gibt ihn nur, wenn das Plugin auf Deutsch ist.",
                "New: a dyslexia mode for German, under \"General\". It underlines misspelled words while you write and suggests what you may have meant, and it can show the chat in the OpenDyslexic font. It is only available while the plugin is set to German.",
                "Nouveau : un mode dyslexie pour l'allemand, sous « Général ». Il souligne les mots mal écrits pendant la saisie, propose des corrections et peut afficher le chat dans la police OpenDyslexic. Il n'est disponible que lorsque le plugin est en allemand.",
                "新機能：ドイツ語向けのディスレクシア（読み書き障害）モードを「全般」に追加しました。入力中につづりの誤りに下線を引いて候補を表示し、チャットをOpenDyslexicフォントで表示することもできます。プラグインの言語がドイツ語のときだけ利用できます。")),
        new("0.5.29.0", new DateOnly(2027, 1, 1),
            new Change(
                "Neu: Der Chat überdauert künftige Updates des Plugins. Nachrichten, offene Gespräche und angefangene Texte sind danach wieder da, erst beim Ausloggen oder Beenden des Spiels verschwinden sie. Bei diesem Update beginnt er noch ein letztes Mal leer.",
                "New: the chat survives future updates of the plugin. Messages, open conversations and unfinished texts are back afterwards and only go away when you log out or close the game. With this update it starts empty one last time.",
                "Nouveau : le chat survit aux prochaines mises à jour du plugin. Messages, conversations ouvertes et textes commencés sont de nouveau là ensuite et ne disparaissent qu'à la déconnexion ou à la fermeture du jeu. Avec cette mise à jour, il repart vide une dernière fois.",
                "新機能：今後はプラグインを更新してもチャットが消えません。メッセージ、開いている会話、入力途中の文章は更新後も元に戻り、ログアウトするかゲームを終了したときにだけ消えます。今回の更新では、最後に一度だけ空の状態から始まります。")),
        new("0.5.28.3", new DateOnly(2027, 1, 1),
            new Change(
                "Neu: Nachrichten mit deinem Namen gelten als gelesen, sobald du in den Chat klickst oder zu schreiben beginnst. Das goldene Leuchten verschwindet dann, und nur ein blasser Strich am Rand zeigt noch die Stelle. Was gerade nicht zu sehen ist, leuchtet weiter, bis du dort warst.",
                "New: messages with your name count as read as soon as you click into the chat or start writing. The golden glow then fades, and only a faint line at the edge still marks the spot. Anything not in view keeps glowing until you have been there.",
                "Nouveau : les messages contenant votre nom sont considérés comme lus dès que vous cliquez dans le chat ou commencez à écrire. La lueur dorée disparaît alors, et seul un trait pâle au bord indique encore l'endroit. Ce qui n'est pas visible continue de briller jusqu'à ce que vous y soyez passé.",
                "新機能：自分の名前を含むメッセージは、チャットをクリックするか入力を始めると既読になります。金色の強調が消え、端の薄い線だけが残ります。画面に表示されていないものは、そこを見るまで強調されたままです。")),
        new("0.5.28.2", new DateOnly(2027, 1, 1),
            new Change(
                "Behoben: Ausgeblendete Klammern nahmen andere Zeichen direkt daneben mit, aus \"[<3]\" wurde \"3\". Jetzt verschwindet nur, was du ausgewählt hast.",
                "Fixed: hidden brackets took other characters right next to them along, so \"[<3]\" became \"3\". Now only what you chose disappears.",
                "Corrigé : les crochets masqués emportaient aussi les signes juste à côté, « [<3] » devenait « 3 ». Seul ce que vous avez choisi disparaît désormais.",
                "修正：カッコを非表示にすると、すぐ隣の別の記号まで消え、「[<3]」が「3」になっていました。選んだ記号だけが消えるようになりました。"),
            new Change(
                "Behoben: Der Filter für Gil-Werbung hielt Angaben wie \"2 Europeans\" für einen Preis in Euro und konnte so normale Nachrichten ausblenden.",
                "Fixed: the filter for gil adverts took wording such as \"2 Europeans\" for a price in euros and could hide normal messages because of it.",
                "Corrigé : le filtre des publicités de gils prenait une tournure comme « 2 Europeans » pour un prix en euros et pouvait ainsi masquer des messages normaux.",
                "修正：ギル販売の宣伝フィルターが「2 Europeans」のような表現をユーロの価格とみなし、普通のメッセージを隠してしまうことがありました。"),
            new Change(
                "Behoben: In den gespeicherten Textdateien konnte dieselbe Trennlinie, etwa \"Neue Gruppe\", mehrmals hintereinander stehen.",
                "Fixed: in the saved text files the same divider, such as \"New party\", could appear several times in a row.",
                "Corrigé : dans les fichiers texte enregistrés, la même ligne de séparation, comme « Nouvelle équipe », pouvait apparaître plusieurs fois de suite.",
                "修正：保存されたテキストファイルに、「新しいパーティ」などの同じ区切り線が続けて何度も入ることがありました。"),
            new Change(
                "Mit verborgenen Namen läuft der Chat unter vielen Leuten jetzt flüssiger.",
                "With names hidden, the chat now runs more smoothly among many people.",
                "Avec les noms masqués, le chat est désormais plus fluide quand il y a beaucoup de monde.",
                "名前を隠しているとき、人が多い場所でもチャットの動作が軽くなりました。")),
        new("0.5.28.1", new DateOnly(2027, 1, 1),
            new Change(
                "Behoben: Strg+C kopiert den markierten Text jetzt auch wirklich. Bisher ging das nur per Rechtsklick.",
                "Fixed: Ctrl+C now really copies the selected text. Until now only the right-click did.",
                "Corrigé : Ctrl+C copie maintenant réellement le texte sélectionné. Jusqu'ici, seul le clic droit fonctionnait.",
                "修正：Ctrl+Cで選択したテキストをコピーできるようになりました。これまでは右クリックでしかコピーできませんでした。")),
        new("0.5.28.0", new DateOnly(2027, 1, 1),
            new Change(
                "Neu: Text im Chat, im Messenger und im Snooper lässt sich mit der Maus markieren, auch über mehrere Nachrichten; ein Doppelklick markiert ein Wort. Kopieren geht mit Strg+C oder per Rechtsklick. Das Fenster verschiebst du weiterhin an jeder Stelle ohne Text, etwa neben den Tabs.",
                "New: you can now select text with the mouse in the chat, the messenger and the snooper, even across several messages; a double-click selects a word. Copy it with Ctrl+C or with a right-click. You can still move the window by dragging any spot without text, for example next to the tabs.",
                "Nouveau : vous pouvez désormais sélectionner du texte à la souris dans le chat, la messagerie et l'espion, même sur plusieurs messages ; un double-clic sélectionne un mot. Copiez-le avec Ctrl+C ou par un clic droit. La fenêtre se déplace toujours en la faisant glisser à un endroit sans texte, par exemple à côté des onglets.",
                "新機能：チャット、メッセンジャー、スヌーパーのテキストをマウスで選択できるようになりました。複数のメッセージにまたがる選択もでき、ダブルクリックで単語を選択します。Ctrl+Cまたは右クリックでコピーできます。ウィンドウは、これまでどおりタブの横など文字のない場所をドラッグして動かせます。")),
        new("0.5.27.1", new DateOnly(2027, 1, 1),
            new Change(
                "Behoben: Bei vielen Tabs wurde die Tab-Leiste vor den Knöpfen abgeschnitten, im Stil \"Wie im Spiel\" schon ab dem fünften oder sechsten. Was nicht hinpasst, steht jetzt hinter einem Knopf wie \"+2\", und der offene Tab bleibt immer zu sehen.",
                "Fixed: with many tabs the tab bar was cut off in front of the buttons, in the \"Like the game\" style from the fifth or sixth tab on. Tabs that don't fit are now behind a button such as \"+2\", and the open tab always stays visible.",
                "Corrigé : avec beaucoup d'onglets, la barre était coupée devant les boutons, dès le cinquième ou sixième onglet avec le style « Comme le jeu ». Les onglets qui ne tiennent pas se trouvent maintenant derrière un bouton comme « +2 », et l'onglet ouvert reste toujours visible.",
                "修正：タブが多いとタブバーがボタンの手前で途切れていました（「ゲーム風」では5～6個目から）。入りきらないタブは「+2」のようなボタンから開けるようになり、開いているタブは常に表示されます。")),
        new("0.5.27.0", new DateOnly(2027, 1, 1),
            new Change(
                "Neu: Beim ersten Start richtest du RP Companion jetzt in einem kleinen Fenster ein, Schritt für Schritt: Sprache, Stil, Tabs, Schreiben, Messenger und Ansprache. Nutzt du es schon länger, bleibt alles, wie es ist; öffnen kannst du das Fenster jederzeit in den Einstellungen unter \"Allgemein\".",
                "New: on the first start a small window now helps you set up RP Companion step by step: language, style, tabs, writing, messenger and mentions. If you already use it, everything stays as it is; you can open the window at any time in the settings under \"General\".",
                "Nouveau : au premier démarrage, une petite fenêtre vous aide désormais à configurer RP Companion étape par étape : langue, style, onglets, écriture, messagerie et mentions. Si vous l'utilisez déjà, rien ne change ; vous pouvez ouvrir cette fenêtre à tout moment dans les réglages sous « Général ».",
                "新機能：初めて起動したとき、小さなウィンドウでRP Companionを順番に設定できるようになりました（言語、スタイル、タブ、入力、メッセンジャー、呼びかけ）。すでにお使いの場合、設定はそのまま変わりません。このウィンドウは設定の「全般」からいつでも開けます。"),
            new Change(
                "Solange das Fenster von RP Companion offen ist, bleibt der Original-Chat des Spiels jetzt immer ausgeblendet; die Einstellung dafür entfällt. Schließt du das Fenster, etwa mit /rpchat, ist er wieder da.",
                "While the RP Companion window is open, the game's own chat now always stays hidden; the setting for it is gone. Close the window, for example with /rpchat, and it is back.",
                "Tant que la fenêtre de RP Companion est ouverte, le chat d'origine du jeu reste désormais toujours masqué ; le réglage correspondant disparaît. Fermez la fenêtre, par exemple avec /rpchat, et il revient.",
                "RP Companionのウィンドウを開いている間、ゲーム本来のチャットは常に非表示になりました（この設定項目は廃止しました）。/rpchat などでウィンドウを閉じると、また表示されます。")),
        new("0.5.26.0", new DateOnly(2026, 12, 31),
            new Change(
                "Neu: Der Abenteurerpass öffnet sich im Menü zu einem Namen jetzt in jedem Chat, etwa in Gesellschaft, Kontaktkreis und Flüstern, auch wenn die Person weit weg ist. Sie muss nur etwas geschrieben haben, seit du angemeldet bist.",
                "New: the menu of a name now opens the adventurer plate in every chat, such as free company, linkshell and tell, even when that person is far away. They only need to have written something since you logged in.",
                "Nouveau : le menu d'un nom ouvre désormais la carte de personnage dans tous les canaux (compagnie libre, linkshell, message privé, etc.), même si la personne est loin. Il suffit qu'elle ait écrit quelque chose depuis votre connexion.",
                "新機能：名前のメニューから、フリーカンパニー、リンクシェル、Tellなどすべてのチャットでアドベンチャラープレートを開けるようになりました。相手が遠くにいても、ログイン後に発言していれば表示できます。"),
            new Change(
                "Neu: \"Melden\" im Menü zu einem Namen. Es öffnet den Kundendienst des Spiels und kopiert Name, Welt, Uhrzeit und Nachricht, damit du sie dort einfügen kannst.",
                "New: \"Report\" in the menu of a name. It opens the game's Support Desk and copies name, world, time and message, so you can paste them there.",
                "Nouveau : « Signaler » dans le menu d'un nom. Cela ouvre « Services et aide » du jeu et copie le nom, le Monde, l'heure et le message pour que vous puissiez les y coller.",
                "新機能：名前のメニューに「報告」を追加しました。ゲームのサポートデスクを開き、名前、ワールド、時刻、メッセージをコピーするので、そのまま貼り付けられます。"),
            new Change(
                "Neu: Blockfunktionen im Menü zu einem Namen, also Schwarze Liste, Stumme Liste und Wortfilter. Einladungen und Freundschaftsanfragen gehen jetzt auch bei Personen, die nicht in deiner Nähe sind.",
                "New: block functions in the menu of a name: blacklist, mute list and term filters. Party invites and friend requests now also work for people who are not near you.",
                "Nouveau : les fonctions de blocage dans le menu d'un nom : liste noire, liste muette et filtre de mots. Les invitations en équipe et les requêtes d'ami fonctionnent aussi pour les personnes éloignées.",
                "新機能：名前のメニューにブロック機能（ブラックリスト、ミュートリスト、ワードフィルター）を追加しました。パーティへの誘いとフレンド申請は、近くにいない相手にも送れるようになりました。")),
        new("0.5.25.4", new DateOnly(2026, 12, 31),
            new Change(
                "Der Filter für Gil-Werbung blendet jetzt auch Werbung für gekaufte Carries aus, etwa für Ultimates und Raids. Einladungen in Casinos und andere Etablissements bleiben sichtbar.",
                "The gil advert filter now also hides adverts for paid carries, for example for ultimates and raids. Invitations to casinos and other venues stay visible.",
                "Le filtre des pubs de gils masque désormais aussi les pubs de carries payants, par exemple pour les raids fatals et les raids. Les invitations aux casinos et autres établissements restent visibles.",
                "ギル販売の宣伝フィルターが、絶やレイドなどの攻略代行の宣伝も隠すようになりました。カジノなどのお店への招待はこれまでどおり表示されます。")),
        new("0.5.25.3", new DateOnly(2026, 12, 30),
            new Change(
                "Behoben: In langen Nachrichten konnte ein Teil mit \"/\" beginnen, etwa bei \"// bin gleich wieder da\". Das Spiel hielt ihn für einen Befehl, und er kam nicht an.",
                "Fixed: in long messages a part could start with \"/\", for example with \"// be right back\". The game took it for a command, and the part did not arrive.",
                "Corrigé : dans les longs messages, une partie pouvait commencer par « / », par exemple avec « // je reviens ». Le jeu la prenait pour une commande et elle n'arrivait pas.",
                "修正：長いメッセージを分けた一部が「// すぐ戻ります」のように「/」で始まると、ゲームにコマンドとみなされ、届かないことがありました。"),
            new Change(
                "Behoben: Stand vor einem Befehl wie /em ein Leerzeichen, galt er bei langen Nachrichten nur für den ersten Teil. Auch doppelte Leerzeichen hinter /tell stören jetzt nicht mehr.",
                "Fixed: with a space before a command such as /em, the command only applied to the first part of a long message. Double spaces after /tell no longer cause trouble either.",
                "Corrigé : avec une espace devant une commande comme /em, celle-ci ne s'appliquait qu'à la première partie d'un long message. Les doubles espaces après /tell ne posent plus de problème non plus.",
                "修正：「/em」などのコマンドの前に空白があると、長いメッセージの最初の部分にしかコマンドが使われませんでした。「/tell」の後に空白が二つあっても問題なくなりました。"),
            new Change(
                "Behoben: Bricht eine lange Nachricht ab, steht der Rest jetzt genau so in der Eingabe, wie du ihn geschrieben hast. Bisher konnten Leerzeichen fehlen oder dazukommen.",
                "Fixed: when a long message is interrupted, the rest now returns to the input exactly as you wrote it. Until now spaces could go missing or be added.",
                "Corrigé : quand un long message est interrompu, le reste revient désormais dans la saisie exactement comme vous l'avez écrit. Des espaces pouvaient manquer ou s'ajouter.",
                "修正：長いメッセージの送信が中断されたとき、残りの文章が書いたとおりに入力欄へ戻るようになりました。これまでは空白が消えたり増えたりすることがありました。"),
            new Change(
                "Behoben: Im Schreibfenster kam Strg+Z nicht über einen Zeilenumbruch hinaus. Kopierter Text enthält dort auch keine Umbrüche mehr, die nur von der Breite des Fensters stammen.",
                "Fixed: in the writing window, Ctrl+Z got stuck at line breaks. Text copied there no longer contains breaks that only come from the width of the window.",
                "Corrigé : dans la fenêtre d'écriture, Ctrl+Z restait bloqué aux retours à la ligne. Le texte copié ne contient plus non plus de retours dus uniquement à la largeur de la fenêtre.",
                "修正：作成ウィンドウで、Ctrl+Zが改行の位置で止まっていました。また、コピーした文章に、ウィンドウの幅による改行が入らなくなりました。"),
            new Change(
                "Behoben: Nach dem Einfügen eines langen Textes in die Eingabezeile lag der Cursor hinter der Zeichenzahl versteckt. Bei \"Wie im Spiel\" schob Umschalt+Mausrad den Chattext seitlich aus dem Fenster.",
                "Fixed: after pasting a long text into the input line, the cursor was hidden behind the character count. With \"Like the game\", Shift+mouse wheel pushed the chat text sideways out of the window.",
                "Corrigé : après avoir collé un long texte dans la ligne de saisie, le curseur était caché derrière le nombre de caractères. Avec « Comme le jeu », Maj+molette faisait sortir le texte du chat sur le côté.",
                "修正：入力欄に長い文章を貼り付けると、カーソルが文字数の後ろに隠れていました。「ゲーム風」では、Shift+マウスホイールでチャットの文章が横にずれて見えなくなっていました。"),
            new Change(
                "Behoben: Adressen ohne \"https://\" davor, die mit \"http\" beginnen, etwa httpbin.org, öffneten sich beim Anklicken nicht.",
                "Fixed: addresses without \"https://\" that start with \"http\", such as httpbin.org, did not open when clicked.",
                "Corrigé : les adresses sans « https:// » qui commencent par « http », comme httpbin.org, ne s'ouvraient pas au clic.",
                "修正：httpbin.orgのように「http」で始まり「https://」の付いていないアドレスが、クリックしても開きませんでした。"),
            new Change(
                "Tooltips des Spiels, die neben den Chat rücken, berücksichtigen jetzt die eingestellte Größe der Spieloberfläche.",
                "Game tooltips that move next to the chat now take the size of the game's interface into account.",
                "Les infobulles du jeu qui se décalent à côté du chat tiennent désormais compte de la taille de l'interface du jeu.",
                "チャットの横に移動するゲームのツールチップが、ゲームのUIサイズに合わせて動くようになりました。")),
        new("0.5.25.2", new DateOnly(2026, 12, 30),
            new Change(
                "Behoben: Wechselst du den Charakter, konnten die ersten Nachrichten danach noch dem vorherigen zugeordnet und in seinem Verlaufsordner gespeichert werden.",
                "Fixed: after switching characters, the first messages could still be assigned to the previous one and saved in its history folder.",
                "Corrigé : après un changement de personnage, les premiers messages pouvaient encore être attribués au précédent et enregistrés dans son dossier d'historique.",
                "修正：キャラクターを切り替えた直後のメッセージが、前のキャラクターのものとして扱われ、そのログフォルダーに保存されることがありました。"),
            new Change(
                "Behoben: Endet eine lange Nachricht auf \"(3/3)\" und fehlen die Teile davor, wird die nächste Nachricht der Person nicht mehr daran angehängt.",
                "Fixed: when a long message ends in \"(3/3)\" and the parts before it are missing, the person's next message is no longer attached to it.",
                "Corrigé : quand un long message se termine par « (3/3) » et que les parties précédentes manquent, le message suivant de la personne n'y est plus rattaché.",
                "修正：長いメッセージが「(3/3)」で終わり、その前の部分がない場合に、同じ人の次のメッセージがつなげられることがなくなりました。"),
            new Change(
                "Behoben: Schließt du ein Flüstergespräch über das Menü, bleibt dein angefangener Text zuverlässig für das nächste Gespräch mit dieser Person erhalten.",
                "Fixed: when you close a whisper conversation from the menu, your unfinished text is now reliably kept for the next conversation with that person.",
                "Corrigé : si vous fermez une conversation privée depuis le menu, votre texte commencé est désormais conservé de façon fiable pour la prochaine conversation avec cette personne.",
                "修正：メニューからTellの会話を閉じたとき、書きかけの文章がその人との次の会話に確実に引き継がれるようになりました。")),
        new("0.5.25.1", new DateOnly(2026, 12, 30),
            new Change(
                "Das Schreibfenster hat jetzt immer den gewählten Stil. Bei \"Wie im Spiel\" sieht es aus wie ein Fenster des Spiels, bisher blieb es dort blau. Der Schalter \"Schreibfenster kompakt\" ist damit überflüssig und weg.",
                "The writing window now always has the chosen style. With \"Like the game\" it looks like one of the game's windows; until now it stayed blue. The \"Compact writing window\" switch is no longer needed and gone.",
                "La fenêtre d'écriture a désormais toujours le style choisi. Avec « Comme le jeu », elle ressemble à une fenêtre du jeu ; elle restait bleue jusqu'ici. L'option « Fenêtre d'écriture compacte », devenue inutile, a disparu.",
                "作成ウィンドウが、選んだスタイルで常に表示されるようになりました。「ゲーム風」ではゲームのウィンドウと同じ見た目になります（これまでは青いままでした）。不要になった「作成ウィンドウをコンパクトに」は削除しました。")),
        new("0.5.25.0", new DateOnly(2026, 12, 30),
            new Change(
                "Neu: Unter \"Allgemein\" wählst du jetzt aus, von welchem deiner Charaktere du die Einstellungen übernehmen möchtest. Bisher ließen sie sich nur auf alle anderen übertragen.",
                "New: on the \"General\" page you now choose which of your characters to copy the settings from. Until now you could only apply them to all others.",
                "Nouveau : à la page « Général », vous choisissez désormais de quel personnage reprendre les réglages. Jusqu'ici, on ne pouvait que les appliquer à tous les autres.",
                "新機能：「一般」のページで、どのキャラクターから設定をコピーするかを選べるようになりました。これまでは他の全キャラクターに適用することしかできませんでした。"),
            new Change(
                "Damit dort Namen stehen, merkt sich das Plugin ab jetzt Name und Welt deiner Charaktere. Jeder erscheint, sobald du dich einmal mit ihm eingeloggt hast.",
                "To show names there, the plugin now remembers the name and world of your characters. Each appears once you have logged in with it.",
                "Pour y afficher des noms, le plugin retient désormais le nom et le monde de vos personnages. Chacun apparaît dès que vous vous êtes connecté avec lui.",
                "名前を表示するため、キャラクターの名前とワールドを記憶するようになりました。一度ログインしたキャラクターから順に表示されます。")),
        new("0.5.24.4", new DateOnly(2026, 12, 30),
            new Change(
                "Behoben: Stellt man bei verborgenen Namen die Sprache um, wechseln auch die Decknamen von Leuten, die schon im Chat stehen. Bisher standen \"Person\" und \"Personne\" gemischt da.",
                "Fixed: when you change the language while names are hidden, the stand-in names of people already in the chat change too. Until now \"Person\" and \"Personne\" were mixed.",
                "Corrigé : si vous changez de langue quand les noms sont masqués, les noms de remplacement des personnes déjà présentes dans le chat changent aussi. « Person » et « Personne » étaient mélangés.",
                "修正：名前を隠しているときに言語を変更すると、すでにチャットにいる人の仮の名前も切り替わるようになりました。これまでは「Person」と「人物」が混在していました。"),
            new Change(
                "Behoben: Wählt man im Messenger eine Aktion wie \"Untersuchen\", während noch eine lange Nachricht verschickt wird, steht der Hinweis dazu jetzt im Messenger und nicht mehr im Chatfenster.",
                "Fixed: when you choose an action such as \"Examine\" in the messenger while a long message is still being sent, the notice now appears in the messenger instead of the chat window.",
                "Corrigé : si vous choisissez une action comme « Examiner » dans la messagerie pendant l'envoi d'un long message, l'avis s'affiche désormais dans la messagerie et non plus dans la fenêtre de chat.",
                "修正：長いメッセージの送信中にメッセンジャーで「調べる」などを選んだとき、お知らせがチャットウィンドウではなくメッセンジャーに表示されるようになりました。")),
        new("0.5.24.3", new DateOnly(2026, 12, 23),
            new Change(
                "\"Namen verbergen\" verbirgt jetzt auch deinen eigenen Namen, als Absender und im Text. Du bist immer \"Person A\", alle anderen heißen \"Person B\", \"Person C\" und so weiter.",
                "\"Hide names\" now hides your own name too, as the sender and in the text. You are always \"Person A\", everyone else becomes \"Person B\", \"Person C\" and so on.",
                "« Masquer les noms » masque désormais aussi votre propre nom, comme expéditeur et dans le texte. Vous êtes toujours « Personne A », les autres deviennent « Personne B », « Personne C », etc.",
                "「名前を隠す」で、自分の名前も発言者名と本文の両方で隠れるようになりました。自分は常に「人物 A」、他の人は「人物 B」「人物 C」…と表示されます。")),
        new("0.5.24.2", new DateOnly(2026, 12, 23),
            new Change(
                "Neu: In den Neulings-Chat und das PvP-Team kann man jetzt auch über die Kanalwahl und eigene Tabs schreiben. Bisher ging das nur mit dem Befehl.",
                "New: you can now write to the Novice Network and your PvP team from the channel menu and your own tabs. Until now that needed the command.",
                "Nouveau : le réseau des novices et l'équipe JcJ se choisissent aussi dans le menu des canaux et dans vos onglets. Il fallait jusqu'ici la commande.",
                "新機能：ビギナーチャンネルとPvPチームにも、チャンネル選択や自分のタブから発言できます。これまではコマンドが必要でした。"),
            new Change(
                "Übersetzbare Begriffe findet man auch ohne Apostroph, Akzent und Bindestrich, etwa \"uldah\". Gibt es ein Wort in mehreren Kategorien, stehen alle zur Wahl, und im Deutschen sind die übrigen Begleiter dabei.",
                "Auto-translate phrases are also found without apostrophes, accents and hyphens, such as \"uldah\". A word that exists in several categories is now listed for each of them.",
                "Les expressions traduites se trouvent aussi sans apostrophe, accent ni trait d'union, par exemple « uldah ». Un mot présent dans plusieurs catégories est désormais proposé pour chacune.",
                "定型文は、アポストロフィやアクセント記号、ハイフンなしでも見つかります（例：「uldah」）。複数のカテゴリにある言葉は、それぞれ選べるようになりました。"),
            new Change(
                "Behoben: Verborgene Namen waren an drei Stellen noch lesbar: im zurückgegebenen Rest eines abgebrochenen langen Flüsterns, neben der Eingabe, wenn der Kanal des Spiels auf Flüstern steht, und bei Vor- oder Nachnamen, die mehrere Personen teilen.",
                "Fixed: hidden names could still be read in three places: in the returned rest of a cancelled long tell, next to the input while the game's channel is set to a tell, and for first or last names shared by several people.",
                "Corrigé : les noms masqués restaient lisibles à trois endroits : dans le reste d'un long message privé annulé, à côté de la saisie quand le canal du jeu est un message privé, et pour les prénoms ou noms portés par plusieurs personnes.",
                "修正：隠した名前が3か所で読めてしまう問題。中止した長いTellの残り、ゲームのチャンネルがTellのときの入力欄の横、複数の人に共通する名や姓。"),
            new Change(
                "Behoben: Webadressen in Sternchen oder Anführungszeichen führten ins Leere, und bei Adressen mit Klammern fehlte die letzte.",
                "Fixed: web addresses inside asterisks or quotation marks led nowhere, and addresses with brackets lost the last one.",
                "Corrigé : les adresses web entre astérisques ou guillemets ne menaient nulle part, et celles avec parenthèses perdaient la dernière.",
                "修正：アスタリスクや引用符で囲まれたURLが正しく開かない問題と、括弧を含むURLの最後の括弧が欠ける問題。"),
            new Change(
                "Behoben: Eine neue Fehlermeldung ließ die Eingabe kurz springen, und der Snooper zeigt Spiel-Emotes auch dann, wenn das Spiel keinen Absender nennt.",
                "Fixed: a new error message made the input jump for a moment, and the snooper also shows game emotes when the game names no sender.",
                "Corrigé : un nouveau message d'erreur faisait sauter la saisie un instant, et l'espion affiche aussi les emotes du jeu sans expéditeur.",
                "修正：エラーメッセージが出た瞬間に入力欄が動く問題。また、送信者のないゲーム内エモートもスヌーパーに表示されます。"),
            new Change(
                "Die deutschen Kanalnamen heißen jetzt wie im Spiel: Neulings-Chat und Welten-Kontaktkreis.",
                "The German channel names now match the game.",
                "Les noms allemands des canaux correspondent maintenant à ceux du jeu.",
                "ドイツ語のチャンネル名をゲームの表記に合わせました。")),
        new("0.5.24.1", new DateOnly(2026, 12, 23),
            new Change(
                "Entfernt: die Szene, also das Merken von Mitspielern und das Ausblenden aller anderen. Für volle Orte gibt es die Chat-Reichweite, für einzelne Personen den Snooper.",
                "Removed: scenes, that is marking partners and hiding everyone else. For crowded places there is the chat range, for single people the snooper.",
                "Supprimé : les scènes, c'est-à-dire marquer ses partenaires et masquer tous les autres. Pour les lieux bondés, il y a la portée du chat ; pour une personne précise, le Snooper.",
                "削除：シーン機能（相手を登録して他の人を隠す機能）。混雑した場所にはチャットの範囲、特定の人にはSnooperをご利用ください。"),
            new Change(
                "Behoben: Im Messenger landete ein Link aus dem Spiel, etwa ein Gegenstand über „Verlinken“, im Chat statt im Gespräch, in dem man gerade schrieb.",
                "Fixed: with the messenger, a link from the game, such as an item, ended up in the chat instead of the conversation you were writing in.",
                "Corrigé : avec la messagerie, un lien venant du jeu, par exemple un objet, arrivait dans le chat au lieu de la conversation en cours.",
                "修正：メッセンジャー使用時、ゲームからのリンク（アイテムなど）が書いている会話ではなくチャットに入る問題。"),
            new Change(
                "Behoben: Pfeil hoch zeigte bei Geflüstertem auch den Befehl mit dem vollen Namen, selbst bei verborgenen Namen. Jetzt kommt nur der Text zurück, und jedes Gespräch hat seinen eigenen Verlauf.",
                "Fixed: in tells, the up arrow also brought back the command with the full name, even with names hidden. Now only the text returns, and every conversation has its own history.",
                "Corrigé : dans les messages privés, la flèche haut rappelait aussi la commande avec le nom complet, même noms masqués. Seul le texte revient désormais, et chaque conversation a son propre historique.",
                "修正：Tellで上矢印を押すと、名前を隠していてもフルネーム入りのコマンドが表示される問題。本文だけが戻り、履歴は会話ごとに分かれます。"),
            new Change(
                "Behoben: Fehlermeldungen des Spiels sahen im Messenger aus, als hätte die Person sie geschrieben.",
                "Fixed: in the messenger, error messages from the game looked as if the other person had written them.",
                "Corrigé : dans la messagerie, les messages d'erreur du jeu semblaient écrits par l'autre personne.",
                "修正：メッセンジャーで、ゲームのエラーメッセージが相手の発言のように見える問題。"),
            new Change(
                "Behoben: Das Menü zu einer Nachricht wurde mit dem Abstand zwischen Nachrichten immer höher. Im Stil „Wie im Spiel“ klebten die Einträge aneinander.",
                "Fixed: the menu of a message grew with the space between messages. In the game look its entries stuck together.",
                "Corrigé : le menu d'un message grandissait avec l'espace entre les messages. Dans l'apparence du jeu, ses entrées étaient collées.",
                "修正：メッセージのメニューが、メッセージの間隔に合わせて縦に伸びる問題。ゲーム風の外観で項目が詰まる問題。"),
            new Change(
                "Behoben: In einem sehr kleinen Messenger-Fenster verdeckten langer Text und Fehlermeldungen den Verlauf und die Eingabe.",
                "Fixed: in a very small messenger window, long text and error messages covered the history and the input.",
                "Corrigé : dans une très petite fenêtre de messagerie, un long texte et les erreurs masquaient l'historique et la saisie.",
                "修正：とても小さいメッセンジャーのウィンドウで、長文やエラーが履歴と入力欄を隠す問題。"),
            new Change(
                "Behoben: Angefangener Text tauchte nicht wieder auf, wenn die Welt der Person erst nach dem Schließen des Gesprächs bekannt wurde.",
                "Fixed: unfinished text did not come back if the person's world only became known after the conversation was closed.",
                "Corrigé : un texte commencé ne revenait pas si le monde de la personne n'était connu qu'après la fermeture de la conversation.",
                "修正：会話を閉じた後に相手のワールドが判明した場合、書きかけの文章が戻らない問題。")),
        new("0.5.24.0", new DateOnly(2026, 12, 23),
            new Change(
                "Neu: Messenger. Jede Person, mit der du flüsterst, bekommt ein eigenes Fenster mit Verlauf und Antwortzeile; im Chatfenster steht Geflüstertes dann nicht mehr. Einschalten unter Einstellungen, Messenger.",
                "New: messenger. Everyone you exchange tells with gets a window of their own with history and a reply line; tells then no longer show in the chat window. Turn it on in the settings under Messenger.",
                "Nouveau : messagerie. Chaque personne avec qui vous échangez des messages privés a sa propre fenêtre, avec historique et ligne de réponse ; ils n'apparaissent alors plus dans la fenêtre de chat. À activer dans les réglages, page Messagerie.",
                "新機能：メッセンジャー。Tellの相手ごとに、履歴と返信欄のある専用ウィンドウが開き、Tellはチャットウィンドウに表示されなくなります。設定の「メッセンジャー」でオンにできます。"),
            new Change(
                "Neu: Ein Knopf in der Tab-Leiste zeigt mit dem Messenger alle Gespräche und wie viel ungelesen ist. Im Kampf und in Inhalten klappt kein Fenster von selbst auf, das lässt sich abschalten.",
                "New: with the messenger, a button in the tab bar lists all conversations and how much is unread. No window pops up in combat or duties, which you can turn off.",
                "Nouveau : avec la messagerie, un bouton de la barre d'onglets affiche toutes les conversations et le nombre de messages non lus. Aucune fenêtre ne s'ouvre d'elle-même en combat ni en mission ; c'est désactivable.",
                "新機能：メッセンジャー使用時は、タブバーのボタンですべての会話と未読数を確認できます。戦闘中とコンテンツ中はウィンドウが自動で開きません（変更可能）。"),
            new Change(
                "Neu: Im Spiel-Look sehen die Fenster des Messengers aus wie die Fenster des Spiels.",
                "New: with the game look, messenger windows look like the game's own windows.",
                "Nouveau : avec le style du jeu, les fenêtres de la messagerie ressemblent à celles du jeu.",
                "新機能：ゲーム風スタイルでは、メッセンジャーのウィンドウもゲームのウィンドウのような見た目になります。"),
            new Change(
                "Behoben: Beim Flüstern langer Texte stand in der Vorschau über der Eingabe der volle Name der Person, auch bei verborgenen Namen.",
                "Fixed: when writing a long tell, the preview above the input showed the person's full name, even with names hidden.",
                "Corrigé : lors d'un long message privé, l'aperçu au-dessus de la saisie montrait le nom complet de la personne, même avec les noms masqués.",
                "修正：長いTellを書くとき、名前を隠していても入力欄の上のプレビューに相手のフルネームが表示されていました。")),
        new("0.5.23.1", new DateOnly(2026, 12, 23),
            new Change(
                "Behoben: Bei verborgenen Namen blieb der Genitiv lesbar („Arias Hut“), ebenso Namen direkt neben japanischer Schrift.",
                "Fixed: with names hidden, German genitives (\"Arias Hut\") and names right next to Japanese text stayed readable.",
                "Corrigé : avec les noms masqués, le génitif allemand (« Arias Hut ») et les noms collés à du texte japonais restaient lisibles.",
                "修正：名前を隠していても、日本語に直接続く名前（「Ariaさん」など）やドイツ語の所有格が読めてしまう問題を直しました。"),
            new Change(
                "Behoben: Dein Name wird auch erkannt, wenn japanische Schrift direkt daran anschließt („Ariaさん“). Hervorhebung und Ton fehlten dort, und mit Chat-Reichweite verschwand die Nachricht.",
                "Fixed: your name is now also recognised right next to Japanese text (\"Ariaさん\"). The highlight and sound were missing there, and with a chat range set the message disappeared.",
                "Corrigé : votre nom est maintenant reconnu même collé à du texte japonais (« Ariaさん »). La mise en évidence et le son manquaient, et avec une portée du chat le message disparaissait.",
                "修正：「Ariaさん」のように日本語が直接続く場合も、自分の名前が認識されるようになりました。これまではハイライトと通知音がなく、チャットの範囲を設定しているとメッセージが消えていました。"),
            new Change(
                "Behoben: Wer auf einer anderen Welt genauso heißt wie du, gilt nicht mehr als du selbst.",
                "Fixed: someone from another world with the same name as you is no longer treated as you.",
                "Corrigé : une personne d'un autre Monde portant le même nom que vous n'est plus prise pour vous.",
                "修正：他のワールドの同名キャラクターが自分として扱われないようになりました。"),
            new Change(
                "Behoben: Lange Echo-Zeilen von Makros und Plugins wachsen nicht mehr zu einer Nachricht zusammen.",
                "Fixed: long echo lines from macros and plugins no longer merge into one message.",
                "Corrigé : les longues lignes d'écho des macros et des plugins ne fusionnent plus en un seul message.",
                "修正：マクロやプラグインの長いエコーが、一つのメッセージにまとめられないようになりました。"),
            new Change(
                "Behoben: Der Kreis der Chat-Reichweite sitzt auch dann richtig, wenn das Spiel im Fenster läuft und Dalamud-Fenster es verlassen dürfen.",
                "Fixed: the chat range circle is now in the right place when the game runs in a window and Dalamud windows may leave it.",
                "Corrigé : le cercle de portée du chat est bien placé quand le jeu est en mode fenêtré et que les fenêtres de Dalamud peuvent en sortir.",
                "修正：ゲームをウィンドウモードで動かし、Dalamudのウィンドウをゲームの外に出せる設定でも、チャット範囲の円が正しい位置に表示されます。"),
            new Change(
                "Behoben: Kopierte Spiel-Emotes enthalten den Namen so, wie er im Chat steht, ohne angeklebte Welt.",
                "Fixed: copied game emotes now contain the name as shown in the chat, without the world glued to it.",
                "Corrigé : les emotes du jeu copiées contiennent le nom tel qu'affiché dans le chat, sans le Monde collé derrière.",
                "修正：ゲーム内エモートをコピーすると、名前にワールド名がくっつかず、チャットの表示どおりになります。"),
            new Change(
                "Behoben: Ziehst du am Regler „Nachrichten im Speicher“, gehen dabei keine älteren Nachrichten mehr verloren; er gilt erst beim Loslassen.",
                "Fixed: dragging the message history slider no longer discards older messages; it only applies when you let go.",
                "Corrigé : déplacer le curseur de l'historique ne supprime plus d'anciens messages ; il ne s'applique qu'au relâchement.",
                "修正：メッセージ保存数のスライダーを動かしている間に、古いメッセージが消えないようになりました。離したときに初めて適用されます。"),
            new Change(
                "Behoben: Webadressen direkt neben japanischer Schrift sind anklickbar, und Verlaufsdateien tragen in jeder Sprache das richtige Datum.",
                "Fixed: web addresses right next to Japanese text are clickable, and history files carry the correct date in every language.",
                "Corrigé : les adresses web collées à du texte japonais sont cliquables, et les fichiers d'historique portent la bonne date dans toutes les langues.",
                "修正：日本語に直接続くURLもクリックできるようになり、履歴ファイルの日付がどの言語の環境でも正しくなりました。")),
        new("0.5.23.0", new DateOnly(2026, 12, 23),
            new Change(
                "Die Pfeile um übersetzte Begriffe sind jetzt farbig wie im Spiel: links grün, rechts rot. Das gilt im Chat, in der Eingabezeile und im Schreibfenster.",
                "The arrows around auto-translated phrases are now coloured like in the game: green on the left, red on the right. This applies to the chat, the input line and the writing window.",
                "Les flèches autour des termes traduits sont maintenant colorées comme dans le jeu : verte à gauche, rouge à droite. Cela vaut pour le chat, la ligne de saisie et la fenêtre d'écriture.",
                "定型文の前後の矢印が、ゲームと同じく左は緑、右は赤で表示されます。チャット、入力欄、執筆ウィンドウのすべてで有効です。"),
            new Change(
                "Chat-Tabs: Unter „Sonstiges“ steht jetzt jede Art von Meldung einzeln, etwa Verkäufe der Gehilfen, Gruppensuche, Zielmarkierungen, Wecker und Orchestrion. Deine Tabs zeigen dasselbe wie vorher.",
                "Chat tabs: \"Other\" now lists every kind of message separately, such as retainer sales, party finder, target signs, alarms and orchestrion. Your tabs show the same as before.",
                "Onglets : « Divers » présente maintenant chaque type de message séparément, comme les ventes des servants, la recherche d'équipe, les marqueurs de cible, les alarmes et l'orchestrion. Vos onglets affichent la même chose qu'avant.",
                "チャットタブ：「その他」で、リテイナーの販売、パーティ募集、ターゲットマーカー、アラーム、オーケストリオンなど、メッセージの種類を個別に選べます。タブの表示内容はこれまでと同じです。"),
            new Change(
                "Farben: Jeder Kanal und jede Meldung hat jetzt eine eigene, auch Allianz, PvP-Team, Neulingenhilfe, Spiel-Emotes und jeder einzelne Kontaktkreis. Fehler, Beute, Erfahrung, Handwerk, NPCs, Würfeln und FC-Mitteilungen sind nicht mehr grau. Farben, die du schon gewählt hast, bleiben.",
                "Colours: every channel and every message now has its own, including alliance, PvP team, Novice Network, game emotes and each single linkshell. Errors, loot, experience, crafting, NPCs, dice rolls and FC notices are no longer grey. Colours you have already chosen stay.",
                "Couleurs : chaque canal et chaque message a maintenant la sienne, y compris l'alliance, l'équipe JcJ, le réseau des novices, les emotes du jeu et chaque linkshell. Les erreurs, le butin, l'expérience, l'artisanat, les PNJ, les dés et les annonces de CL ne sont plus gris. Les couleurs déjà choisies restent.",
                "色：アライアンス、PvPチーム、ビギナーチャンネル、ゲーム内エモート、各リンクシェルを含む、すべてのチャンネルとメッセージに専用の色を設定できます。エラー、戦利品、経験値、製作、NPC、ダイス、FCのお知らせは灰色ではなくなりました。設定済みの色はそのままです。"),
            new Change(
                "Wiederholte Nachrichten stehen wieder als eigene Zeilen da, ohne Zähler (×3).",
                "Repeated messages appear as separate lines again, without a counter (×3).",
                "Les messages répétés apparaissent de nouveau sur des lignes séparées, sans compteur (×3).",
                "同じメッセージは、回数（×3）でまとめず、再び1行ずつ表示されます。"),
            new Change(
                "Das Einstellungsfenster hat jetzt eine feste Größe.",
                "The settings window now has a fixed size.",
                "La fenêtre des paramètres a maintenant une taille fixe.",
                "設定ウィンドウの大きさが固定になりました。")),
        new("0.5.22.0", new DateOnly(2026, 12, 23),
            new Change(
                "Die Einstellungen sind komplett neu: elf übersichtliche Seiten in drei Gruppen, mit Karten, Schaltern und weichen Übergängen. Alles Bisherige ist noch da und so eingestellt wie zuvor. Wer in Dalamud Bewegungen reduziert hat, sieht sie ohne Animationen.",
                "The settings are completely new: eleven clear pages in three groups, with cards, switches and smooth transitions. Everything is still there and set as before. If you have reduced motion in Dalamud, there are no animations.",
                "Les paramètres sont entièrement nouveaux : onze pages claires en trois groupes, avec des cartes, des interrupteurs et des transitions douces. Tout est toujours là, réglé comme avant. Si vous avez réduit les animations dans Dalamud, tout reste immobile.",
                "設定画面を一新しました。3つのグループに分かれた11のページに、カード、スイッチ、なめらかな動きを取り入れました。これまでの項目はすべて残っており、設定もそのままです。Dalamudで動きを減らしている場合、アニメーションは表示されません。"),
            new Change(
                "Neu: Die Suche oben links findet jede Einstellung, und man kann sie gleich in den Treffern ändern.",
                "New: the search at the top left finds every setting, and you can change it right in the results.",
                "Nouveau : la recherche en haut à gauche trouve chaque réglage, modifiable directement dans les résultats.",
                "新機能：左上の検索ですべての設定が見つかり、検索結果でそのまま変更できます。"),
            new Change(
                "Neu: Bei Stil, Farben und Nachrichten zeigt eine Vorschau sofort, wie der Chat damit aussieht. Jede Schrift steht in der Auswahl in ihrer eigenen Form, und die Chat-Reichweite ist als Bild zu sehen.",
                "New: for style, colours and messages, a preview shows right away how the chat will look. Each font is shown in its own shape, and the chat range appears as a picture.",
                "Nouveau : pour le style, les couleurs et les messages, un aperçu montre aussitôt l'aspect du chat. Chaque police s'affiche dans sa propre forme et la portée du chat est illustrée.",
                "新機能：スタイル、色、メッセージのページでは、チャットの見た目をプレビューですぐ確認できます。フォントはそれぞれの書体で表示され、チャットの範囲は図で示されます。"),
            new Change(
                "Chat-Tabs lassen sich in den Einstellungen mit der Maus verschieben.",
                "Chat tabs can be reordered in the settings by dragging them.",
                "Les onglets du chat se réorganisent à la souris dans les paramètres.",
                "設定でチャットタブをドラッグして並べ替えられます。")),

        new("0.5.21.1", new DateOnly(2026, 12, 23),
            new Change(
                "Neu: Die Schrift im Chat lässt sich wählen. Zu Noto Sans kommen Atkinson Hyperlegible, Open Sans, Fira Sans, das schmale Roboto Condensed und Gelasio mit Serifen wie im Buch. Alle liegen bei und sind in jeder Größe scharf.",
                "New: you can choose the chat font. Besides Noto Sans there are Atkinson Hyperlegible, Open Sans, Fira Sans, the narrow Roboto Condensed and Gelasio with serifs like in a book. All are included and sharp at every size.",
                "Nouveau : vous pouvez choisir la police du chat. En plus de Noto Sans : Atkinson Hyperlegible, Open Sans, Fira Sans, l'étroite Roboto Condensed et Gelasio, avec empattements comme dans un livre. Toutes sont incluses et nettes à toutes les tailles.",
                "新機能：チャットのフォントを選べるようになりました。Noto Sansに加えて、Atkinson Hyperlegible、Open Sans、Fira Sans、幅の狭いRoboto Condensed、本のようなセリフ体のGelasioがあります。すべて同梱され、どの文字サイズでも鮮明です。")),

        new("0.5.19.1", new DateOnly(2026, 12, 23),
            new Change(
                "Behoben: In der Liste der installierten Plugins fehlte das Logo.",
                "Fixed: the logo was missing in the list of installed plugins.",
                "Corrigé : le logo manquait dans la liste des plugins installés.",
                "修正：インストール済みプラグインの一覧にロゴが表示されませんでした。")),

        new("0.5.19.0", new DateOnly(2026, 12, 23),
            new Change(
                "Das Übersetzungswörterbuch bedient sich jetzt wie im Spiel: Ein Wort schreiben und Tab drücken öffnet die Liste, die Pfeiltasten wählen, Enter fügt ein und Escape schließt. Bisher wurde mit Enter gleich die ganze Nachricht gesendet. Weitertippen grenzt die Liste ein.",
                "The auto-translate dictionary now works like in the game: type a word and press Tab to open the list, choose with the arrow keys, insert with Enter and close with Escape. Until now, Enter sent the whole message right away. Typing on narrows the list down.",
                "Le dictionnaire de traduction automatique s'utilise maintenant comme dans le jeu : écrivez un mot et appuyez sur Tab pour ouvrir la liste, choisissez avec les flèches, insérez avec Entrée et fermez avec Échap. Jusqu'ici, Entrée envoyait tout le message. Continuer à écrire affine la liste.",
                "定型文辞書の操作がゲームと同じになりました。単語を入力してTabを押すとリストが開き、矢印キーで選択、Enterで入力、Escで閉じます。これまではEnterでメッセージ全体が送信されていました。続けて入力するとリストが絞り込まれます。"),
            new Change(
                "Neu: Tab ohne angefangenes Wort zeigt alle Kategorien des Wörterbuchs zum Blättern, auch mit Maus und Mausrad.",
                "New: Tab without a word shows all categories of the dictionary to browse, also with the mouse and its wheel.",
                "Nouveau : Tab sans mot commencé affiche toutes les catégories du dictionnaire à parcourir, aussi avec la souris et sa molette.",
                "新機能：何も入力せずにTabを押すと、辞書の全カテゴリを一覧できます。マウスやホイールでも操作できます。")),

        new("0.5.18.3", new DateOnly(2026, 12, 22),
            new Change(
                "Der Spiel-Look ist keine Beta mehr.",
                "The game look is no longer a beta.",
                "L'apparence du jeu n'est plus en bêta.",
                "ゲーム風の見た目はベータ版ではなくなりました。")),

        new("0.5.18.2", new DateOnly(2026, 12, 22),
            new Change(
                "Lange Nachrichten: Zwischen den Teilen liegen jetzt 2 Sekunden statt einer halben. Teile konnten im eigenen Chat stehen und bei anderen trotzdem fehlen, vermutlich weil das Spiel zu schnell Gesendetes verwirft. Unter Allgemein lässt sich die Pause von 1 bis 3 Sekunden einstellen.",
                "Long messages: the parts are now 2 seconds apart instead of half a second. Parts could show up in your own chat and still be missing for others, probably because the game drops what is sent too quickly. Under General you can set the pause from 1 to 3 seconds.",
                "Longs messages : les parties sont maintenant espacées de 2 secondes au lieu d'une demi-seconde. Des parties pouvaient s'afficher dans votre chat et manquer chez les autres, sans doute parce que le jeu rejette ce qui est envoyé trop vite. La pause se règle de 1 à 3 secondes dans Général.",
                "長いメッセージ：送信の間隔を0.5秒から2秒に延ばしました。自分のチャットには表示されても相手に届かないことがあり、速すぎる送信をゲームが破棄していたためと考えられます。間隔は一般設定で1〜3秒に変更できます。"),
            new Change(
                "Behoben: Texte, die fast nur aus Zeichen wie +, » oder … bestehen, ließen sich nicht mehr senden. Englische Sätze auf „no.“, „mind.“ oder „I.“ gelten wieder als Satzende. Japanische Teile beginnen nicht mehr mit einem Schlusszeichen, und Rede in 「」 bleibt möglichst zusammen.",
                "Fixed: texts made up almost only of signs like +, » or … could no longer be sent. English sentences ending in \"no.\", \"mind.\" or \"I.\" count as the end of a sentence again. Japanese parts no longer begin with a closing mark, and speech in 「」 stays together where possible.",
                "Corrigé : les textes composés presque uniquement de signes comme +, » ou … ne pouvaient plus être envoyés. Les phrases anglaises finissant par « no. », « mind. » ou « I. » comptent de nouveau comme fin de phrase. Les parties en japonais ne commencent plus par un signe fermant, et les répliques entre 「」 restent si possible entières.",
                "修正：+、»、…などの記号ばかりの文章が送信できなくなっていた問題。英語の「no.」「mind.」「I.」で終わる文を再び文末として扱います。日本語の分割部分が閉じ括弧や句点で始まることがなくなり、「」内のセリフはできるだけ分割しません。")),

        new("0.5.18.1", new DateOnly(2026, 12, 22),
            new Change(
                "Der Splitter ist neu. Er berechnet die Aufteilung langer Nachrichten als Ganzes und wählt unter allen Möglichkeiten die beste: so wenige Teile wie möglich, jeder Schnitt am Satzende oder an der Grenze zwischen *Handlung* und Rede, sonst nach einem Komma, möglichst ohne einzelnes Wort als Rest. Abkürzungen wie „Dr.“ oder „z. B.“ und Ordnungszahlen gelten nicht als Satzende; Handlungen, Rede, übersetzte Begriffe, Platzhalter wie <t>, Emojis und Webadressen bleiben ganz. So liest sich jeder Teil auch ohne Plugin, und mit RP Companion wird es wieder ein Block.",
                "The splitter is new. It plans the split of a long message as a whole and picks the best of all options: as few parts as possible, each cut at the end of a sentence or between an *action* and speech, otherwise after a comma, and avoids leaving a lone word over. Abbreviations like \"Dr.\" or \"e.g.\" and ordinal numbers don't count as the end of a sentence; actions, speech, auto-translate phrases, placeholders like <t>, emojis and web addresses stay whole. Every part reads well without the plugin, and with RP Companion it becomes one block again.",
                "Le découpage est nouveau. Il planifie la découpe d'un long message dans son ensemble et choisit la meilleure possibilité : le moins de parties possible, chaque coupure en fin de phrase ou entre une *action* et une réplique, sinon après une virgule, en évitant un mot isolé à la fin. Les abréviations comme « M. » ou « p. ex. » et les nombres ordinaux ne comptent pas comme fin de phrase ; actions, répliques, expressions traduites, balises comme <t>, emojis et adresses web restent entiers. Chaque partie se lit bien sans le plugin, et avec RP Companion tout redevient un seul bloc.",
                "分割の仕組みを一新しました。長いメッセージの分け方を全体で計算し、最適なものを選びます。分割数はできるだけ少なく、区切りは文末か*行動*とセリフの境目、なければ読点の後にし、最後に一語だけ残ることもできるだけ避けます。「Dr.」などの略語は文末とみなしません。行動、セリフ、定型文、<t>などのプレースホルダー、絵文字、URLは分割しません。プラグインがなくても各部分が読みやすく、RP Companionでは再びひとつのまとまりになります。"),
            new Change(
                "Neu unter Allgemein: Fortsetzung kennzeichnen. Auf Wunsch endet jeder Teil außer dem letzten mit …, → oder », oder alle Teile werden nummeriert (1/3). Wer das Plugin nicht hat, sieht so, dass noch etwas kommt. RP Companion entfernt die Zeichen beim Zusammensetzen und setzt auch Teile zusammen, die andere von Hand nummeriert haben.",
                "New under General: mark the continuation. If you like, every part but the last ends with …, → or », or all parts are numbered (1/3). Players without the plugin can tell that more is coming. RP Companion removes the marks when it puts the parts together, and it also joins parts that others numbered by hand.",
                "Nouveau dans Général : signaler la suite. Si vous le souhaitez, chaque partie sauf la dernière se termine par …, → ou », ou toutes les parties sont numérotées (1/3). Les joueurs sans le plugin voient ainsi qu'une suite arrive. RP Companion retire ces signes en réunissant les parties et réunit aussi celles que d'autres ont numérotées à la main.",
                "一般設定に新機能：続きの表示。最後以外の各部分の末尾に…、→、»を付けるか、すべての部分に番号(1/3)を付けられます。プラグインを使っていない人にも続きがあることが分かります。RP Companionはまとめる際に記号を取り除き、他の人が手で番号を付けたメッセージもまとめます。"),
            new Change(
                "Im Schreibfenster zeigt ein goldener Strich, wo eine lange Nachricht geteilt wird.",
                "In the writing window, a golden line shows where a long message will be split.",
                "Dans la fenêtre d'écriture, un trait doré montre où un long message sera découpé.",
                "作成ウィンドウでは、長いメッセージが分割される位置に金色の線が表示されます。")),

        new("0.5.18.0", new DateOnly(2026, 12, 22),
            new Change(
                "Neu: die Chat-Reichweite. Auf Wunsch zeigen Sagen, Rufen, Schreien und Emotes nur noch, was im Umkreis gesagt wird, einstellbar von 2 bis 50 Yalm. Beim Einstellen zeigt ein Kreis um deinen Charakter, wie weit das reicht. Eigenes, Personen deiner Szene und alles mit deinem Namen bleiben sichtbar. Zu finden im Allgemeinen und im Menü eines Tabs.",
                "New: chat range. If you like, say, yell, shout and emotes only show what is said nearby, adjustable from 2 to 50 yalms. While you adjust it, a circle around your character shows how far that reaches. Your own messages, people in your scene and anything with your name stay visible. Find it under General and in a tab's menu.",
                "Nouveau : la portée du chat. Si vous le souhaitez, Dire, Crier, Hurler et les emotes n'affichent que ce qui est dit à proximité, réglable de 2 à 50 yalms. Pendant le réglage, un cercle autour de votre personnage montre jusqu'où cela va. Vos propres messages, les personnes de votre scène et tout ce qui contient votre nom restent visibles. Dans Général et dans le menu d'un onglet.",
                "新機能：チャットの範囲。Say・Yell・Shout・エモートで、近くの発言だけを表示できます（2〜50m）。調整中はキャラクターの周りに範囲が円で表示されます。自分の発言、シーンのメンバー、自分の名前を含む発言は常に表示されます。一般設定とタブのメニューから設定できます。"),
            new Change(
                "Behoben: Der Rest einer abgelehnten Nachricht ging verloren, wenn man schon wieder im leeren Eingabefeld stand. Escape verlässt die Eingabezeile jetzt, ohne den Entwurf zu löschen. Übersetzte Begriffe bleiben auch dann ganz, wenn der Cursor darin steht oder man mit Strg+Z etwas zurücknimmt.",
                "Fixed: the rest of a rejected message was lost if you were already back in the empty input field. Escape now leaves the input line without deleting your draft. Auto-translate phrases stay intact even when the cursor is inside one or you undo something with Ctrl+Z.",
                "Corrigé : la fin d'un message refusé était perdue si vous étiez déjà revenu dans le champ de saisie vide. Échap quitte maintenant la ligne de saisie sans effacer votre brouillon. Les expressions traduites restent entières même si le curseur se trouve dedans ou si vous annulez avec Ctrl+Z.",
                "修正：送信が拒否された文章の残りが、空の入力欄に戻っていると失われる問題。Escを押しても下書きが消えなくなりました。定型文辞書の語句は、カーソルが中にあるときやCtrl+Zで元に戻したときも壊れなくなりました。")),

        new("0.5.17.0", new DateOnly(2026, 12, 22),
            new Change(
                "Neu je Tab: Abstand zwischen Nachrichten. Mehr Luft zwischen den einzelnen Beiträgen, damit sich die Emotes mehrerer Leute leichter auseinanderhalten lassen. Einstellbar unter Chat-Tabs, aufgeteilte lange Nachrichten bleiben zusammen.",
                "New per tab: space between messages. More room between posts, so that the emotes of several people are easier to tell apart. Set it under chat tabs; long messages sent in parts stay together.",
                "Nouveau par onglet : espace entre les messages. Plus d'espace entre les messages, pour mieux distinguer les emotes de plusieurs personnes. Se règle dans les onglets ; les longs messages envoyés en plusieurs parties restent groupés.",
                "タブごとの新機能：メッセージの間隔。投稿の間に余白を入れ、複数の人のエモートを見分けやすくします。チャットタブで設定でき、分割して送られた長いメッセージはひとまとまりのままです。"),
            new Change(
                "Im Spiel-Look reicht die Deckkraft jetzt von durchsichtig bis ganz schwarz. Er hat dafür einen eigenen Wert; bisherige Einstellungen sehen aus wie vorher.",
                "In the game look, the opacity now goes from see-through to completely black. It has its own value for this; existing settings look as before.",
                "Dans l'apparence du jeu, l'opacité va maintenant de transparent à entièrement noir. Elle a sa propre valeur ; les réglages existants restent inchangés.",
                "ゲーム風の見た目では、不透明度を透明から完全な黒まで設定できるようになりました。専用の値を使い、これまでの設定の見た目は変わりません。")),

        new("0.5.16.0", new DateOnly(2026, 12, 21),
            new Change(
                "Im Spiel-Look endet der dunkle Hintergrund wie im Spiel über der Eingabe. Eingabefeld und Tabs liegen frei über der Spielwelt.",
                "In the game look, the dark background now ends above the input, as in the game. The input field and the tabs sit freely over the game world.",
                "Dans l'apparence du jeu, le fond sombre s'arrête maintenant au-dessus de la saisie, comme dans le jeu. Le champ de saisie et les onglets reposent directement sur le monde du jeu.",
                "ゲーム風の見た目では、ゲームと同じく暗い背景が入力欄の上で終わるようになりました。入力欄とタブはゲーム画面の上に直接表示されます。"),
            new Change(
                "Der Spiel-Look ist in den Einstellungen als Beta gekennzeichnet, weil er noch weiter angepasst wird.",
                "The game look is marked as beta in the settings, as it is still being refined.",
                "L'apparence du jeu est indiquée comme bêta dans les réglages, car elle est encore en cours d'ajustement.",
                "ゲーム風の見た目は、まだ調整中のため設定でベータ版と表示されます。")),

        new("0.5.15.0", new DateOnly(2026, 12, 21),
            new Change(
                "Der Spiel-Look kommt dem Chat des Spiels näher: die Tab-Leiste metallisch grau mit leuchtendem Punkt am offenen Tab, runde Knöpfe gleich daneben, das Eingabefeld dunkel mit heller Oberkante und darauf der Kanalname cremeweiß mit goldenem Schein.",
                "The game look comes closer to the game's chat: a metallic grey tab bar with a glowing dot on the open tab, round buttons right beside it, a dark input field with a bright top edge and on it the channel name in cream with a golden glow.",
                "L'apparence du jeu se rapproche du chat du jeu : barre d'onglets gris métallique avec un point lumineux sur l'onglet ouvert, boutons ronds juste à côté, champ de saisie sombre au bord supérieur clair et, dessus, le nom du canal en crème avec un reflet doré.",
                "ゲーム風の見た目を、ゲームのチャットにさらに近づけました。タブバーはメタリックなグレーで、開いているタブには光る点が付き、すぐ横に丸いボタンが並びます。入力欄は上端が明るい暗色で、その上にチャンネル名がクリーム色と金色の光で表示されます。"),
            new Change(
                "Wie im Spiel steht die Bildlaufleiste im Spiel-Look links, größer gezogen wird das Fenster am Griff oben rechts. Die Nachrichten stehen ohne Zwischenraum untereinander.",
                "As in the game, the scrollbar of the game look is on the left, and the window is resized from the grip in the top right corner. Messages follow each other without extra space.",
                "Comme dans le jeu, la barre de défilement de l'apparence du jeu est à gauche et la fenêtre se redimensionne avec la poignée en haut à droite. Les messages se suivent sans espace supplémentaire.",
                "ゲームと同じく、ゲーム風の見た目ではスクロールバーが左側にあり、ウィンドウの大きさは右上のつまみで変更します。メッセージの間には余分な隙間を入れません。")),

        new("0.5.14.0", new DateOnly(2026, 12, 21),
            new Change(
                "Neu unter Darstellung: Chat und Snooper können aussehen wie der Chat des Spiels. Dunkel und durchscheinend ohne Rahmen, der Text mit dunklem Rand, die Tabs unten und der Kanal in seiner Farbe über der Eingabe.",
                "New in the display settings: the chat and the snooper can look like the game's own chat. Dark and see-through without a frame, text with a dark edge, the tabs at the bottom and the channel in its colour above the input.",
                "Nouveau dans les réglages d'affichage : le chat et l'espion peuvent ressembler au chat du jeu. Sombres et transparents, sans cadre, texte bordé de noir, onglets en bas et canal dans sa couleur au-dessus de la saisie.",
                "表示設定に新機能：チャットとスヌーパーをゲームのチャットと同じ見た目にできます。枠のない半透明の黒い背景、黒く縁取られた文字、下に並ぶタブ、入力欄の上にその色で表示されるチャンネル名です。")),

        new("0.5.13.0", new DateOnly(2026, 12, 20),
            new Change(
                "Der Chat hat eine neue Schrift, die in jeder Größe scharf bleibt. Die Schriftgröße lässt sich je Tab jetzt frei von 10 bis 48 px einstellen. Wer die Spielschrift lieber mag, schaltet sie unter Aussehen wieder ein.",
                "The chat has a new font that stays sharp at every size. The font size can now be set freely for each tab, from 10 to 48 px. If you prefer the game's font, you can switch back in the appearance settings.",
                "Le chat a une nouvelle police, nette à toutes les tailles. La taille du texte se règle maintenant librement pour chaque onglet, de 10 à 48 px. Si vous préférez la police du jeu, vous pouvez y revenir dans les réglages d'apparence.",
                "チャットのフォントを、どのサイズでも鮮明なものに変更しました。文字サイズはタブごとに10～48pxの範囲で自由に設定できます。ゲームのフォントに戻すには、外観の設定で切り替えてください。")),

        new("0.5.12.0", new DateOnly(2026, 12, 20),
            new Change(
                "Neu: das Übersetzungswörterbuch des Spiels. Ein Wort schreiben und Tab drücken, etwa \"Hallo\" oder einen Ort; jeder liest den Begriff in der Sprache seines Spiels. Tab geht zum nächsten Vorschlag, Umschalt+Tab zurück.",
                "New: the game's auto-translate dictionary. Type a word and press Tab, for example \"Hello\" or a place; everyone reads the phrase in their own game language. Tab moves to the next suggestion, Shift+Tab back.",
                "Nouveau : le dictionnaire de traduction automatique du jeu. Écrivez un mot puis Tab, par exemple « Bonjour » ou un lieu ; chacun lit l'expression dans la langue de son jeu. Tab passe à la suggestion suivante, Maj+Tab revient en arrière.",
                "新機能：ゲームの定型文辞書に対応しました。「こんにちは」や地名などを入力してTabを押すと、相手のゲームの言語で表示されます。Tabで次の候補、Shift+Tabで前の候補に移ります。"),
            new Change(
                "Neu: Wer einen Befehl mit / beginnt, sieht passende Befehle von Spiel und Plugins samt Erklärung. Abschaltbar unter Allgemein. Lange Nachrichten lassen sich jetzt auch mit Befehlen wie /sagen oder /gruppe aufteilen.",
                "New: start a command with / to see matching commands from the game and your plugins, with an explanation. Can be turned off in the general settings. Long messages can now also be split when using the command names of your game language.",
                "Nouveau : commencez une commande par / pour voir celles du jeu et de vos plugins, avec une explication. Désactivable dans les réglages généraux. Les longs messages peuvent maintenant aussi être découpés avec les noms de commandes dans la langue de votre jeu.",
                "新機能：/ で始まるコマンドを入力すると、ゲームとプラグインの該当コマンドが説明付きで表示されます。一般設定でオフにできます。また、ゲームの言語のコマンド名を使った長文も分割できるようになりました。"),
            new Change(
                "Neu in den Einstellungen unter Allgemein: Die jetzigen Einstellungen lassen sich mit einem Knopf für alle anderen Charaktere übernehmen.",
                "New in the general settings: one button applies the current settings to all your other characters.",
                "Nouveau dans les réglages généraux : un bouton applique les réglages actuels à tous vos autres personnages.",
                "一般設定に、現在の設定を他の全キャラクターに適用するボタンを追加しました。"),
            new Change(
                "Im Snooper lassen sich Namen, Gegenstände und andere Links jetzt anklicken, mit demselben Menü wie im Chat.",
                "Names, items and other links in the snooper can now be clicked, with the same menu as in the chat.",
                "Dans l'espion, les noms, objets et autres liens sont maintenant cliquables, avec le même menu que dans le chat.",
                "スヌーパー内の名前やアイテムなどのリンクをクリックできるようになりました。メニューはチャットと同じです。"),
            new Change(
                "Der mitgelieferte RP-Tab zeigt jetzt auch Würfelergebnisse (/random).",
                "The built-in RP tab now also shows dice rolls (/random).",
                "L'onglet RP fourni affiche maintenant aussi les jets de dés (/random).",
                "標準のRPタブにダイスの結果（/random）も表示されるようになりました。"),
            new Change(
                "Behoben: Der Snooper flackerte bei manchen Textlängen, der erste Gegenstand im Chat ließ das Spiel kurz haken, und lange Fehlermeldungen verschoben in einem schmalen Chat die Eingabezeile. Mit vollem Verlauf rechnet der Chat außerdem weniger.",
                "Fixed: the snooper flickered with some text lengths, the first item in the chat made the game stutter briefly, and long error messages pushed the input line down in a narrow chat. The chat also does less work with a full history.",
                "Corrigé : l'espion scintillait avec certaines longueurs de texte, le premier objet dans le chat provoquait une brève saccade, et les longs messages d'erreur décalaient la ligne de saisie dans un chat étroit. Le chat calcule aussi moins avec un historique plein.",
                "修正：文章の長さによってスヌーパーがちらつく問題、チャットに最初のアイテムが出たときに一瞬止まる問題、狭いチャットで長いエラーが入力欄を押し下げる問題。履歴がいっぱいのときの処理も軽くなりました。")),

        new("0.5.11.0", new DateOnly(2026, 12, 19),
            new Change(
                "Jeder Charakter hat jetzt seine eigenen Einstellungen, samt Tabs, Farben und Aussehen. Das geschieht von selbst: Beim ersten Einloggen übernimmt er die zuletzt benutzten, danach merkt sich das Plugin seine Änderungen. Nur die Sprache gilt für alle.",
                "Each character now has its own settings, including tabs, colours and look. This happens by itself: on first login it takes over the settings used last, and from then on the plugin remembers its changes. Only the language is shared.",
                "Chaque personnage a maintenant ses propres réglages, avec onglets, couleurs et apparence. Cela se fait tout seul : à la première connexion, il reprend les derniers réglages utilisés, puis le plugin retient ses modifications. Seule la langue est commune.",
                "キャラクターごとにタブ、色、外観を含む設定が自動で保存されるようになりました。初回ログイン時は直前の設定を引き継ぎ、以後はそのキャラクターの変更が記憶されます。言語のみ共通です。")),

        new("0.5.10.0", new DateOnly(2026, 12, 19),
            new Change(
                "Die Meldungen des Spiels sind in den Tabs jetzt alle einzeln wählbar: System, Fehler, FC-Anmeldungen, Kampflog, Beute, Erfahrung, Handwerk, NPCs, Würfeln (/random) und Übriges. Bestehende Tabs zeigen weiter dasselbe.",
                "The game's messages can now all be chosen individually for each tab: system, errors, FC logins, battle log, loot, experience, crafting, NPCs, dice rolls (/random) and other. Existing tabs keep showing the same.",
                "Les messages du jeu se choisissent maintenant tous un par un dans les onglets : système, erreurs, connexions de la CL, combat, butin, expérience, artisanat, PNJ, dés (/random) et divers. Les onglets existants affichent toujours la même chose.",
                "ゲームのメッセージをタブごとに一つずつ選べるようになりました：システム、エラー、FCログイン、バトルログ、戦利品、経験値、製作、NPC、ダイス（/random）、その他。既存のタブの表示は変わりません。"),
            new Change(
                "Passen nicht alle Flüstergespräche in die Tab-Leiste, klappt ein Knopf (etwa „+5“) die übrigen aus: mit vollem Namen, Zahl der ungelesenen Nachrichten und Kreuz zum Schließen.",
                "If not all tell conversations fit into the tab bar, a button (such as \"+5\") unfolds the rest: with full names, the number of unread messages and a cross to close them.",
                "Si toutes les conversations privées ne tiennent pas dans la barre d'onglets, un bouton (par exemple « +5 ») déplie les autres : avec nom complet, nombre de messages non lus et croix pour les fermer.",
                "Tellの会話がタブバーに収まらないときは、ボタン（例：「+5」）で残りを一覧表示できます。フルネーム、未読数、閉じるための×付きです。"),
            new Change(
                "Neu in den Einstellungen unter Anzeige: „Eckig und kompakt“. Chat, Schreibfenster und Snooper verlieren ihre Rundungen und bekommen kleinere Abstände, so passt mehr Text hinein.",
                "New in the display settings: \"Square and compact\". The chat, writing window and snooper lose their rounded corners and get less spacing, so more text fits.",
                "Nouveau dans les réglages d'affichage : « Carré et compact ». Le chat, la fenêtre d'écriture et l'espion perdent leurs arrondis et ont moins d'espace : plus de texte y tient.",
                "表示設定に「角ばったコンパクト表示」を追加。チャット、作成ウィンドウ、スヌーパーの角丸がなくなり、余白が減ってより多くの文字を表示できます。")),

        new("0.5.9.0", new DateOnly(2026, 12, 19),
            new Change(
                "Systemmeldungen, Kampflog und Übriges (Beute, Handwerk, NPCs) sind in den Tabs jetzt getrennt wählbar. Ein Kampf verdrängt auch keine Systemmeldungen mehr aus dem Verlauf, etwa FC-Anmeldungen.",
                "System messages, the battle log and other messages (loot, crafting, NPCs) can now be chosen separately for each tab. A fight also no longer pushes system messages such as FC logins out of the history.",
                "Les messages système, le journal de combat et le reste (butin, artisanat, PNJ) se choisissent maintenant séparément dans les onglets. Un combat ne chasse plus non plus les messages système, comme les connexions de la CL, de l'historique.",
                "システムメッセージ、バトルログ、その他（戦利品・製作・NPC）をタブごとに別々に選べるようになりました。戦闘でFCのログインなどのシステムメッセージが履歴から押し出されることもなくなりました。"),
            new Change(
                "Hat Rede eine eigene Farbe, gilt sie jetzt in allen Kanälen und nicht nur in Emotes.",
                "If speech has its own colour, it now applies in every channel, not only in emotes.",
                "Si les paroles ont leur propre couleur, elle s'applique maintenant dans tous les canaux, pas seulement dans les emotes.",
                "セリフに専用の色を設定すると、エモートだけでなく全チャンネルで適用されます。"),
            new Change(
                "RP-Zeichen lassen sich einzeln ausblenden, zum Beispiel nur die Sternchen.",
                "RP markers can be hidden one by one, for example only the asterisks.",
                "Les marqueurs RP peuvent être masqués un par un, par exemple seulement les astérisques.",
                "RP記号を個別に隠せるようになりました（例：アスタリスクだけ）。"),
            new Change(
                "Chat und Snooper zucken nicht mehr kurz, wenn bei vollem Verlauf eine neue Nachricht kommt oder eine längere weiterwächst.",
                "The chat and the snooper no longer flicker briefly when a new message arrives with a full history or a longer one keeps growing.",
                "Le chat et l'espion ne tressautent plus quand un message arrive alors que l'historique est plein ou qu'un long message s'allonge.",
                "履歴がいっぱいのときに新しいメッセージが届いたり、長いメッセージが続いたりしても、チャットとスヌーパーが一瞬ちらつかなくなりました。")),

        new("0.5.8.0", new DateOnly(2026, 12, 16),
            new Change(
                "Unter „Über“ findest du jetzt einen freiwilligen Ko-fi-Link.",
                "The About page now includes an optional Ko-fi link.",
                "Un lien de soutien facultatif vers Ko-fi figure désormais dans « À propos ».",
                "「情報」に任意の支援用の Ko-fi リンクを追加しました。"),
            new Change(
                "RP-Farben lassen sich je Tab abschalten (in den Tab-Einstellungen). So bleiben etwa FC oder Gruppe normale Chats, während ein anderer Tab Handlungen und Rede einfärbt.",
                "RP colours can be switched off per tab (in the tab settings). That way the FC or party, for example, stay regular chats while another tab colours actions and speech.",
                "Les couleurs RP peuvent être désactivées par onglet (dans les réglages de l'onglet). La CL ou l'équipe restent ainsi des chats normaux, tandis qu'un autre onglet colore actions et paroles.",
                "RPカラーをタブごとにオフにできます（タブ設定）。FCやパーティは通常のチャットのまま、別のタブで行動とセリフに色を付けられます。"),
            new Change(
                "Jedes RP-Zeichen kann seine eigene Farbe haben: *Sternchen*, <spitze> und [eckige] Klammern sowie die Rede im Emote (Einstellungen, Anzeige, Farben). Ohne eigene Wahl bleibt alles wie bisher.",
                "Each RP marker can have its own colour: *asterisks*, <angle> and [square] brackets and speech in emotes (Settings, Display, Colours). Unless you choose one, everything stays as before.",
                "Chaque marqueur RP peut avoir sa propre couleur : *astérisques*, <chevrons>, [crochets] et paroles dans les emotes (Réglages, Affichage, Couleurs). Sans choix, rien ne change.",
                "RP記号ごとに色を設定できます：*アスタリスク*、<山かっこ>、[角かっこ]、エモート内のセリフ（設定 › 表示 › 色）。未設定なら従来どおりです。")),

        new("0.5.7.0", new DateOnly(2026, 12, 15),
            new Change(
                "Text in [eckigen Klammern] wird wie *Handlungen* orange, in jedem Kanal. So gehen Emotes etwa im Gruppenchat, ohne dass alle in der Nähe sie sehen.",
                "Text in [square brackets] turns orange like *actions*, in every channel. That way emotes work in party chat, for example, without everyone nearby seeing them.",
                "Le texte entre [crochets] devient orange comme les *actions*, dans tous les canaux. Les emotes fonctionnent ainsi par exemple dans le chat d'équipe, sans que tout le monde autour les voie.",
                "［角かっこ］内の文字も*行動*と同じくオレンジになります（全チャンネル）。周囲の全員に見られずに、パーティチャットなどでエモートを表現できます。"),
            new Change(
                "Neu in den Einstellungen unter Anzeige: RP-Zeichen ausblenden. Sternchen, Anführungszeichen und Klammern verschwinden aus dem Verlauf, die Farben bleiben.",
                "New in the display settings: hide RP markers. Asterisks, quotation marks and brackets disappear from the history, the colours stay.",
                "Nouveau dans les réglages d'affichage : masquer les marqueurs RP. Astérisques, guillemets et crochets disparaissent de l'historique, les couleurs restent.",
                "表示設定に「RP記号を隠す」を追加。アスタリスク、引用符、かっこが履歴から消え、色はそのまま残ります。"),
            new Change(
                "Die Vorschau langer Nachrichten über der Eingabe ist nur noch so hoch wie ihr Text, höchstens ein Drittel des Chats, und lässt sich abschalten.",
                "The preview of long messages above the input is now only as tall as its text, at most a third of the chat, and can be switched off.",
                "L'aperçu des longs messages au-dessus de la saisie n'est plus haut que son texte, au plus un tiers du chat, et peut être désactivé.",
                "入力欄の上の長いメッセージのプレビューは文章の高さだけ（最大でチャットの3分の1）になり、オフにもできます。")),

        new("0.5.6.0", new DateOnly(2026, 12, 15),
            new Change(
                "Neu: der Snooper. Ein Fenster über dem Chat mit Platz für rund 1000 Zeichen zeigt nur, was dein Ziel sagt und tut, samt dem, was vorher kam. Mit der Stecknadel hältst du die Person fest. Ein- und ausblenden mit dem Fernglas in der Tab-Leiste oder /rpsnoop.",
                "New: the snooper. A window above the chat with room for about 1000 characters shows only what your target says and does, including what came before. The pin keeps that person. Show or hide it with the binoculars in the tab bar or /rpsnoop.",
                "Nouveau : l'espion. Une fenêtre au-dessus du chat, avec de la place pour environ 1000 caractères, n'affiche que ce que dit et fait votre cible, y compris ce qui précédait. L'épingle garde cette personne. Affichez-la ou masquez-la avec les jumelles dans la barre d'onglets ou /rpsnoop.",
                "新機能：スヌーパー。チャットの上のウィンドウ（約1000文字分の高さ）に、ターゲットの発言と行動だけを過去の分も含めて表示します。ピンでその人を固定できます。タブバーの双眼鏡か /rpsnoop で表示を切り替えます。"),
            new Change(
                "Im Gruppenverlauf zeigen Trennlinien, wann eine neue Gruppe beginnt oder du einen Inhalt betrittst, etwa einen Dungeon oder eine Prüfung.",
                "Dividers in the party history show when a new party starts or you enter a duty, such as a dungeon or a trial.",
                "Dans l'historique d'équipe, des séparateurs indiquent quand une nouvelle équipe commence ou quand vous entrez dans un contenu, comme un donjon ou une épreuve.",
                "パーティの履歴に、新しいパーティの開始やダンジョン・討伐戦などのコンテンツに入ったときの区切り線が表示されます。"),
            new Change(
                "Teile langer Nachrichten werden jetzt auch an ihrem Text erkannt. Im Gruppenchat wartete bisher jeder Teil 4 Sekunden, weil das Plugin ihn nicht als deinen erkannte.",
                "Parts of long messages are now also recognised by their text. In party chat each part used to wait 4 seconds because the plugin did not recognise it as yours.",
                "Les parties des longs messages sont maintenant aussi reconnues à leur texte. Dans le chat d'équipe, chaque partie attendait 4 secondes faute d'être reconnue comme la vôtre.",
                "長いメッセージの各部分を本文でも認識するようになりました。これまでパーティチャットでは自分の発言と認識されず、各部分が4秒待っていました。"),
            new Change(
                "Kein Ruckeln mehr beim Ändern der Fenstergröße und beim Umschalten von Zeitstempeln oder Servernamen, auch mit vollem Verlauf.",
                "No more stutter when resizing the window or switching timestamps or world names, even with a full history.",
                "Plus de saccades en redimensionnant la fenêtre ou en changeant l'horodatage ou les noms de monde, même avec un historique plein.",
                "履歴がいっぱいでも、ウィンドウサイズの変更やタイムスタンプ・ワールド名の切替でカクつかなくなりました。")),

        new("0.5.5.0", new DateOnly(2026, 12, 12),
            new Change(
                "Verschobene Tooltips landen nicht mehr unter dem Mauszeiger und finden ihren Platz auch, wenn der Chat auf einem anderen Monitor liegt.",
                "Moved tooltips no longer end up under the mouse pointer and find their place even with the chat on another monitor.",
                "Les infobulles déplacées ne se placent plus sous le pointeur et trouvent leur place même si le chat est sur un autre écran.",
                "移動したツールチップがマウスカーソルの下に来なくなり、チャットが別のモニターにあっても正しく配置されます。"),
            new Change(
                "Bricht ein langer Versand ab, während du schon weiterschreibst, geht der Rest nicht mehr verloren: Er liegt im Eingabeverlauf.",
                "If a long message stops while you are already typing again, the rest is no longer lost: it waits in your input history.",
                "Si un long envoi s'arrête pendant que tu écris déjà, le reste n'est plus perdu : il attend dans l'historique de saisie.",
                "入力中に長い送信が中断されても、残りが失われず入力履歴に残ります。"),
            new Change(
                "Lange japanische Nachrichten werden ohne falsche Leerzeichen zusammengesetzt.",
                "Long Japanese messages are joined without stray spaces.",
                "Les longs messages en japonais sont réunis sans espaces parasites.",
                "長い日本語メッセージが余分なスペースなしで結合されます。"),
            new Change(
                "Untersuchen, Einladen und Kanalwechsel melden, wenn sie warten müssen, weil noch eine lange Nachricht gesendet wird.",
                "Examine, invite and channel switching now say so when they have to wait for a long message still being sent.",
                "Examiner, inviter et changer de canal indiquent désormais quand un long message est encore en cours d'envoi.",
                "長いメッセージの送信中は、調べる・招待・チャンネル切替がその旨を表示します。"),
            new Change(
                "Mit verborgenen Namen kopieren \"Nachricht kopieren\" und \"Name kopieren\" die Decknamen statt der echten Namen.",
                "With names hidden, \"Copy message\" and \"Copy name\" copy the pseudonyms instead of the real names.",
                "Avec les noms masqués, « Copier le message » et « Copier le nom » copient les pseudonymes au lieu des vrais noms.",
                "名前を隠している間は「メッセージをコピー」と「名前をコピー」で仮名がコピーされます。")),

        new("0.5.4.0", new DateOnly(2026, 12, 11),
            new Change(
                "Spielfenster über dem Chat wieder entfernt: Der Chat liegt wie bei anderen Chat-Plugins über dem Spiel.",
                "Game windows above the chat removed again: like other chat plugins, the chat sits on top of the game.",
                "Fenêtres du jeu au-dessus du chat retirées : comme les autres plugins de chat, le chat est au-dessus du jeu.",
                "ゲームウィンドウをチャットより前面に表示する機能を削除しました。他のチャットプラグインと同様にチャットが前面に表示されます。"),
            new Change(
                "Gegenstands- und Aktions-Tooltips des Spiels rücken neben den Chat und das Schreibfenster, statt sie zu verdecken (wenn sie im Spiel dem Mauszeiger folgen).",
                "The game's item and action tooltips move next to the chat and the writing window instead of covering them (when they follow the cursor in game).",
                "Les infobulles d'objets et d'actions du jeu se placent à côté du chat et de la fenêtre d'écriture au lieu de les couvrir (si elles suivent le curseur).",
                "ゲームのアイテム・アクションのツールチップが、チャットや入力ウィンドウに重ならないよう横へずれます（カーソル追従設定時）。"),
            new Change(
                "Verlauf nach Neustart wiederherstellen entfernt; bereits gespeicherte Verläufe werden gelöscht.",
                "Restoring the chat after a restart removed; history kept for that is deleted.",
                "Restauration du chat après redémarrage retirée ; l'historique conservé pour cela est supprimé.",
                "再起動後の履歴復元を削除しました。保存済みの履歴も削除されます。"),
            new Change(
                "Der Kampflog ist eingefärbt: Schaden, Verfehlt, Aktionen, Gegenstände, Heilung, Stärkungen und Schwächungen, jeweils in den Einstellungen änderbar.",
                "The battle log is coloured: damage, misses, actions, items, healing, beneficial and detrimental effects, each adjustable in the settings.",
                "Le journal de combat est coloré : dégâts, échecs, actions, objets, soins, effets bénéfiques et néfastes, chacun réglable.",
                "バトルログを色分け：ダメージ、ミス、アクション、アイテム、回復、強化・弱体効果（設定で変更可）。")),

        new("0.5.3.0", new DateOnly(2026, 12, 10),
            new Change(
                "Weniger Schalter: Spielfenster über dem Chat, das Zusammenfassen gleicher Meldungen und das Ausblenden des \"end\" von LMeter sind jetzt immer an.",
                "Fewer switches: game windows above the chat, combining repeated messages and hiding LMeter's \"end\" are now always on.",
                "Moins d'options : fenêtres du jeu au-dessus du chat, regroupement des messages répétés et masquage du « end » de LMeter sont toujours actifs.",
                "設定を整理：ゲームウィンドウの前面表示、同じメッセージのまとめ、LMeterの「end」非表示は常に有効になりました。"),
            new Change(
                "Das Chatfenster öffnet sich immer beim Start, bleibt im Bild und verschwindet in Zwischensequenzen; die Schalter dafür entfallen.",
                "The chat window always opens on start, stays on screen and hides during cutscenes; the switches for that are gone.",
                "La fenêtre de chat s'ouvre toujours au démarrage, reste à l'écran et se masque pendant les cinématiques ; ces options disparaissent.",
                "チャットウィンドウは常に起動時に開き、画面内に収まり、カットシーン中は隠れます（設定項目は廃止）。"),
            new Change(
                "Fehler behoben: Eine fremde Fehlermeldung (etwa im Kampf) bricht lange Nachrichten nicht mehr ab; Strg+Tab öffnet kein Schreibfenster mehr; der eigene abgekürzte Name bleibt beim Verbergen sichtbar; Gegenstandslinks bleiben erhalten.",
                "Fixed: an unrelated error message (for example in combat) no longer stops long messages; Ctrl+Tab no longer opens the writing window; your own abbreviated name stays visible when hiding names; item links stay intact.",
                "Corrigé : un message d'erreur sans rapport (en combat par ex.) n'interrompt plus les longs messages ; Ctrl+Tab n'ouvre plus la fenêtre d'écriture ; votre nom abrégé reste visible ; les liens d'objets restent intacts.",
                "修正：無関係なエラー（戦闘中など）で長文送信が止まらなくなりました。Ctrl+Tabで入力ウィンドウが開かなくなりました。名前を隠しても自分の省略名は表示され、アイテムリンクも保たれます。"),
            new Change(
                "Der Verlauf lädt im Hintergrund und bleibt sauber von der neuen Sitzung getrennt; Tooltips aus dem Chat liegen hinter Spielfenstern.",
                "The history loads in the background and stays apart from the new session; tooltips from the chat stay behind game windows.",
                "L'historique se charge en arrière-plan et reste séparé de la nouvelle session ; les infobulles du chat restent sous les fenêtres du jeu.",
                "履歴はバックグラウンドで読み込み、新しいセッションと分けて表示します。チャットのツールチップもゲームウィンドウの下に表示されます。")),

        new("0.5.2.0", new DateOnly(2026, 12, 9),
            new Change(
                "Das \"end\", mit dem LMeter nach jedem Kampf ACT steuert, erscheint nicht mehr im Chat (abschaltbar).",
                "The \"end\" LMeter sends to ACT after every fight no longer shows in the chat (can be switched off).",
                "Le « end » envoyé à ACT par LMeter après chaque combat n'apparaît plus dans le chat (désactivable).",
                "戦闘後にLMeterがACTへ送る「end」をチャットに表示しません（オフにもできます）。"),
            new Change(
                "Gleiche Meldungen hintereinander erscheinen als eine Zeile mit Zähler (×3).",
                "Repeated messages show up as one line with a counter (×3).",
                "Les messages répétés n'occupent qu'une ligne avec un compteur (×3).",
                "同じメッセージは1行にまとめて回数（×3）を表示します。"),
            new Change(
                "Auf Wunsch bleibt die Eingabe nach dem Senden aktiv, für mehrere Posts hintereinander.",
                "Optionally the input stays active after sending, for several posts in a row.",
                "En option, la saisie reste active après l'envoi pour enchaîner les messages.",
                "送信後も入力を続けられる設定を追加（連続投稿向け）。"),
            new Change(
                "Strg+Tab und Strg+Umschalt+Tab wechseln die Tabs.",
                "Ctrl+Tab and Ctrl+Shift+Tab switch tabs.",
                "Ctrl+Tab et Ctrl+Maj+Tab changent d'onglet.",
                "Ctrl+TabとCtrl+Shift+Tabでタブを切り替え。"),
            new Change(
                "Der Verlauf ist nach Neustart, Absturz, Relog oder Plugin-Update wieder da, mit einer Linie bis zur letzten Sitzung (abschaltbar).",
                "Your chat is back after a restart, crash, relog or plugin update, with a line marking the last session (can be switched off).",
                "Le chat revient après un redémarrage, un crash, une reconnexion ou une mise à jour, avec une ligne marquant la session précédente (désactivable).",
                "再起動・クラッシュ・再ログイン・更新の後も履歴が戻り、前回のセッションとの境に線を表示します（オフ可）。"),
            new Change(
                "Namen anderer lassen sich für Screenshots verbergen: Aus jeder Person wird \"Person A\", \"Person B\" und so weiter.",
                "Other people's names can be hidden for screenshots: everyone becomes \"Person A\", \"Person B\" and so on.",
                "Le nom des autres peut être masqué pour les captures : chacun devient « Personne A », « Personne B », etc.",
                "スクリーンショット用に他の人の名前を「人物 A」「人物 B」などに置き換えられます。"),
            new Change(
                "Lange Nachrichten werden möglichst am Satzende geteilt.",
                "Long messages are split at the end of a sentence where possible.",
                "Les longs messages sont coupés en fin de phrase quand c'est possible.",
                "長いメッセージはできるだけ文の終わりで分割します。"),
            new Change(
                "Lange Nachrichten gehen schneller raus, jeder Teil aber erst, wenn der vorige im Chat angekommen ist. Lehnt das Spiel einen ab, kommt der Rest zurück ins Eingabefeld.",
                "Long messages go out faster, yet each part waits until the one before shows up in the chat. If the game rejects one, the rest comes back to the input.",
                "Les longs messages partent plus vite, mais chaque partie attend que la précédente apparaisse dans le chat. Si le jeu en refuse une, le reste revient dans la saisie.",
                "長いメッセージの送信が速くなりました。前の部分がチャットに表示されてから次を送り、拒否された場合は残りが入力欄に戻ります。")),

        new("0.5.1.0", new DateOnly(2026, 12, 8),
            new Change(
                "Neue Seite \"Änderungen\" in den Einstellungen.",
                "New \"Changelog\" page in the settings.",
                "Nouvelle page « Nouveautés » dans les réglages.",
                "設定に「更新履歴」ページを追加。"),
            new Change(
                "Kampf- und Systemmeldungen verdrängen Gespräche nicht mehr aus dem Verlauf.",
                "Combat and system messages no longer push conversations out of the history.",
                "Les messages de combat et système ne chassent plus les conversations de l'historique.",
                "戦闘・システムメッセージで会話が履歴から消えないようになりました。"),
            new Change(
                "Fenster des Spiels (Inventar, Karte und so weiter) liegen jetzt über dem Chat statt darunter; abschaltbar.",
                "Game windows (inventory, map and so on) now stay above the chat instead of below it; can be switched off.",
                "Les fenêtres du jeu (inventaire, carte, etc.) passent maintenant au-dessus du chat ; désactivable.",
                "ゲームのウィンドウ（インベントリやマップなど）がチャットより前面に表示されます。オフにもできます。"),
            new Change(
                "Wer hochgescrollt hat, bleibt an der Stelle, auch wenn der Verlauf voll ist.",
                "Scrolled up, you now stay where you are even when the history is full.",
                "En remontant le chat, on reste au même endroit même quand l'historique est plein.",
                "履歴がいっぱいでも、さかのぼって読んでいる位置がずれなくなりました。"),
            new Change(
                "Der Chat bleibt unten, auch beim Öffnen eines Tabs oder nach Ändern der Fenstergröße.",
                "The chat stays at the bottom, also when opening a tab or resizing the window.",
                "Le chat reste en bas, même à l'ouverture d'un onglet ou après redimensionnement.",
                "タブを開いたときやサイズ変更後も、最新の発言まで表示されます。"),
            new Change(
                "Lange japanische Nachrichten erscheinen als ein Block.",
                "Long Japanese messages show up as one block.",
                "Les longs messages en japonais apparaissent en un seul bloc.",
                "長い日本語のメッセージが一つにまとまって表示されます。"),
            new Change(
                "Was andere Plugins aus dem Chat filtern, erscheint auch hier nicht mehr.",
                "Messages other plugins filter out of the chat no longer appear here either.",
                "Les messages filtrés par d'autres plugins n'apparaissent plus ici non plus.",
                "他のプラグインが除外したメッセージはここにも表示されません。"),
            new Change(
                "Bei vollem Verlauf läuft der Chat deutlich flüssiger.",
                "The chat runs much more smoothly with a full history.",
                "Le chat est bien plus fluide avec un historique rempli.",
                "履歴が多いときの動作が大幅に軽くなりました。"),
            new Change(
                "Ungesendeter Text bleibt nach dem Ausloggen nicht mehr für den nächsten Charakter liegen.",
                "Unsent text is no longer kept for the next character after logging out.",
                "Le texte non envoyé n'est plus conservé pour le personnage suivant après la déconnexion.",
                "ログアウト後、未送信の文章が次のキャラクターに残らないようになりました。"),
            new Change(
                "Eine länger gehaltene Enter-Taste sendet keinen alten Entwurf mehr.",
                "Holding Enter no longer sends an old draft.",
                "Maintenir Entrée n'envoie plus un ancien brouillon.",
                "Enterを長押ししても下書きが送信されないようになりました。"),
            new Change(
                "Kleinere Fehler im Schreibfenster, beim Rechtsklick und beim Speichern des Verlaufs behoben.",
                "Fixed smaller problems in the writing window, with right-clicking and with saving the history.",
                "Correction de petits problèmes de la fenêtre d'écriture, du clic droit et de l'enregistrement.",
                "入力ウィンドウ・右クリック・ログ保存の不具合を修正。")),

        new("0.5.0.0", new DateOnly(2026, 12, 8),
            new Change(
                "Verschiebbares Schreibfenster, das beim Tippen umbricht und färbt (abschaltbar).",
                "Movable writing window that wraps and colours as you type (can be switched off).",
                "Fenêtre d'écriture déplaçable, avec retour à la ligne et couleurs (désactivable).",
                "入力中に折り返しと色分けをする移動可能な入力ウィンドウ（オフ可）。"),
            new Change(
                "Chatverlauf auf Wunsch als Textdateien speichern.",
                "Optionally save the chat history to text files.",
                "Enregistrement facultatif du chat dans des fichiers texte.",
                "チャットログのテキスト保存（任意）。"),
            new Change(
                "Hervorhebung und Ton, wenn dein Name fällt.",
                "Highlighting and an optional sound when your name comes up.",
                "Surlignage et son quand votre nom est cité.",
                "名前を呼ばれたときの強調と効果音。"),
            new Change(
                "Szene: Mitspieler markieren und alle anderen ausblenden.",
                "Scene: mark your partners and hide everyone else.",
                "Scène : marquez vos partenaires et masquez les autres.",
                "シーン機能：相手を指定して他の人を隠せます。"),
            new Change(
                "Farbiger Text beim Tippen wirkt nicht mehr fett.",
                "Coloured text no longer looks bold while typing.",
                "Le texte coloré n'apparaît plus en gras pendant la saisie.",
                "入力中の色付き文字が太く見える問題を修正。")),

        new("0.4.0.0", new DateOnly(2026, 12, 8),
            new Change(
                "Namen, Gegenstände, Karten, Gruppengesuche und Webadressen sind anklickbar.",
                "Names, items, maps, party listings and web addresses can be clicked.",
                "Noms, objets, cartes, annonces d'équipe et adresses web sont cliquables.",
                "名前・アイテム・マップ・募集・URLがクリックできます。"),
            new Change(
                "\"Flüstern\" aus den Menüs des Spiels öffnet den Gesprächs-Tab.",
                "\"Tell\" from the game's menus opens the conversation tab.",
                "« Message privé » dans les menus du jeu ouvre l'onglet de conversation.",
                "ゲームのメニューのTellで会話タブが開きます。"),
            new Change(
                "Der Chat des Spiels bleibt vollständig ausgeblendet.",
                "The game's chat stays hidden completely.",
                "Le chat du jeu reste entièrement masqué.",
                "ゲーム側のチャットは完全に非表示になります。"),
            new Change(
                "Werbung von Gil-Händlern wird ausgeblendet.",
                "Gil seller adverts are hidden.",
                "Les publicités des vendeurs de gils sont masquées.",
                "ギル販売の宣伝を非表示。"),
            new Change(
                "Servernamen lassen sich ein- und ausschalten.",
                "World names can be switched on and off.",
                "Les noms de monde peuvent être affichés ou masqués.",
                "ワールド名の表示を切り替え可能。")),

        new("0.3.0.0", new DateOnly(2026, 12, 8),
            new Change(
                "Eigener Tab für jedes Flüstergespräch.",
                "A tab for every tell conversation.",
                "Un onglet pour chaque conversation privée.",
                "Tellの相手ごとの会話タブ。"),
            new Change(
                "Gegenstände verlinken und per Tooltip ansehen.",
                "Link items and see them in a tooltip.",
                "Lier des objets et les consulter au survol.",
                "アイテムのリンクとツールチップ表示。"),
            new Change(
                "Eigene Chatfarben und Eingabeverlauf mit den Pfeiltasten.",
                "Your own chat colours and input history with the arrow keys.",
                "Couleurs personnalisées et historique de saisie avec les flèches.",
                "チャット色の変更と矢印キーでの入力履歴。")),

        new("0.2.1.0", new DateOnly(2026, 12, 8),
            new Change(
                "Fenster lassen sich nicht mehr aus dem Bild schieben.",
                "Windows can no longer be dragged off screen.",
                "Les fenêtres ne peuvent plus sortir de l'écran.",
                "ウィンドウが画面外に出ないようになりました。")),

        new("0.2.0.0", new DateOnly(2026, 12, 7),
            new Change(
                "Oberfläche auf Deutsch, Englisch, Französisch und Japanisch.",
                "Interface in English, German, French and Japanese.",
                "Interface en français, anglais, allemand et japonais.",
                "日本語・英語・ドイツ語・フランス語に対応。")),

        new("0.1.4.0", new DateOnly(2026, 12, 7),
            new Change(
                "Banner als Kopf des Einstellungsfensters.",
                "The banner is now the header of the settings window.",
                "La bannière forme l'en-tête des réglages.",
                "バナーを設定ウィンドウの見出しに。")),

        new("0.1.3.0", new DateOnly(2026, 12, 7),
            new Change(
                "Chat in Zwischensequenzen, im Titelmenü und in der Charakterauswahl ausgeblendet.",
                "Chat hidden during cutscenes, on the title screen and in character selection.",
                "Chat masqué pendant les cinématiques, à l'écran titre et au choix du personnage.",
                "カットシーン・タイトル画面・キャラ選択ではチャットを非表示。")),

        new("0.1.2.0", new DateOnly(2026, 12, 7),
            new Change(
                "Kanalname sitzt mittig im Knopf.",
                "The channel name is centred in its button.",
                "Le nom du canal est centré dans son bouton.",
                "チャンネル名をボタンの中央に配置。")),

        new("0.1.1.0", new DateOnly(2026, 12, 7),
            new Change(
                "Das Zahnrad öffnet direkt die Einstellungen.",
                "The gear opens the settings directly.",
                "La roue dentée ouvre directement les réglages.",
                "歯車ボタンから直接設定を開きます。")),

        new("0.1.0.0", new DateOnly(2026, 12, 7),
            new Change(
                "Erste Version: eigenes Chatfenster mit Tabs, RP-Farben und langen Nachrichten.",
                "First version: own chat window with tabs, RP colouring and long messages.",
                "Première version : fenêtre de chat avec onglets, couleurs RP et longs messages.",
                "最初のバージョン：タブ・RPの色分け・長文対応のチャット。")),
    ];
}
