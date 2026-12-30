using RpCompanion.Models;

namespace RpCompanion.Localization;

/// <summary>Die Texte der RP-Profile.</summary>
public static partial class L
{
    // Seiten und Menüs
    public static string PageProfile => T("Mein Profil", "My profile", "Mon profil", "自分のプロフィール");

    public static string AboutProfilePage => T(
        "Wer deine Figur ist. Experimentell.",
        "Who your character is. Experimental.",
        "Qui est votre personnage. Expérimental.",
        "あなたのキャラクターについて。試験的な機能です。");

    public static string PagePeople => T("Verzeichnis", "Directory", "Annuaire", "名簿");

    public static string AboutPeoplePage => T(
        "Profile anderer aufnehmen und nachschlagen. Experimentell.",
        "Add and look up other people's profiles. Experimental.",
        "Ajouter et consulter les profils des autres. Expérimental.",
        "他の人のプロフィールの追加と閲覧。試験的な機能です。");

    public static string RpProfile => T("RP-Profil", "RP profile", "Profil RP", "RPプロフィール");

    public static string MyRpProfile => T("Mein RP-Profil", "My RP profile", "Mon profil RP", "自分のRPプロフィール");

    public static string CommandProfile => T(
        "RP-Profil deines Ziels oder dein eigenes zeigen",
        "Show the RP profile of your target or your own",
        "Afficher le profil RP de votre cible ou le vôtre",
        "ターゲットまたは自分のRPプロフィールを表示");

    // Das Profil ansehen
    public static string ProfileTab => T("Profil", "Profile", "Profil", "プロフィール");

    public static string NotesTab => T("Notizen", "Notes", "Notes", "メモ");

    public static string EditProfile => T("Profil bearbeiten", "Edit profile", "Modifier le profil", "プロフィールを編集");

    public static string CopyCode => T("Code kopieren", "Copy code", "Copier le code", "コードをコピー");

    public static string CodeCopied => T("Kopiert", "Copied", "Copié", "コピーしました");

    public static string OpenDirectory => T("Verzeichnis öffnen", "Open directory", "Ouvrir l'annuaire", "名簿を開く");

    public static string ProfileFrom(string date) => T(
        $"Stand: {date}", $"As of {date}", $"En date du {date}", $"{date}時点");

    public static string OwnProfileEmpty => T(
        "Dein Profil ist noch leer.", "Your profile is still empty.",
        "Votre profil est encore vide.", "プロフィールはまだ空です。");

    public static string OwnProfileEmptyHint => T(
        "Schreib hinein, was andere über deine Figur wissen sollen.",
        "Write down what others should know about your character.",
        "Écrivez ce que les autres devraient savoir sur votre personnage.",
        "他の人に知ってほしいことを書いてみましょう。");

    public static string NoProfileOf(string name) => T(
        $"Von {name} hast du noch kein Profil.", $"You don't have a profile of {name} yet.",
        $"Vous n'avez pas encore de profil de {name}.", $"{name}のプロフィールはまだありません。");

    public static string NoProfileHint => T(
        "Lass dir den Profilcode schicken und füge ihn im Verzeichnis ein.",
        "Ask for the profile code and paste it in the directory.",
        "Demandez le code du profil et collez-le dans l'annuaire.",
        "プロフィールコードを送ってもらい、名簿に貼り付けてください。");

    public static string NotesHint => T(
        "Nur für dich, wird nie weitergegeben.", "Only for you, never shared.",
        "Pour vous seul, jamais partagé.", "自分専用です。共有されることはありません。");

    public static string NotesNeedWorld => T(
        "Für Notizen fehlt die Heimatwelt. Öffne das Profil über das Ziel oder eine Nachricht mit Welt.",
        "Notes need the home world. Open the profile from your target or from a message that has the world.",
        "Il manque le monde d'origine pour les notes. Ouvrez le profil depuis votre cible ou un message indiquant le monde.",
        "メモにはホームワールドが必要です。ターゲットか、ワールドが分かるメッセージから開いてください。");

    public static string RelationLabel => T("Beziehung", "Relation", "Relation", "関係");

    public static string RelationName(Relation relation) => relation switch
    {
        Relation.Friend => T("Freundschaft", "Friend", "Amitié", "友人"),
        Relation.Family => T("Familie", "Family", "Famille", "家族"),
        Relation.Love => T("Liebe", "Love", "Amour", "恋愛"),
        Relation.Business => T("Geschäftlich", "Business", "Affaires", "仕事"),
        Relation.Neutral => T("Neutral", "Neutral", "Neutre", "中立"),
        Relation.Enemy => T("Feindschaft", "Enemy", "Inimitié", "敵対"),
        _ => T("Keine", "None", "Aucune", "なし"),
    };

    // Das Profil bearbeiten
    public static string ProfileNeedsLogin => T(
        "Melde dich mit einem Charakter an, um sein Profil zu schreiben.",
        "Log in with a character to write its profile.",
        "Connectez-vous avec un personnage pour écrire son profil.",
        "プロフィールを書くには、キャラクターでログインしてください。");

    public static string ProfilesHeading => T("Profile", "Profiles", "Profils", "プロフィール一覧");

    public static string ProfilesLabel => T("Aktives Profil", "Active profile", "Profil actif", "使用中のプロフィール");

    public static string ProfilesHint => T(
        "Du kannst je Charakter mehrere anlegen, etwa für verschiedene Rollen.",
        "You can create several per character, for different roles for example.",
        "Vous pouvez en créer plusieurs par personnage, par exemple pour différents rôles.",
        "役柄ごとなど、1キャラクターに複数作成できます。");

    public static string NewProfile => T("Neues Profil", "New profile", "Nouveau profil", "新規プロフィール");

    public static string ShowProfile => T("Ansehen", "View", "Voir", "表示");

    public static string DeleteProfile => T("Löschen", "Delete", "Supprimer", "削除");

    public static string DeleteHint => T(
        "Zum Löschen Strg gedrückt halten", "Hold Ctrl to delete",
        "Maintenez Ctrl pour supprimer", "削除するにはCtrlキーを押しながらクリック");

    public static string ProfileSharingHint => T(
        "Dein Profil bleibt auf diesem Rechner. Andere sehen es erst, wenn du ihnen den Code schickst, etwa über Discord. "
        + "Nach Änderungen brauchen sie einen neuen Code.",
        "Your profile stays on this computer. Others only see it once you send them the code, over Discord for example. "
        + "After changes they need a new code.",
        "Votre profil reste sur cet ordinateur. Les autres ne le voient que si vous leur envoyez le code, par Discord par exemple. "
        + "Après une modification, il leur faut un nouveau code.",
        "プロフィールはこのPCにのみ保存されます。Discordなどでコードを送るまで、他の人には見えません。変更後は新しいコードが必要です。");

    public static string NameHeading => T("Name", "Name", "Nom", "名前");

    public static string ProfileName => T("Name der Figur", "Character's name", "Nom du personnage", "キャラクターの名前");

    public static string ProfileNameHint(string character) => T(
        $"Leer gilt der Name des Charakters: {character}", $"If empty, the in-game name is used: {character}",
        $"Si vide, le nom en jeu est utilisé : {character}", $"空欄の場合はゲーム内の名前を使います：{character}");

    public static string ProfileTitle => T("Titel oder Beiname", "Title or epithet", "Titre ou surnom", "肩書き・二つ名");

    public static string ProfileTitleHint => T(
        "Steht unter dem Namen.", "Shown below the name.", "Affiché sous le nom.", "名前の下に表示されます。");

    public static string NameColorLabel => T("Farbe des Namens", "Name colour", "Couleur du nom", "名前の色");

    public static string OwnColor => T("Eigene Farbe", "Custom colour", "Couleur personnalisée", "カスタムカラー");

    public static string StatusHeading => T("Gerade jetzt", "Right now", "En ce moment", "現在の状態");

    public static string StatusLabel => T("Spielst du gerade?", "Are you roleplaying?", "Jouez-vous votre rôle ?", "ロールプレイ中ですか？");

    public static string StatusName(RoleplayStatus status) => status switch
    {
        RoleplayStatus.InCharacter => T("In der Rolle (IC)", "In character (IC)", "Dans le rôle (IC)", "ロールプレイ中 (IC)"),
        RoleplayStatus.OpenForContact => T(
            "IC, sprich mich an", "IC, feel free to approach", "IC, venez me parler", "IC・声かけ歓迎"),
        RoleplayStatus.OutOfCharacter => T(
            "Nicht in der Rolle (OOC)", "Out of character (OOC)", "Hors du rôle (HRP)", "ロールプレイ外 (OOC)"),
        _ => T("Keine Angabe", "Not specified", "Non précisé", "未設定"),
    };

    public static string CurrentlyLabel => T("Zurzeit", "Currently", "Actuellement", "今の様子");

    public static string CurrentlyHint => T(
        "Was deine Figur gerade tut oder wie sie wirkt.",
        "What your character is doing or how they come across.",
        "Ce que fait votre personnage ou l'impression qu'il donne.",
        "キャラクターが今していることや、その雰囲気。");

    public static string OutOfCharacterLabel => T("OOC-Hinweise", "OOC notes", "Infos HRP", "OOC情報");

    public static string OutOfCharacterHint => T(
        "Was andere über dich als Spieler wissen sollen, etwa Sprachen oder Grenzen.",
        "What others should know about you as a player, such as languages or limits.",
        "Ce que les autres devraient savoir sur vous en tant que joueur, comme vos langues ou vos limites.",
        "使用言語やNG事項など、プレイヤーとして伝えたいこと。");

    public static string FieldsHeading => T("Angaben", "Details", "Détails", "基本情報");

    public static string FieldsHint => T(
        "Alles freiwillig. Was leer bleibt, erscheint nicht im Profil.",
        "All optional. Anything left empty does not appear in the profile.",
        "Tout est facultatif. Ce qui reste vide n'apparaît pas dans le profil.",
        "すべて任意です。空欄の項目は表示されません。");

    public static string FieldName(ProfileField field) => field switch
    {
        ProfileField.Race => T("Volk", "Race", "Peuple", "種族"),
        ProfileField.Occupation => T("Beruf", "Occupation", "Métier", "職業"),
        ProfileField.Age => T("Alter", "Age", "Âge", "年齢"),
        ProfileField.Pronouns => T("Pronomen", "Pronouns", "Pronoms", "代名詞"),
        ProfileField.Height => T("Größe", "Height", "Taille", "身長"),
        ProfileField.Build => T("Statur", "Build", "Carrure", "体格"),
        ProfileField.Eyes => T("Augen", "Eyes", "Yeux", "目"),
        ProfileField.Hair => T("Haare", "Hair", "Cheveux", "髪"),
        ProfileField.Origin => T("Herkunft", "Origin", "Origine", "出身"),
        ProfileField.Residence => T("Wohnort", "Residence", "Résidence", "住まい"),
        ProfileField.Deity => T("Gottheit", "Deity", "Divinité", "信仰"),
        ProfileField.Relationship => T("Beziehungsstand", "Relationship status", "Situation amoureuse", "恋愛状況"),
        _ => "?",
    };

    public static string DescriptionHeading => T("Beschreibung", "Description", "Description", "紹介文");

    public static string SectionName(ProfileSection section) => section switch
    {
        ProfileSection.Appearance => T("Aussehen", "Appearance", "Apparence", "外見"),
        ProfileSection.Personality => T("Persönlichkeit", "Personality", "Personnalité", "性格"),
        ProfileSection.Story => T("Geschichte", "Story", "Histoire", "来歴"),
        _ => "?",
    };

    public static string SectionHint(ProfileSection section) => section switch
    {
        ProfileSection.Appearance => T(
            "Was sieht man, wenn man deiner Figur begegnet?", "What do people see when they meet your character?",
            "Que voit-on en rencontrant votre personnage ?", "出会ったとき、どのように見えますか？"),
        ProfileSection.Personality => T(
            "Wie verhält sie sich, was ist ihr wichtig?", "How do they behave, what matters to them?",
            "Comment se comporte-t-il, qu'est-ce qui compte pour lui ?", "どのように振る舞い、何を大切にしていますか？"),
        ProfileSection.Story => T(
            "Was dürfen andere über ihre Vergangenheit wissen?", "What may others know about their past?",
            "Que peut-on savoir de son passé ?", "過去について、他の人が知っていてもよいことは？"),
        _ => "?",
    };

    public static string FieldFull(int percent) => T(
        $"{percent} % voll", $"{percent}% full", $"Rempli à {percent} %", $"{percent}% 使用中");

    public static string GlancesHeading => T("Auf einen Blick", "At a glance", "En un coup d'œil", "ひと目で");

    public static string GlancesHint => T(
        "Was jeder sofort bemerkt: eine Narbe, ein Duft, ein auffälliges Schwert. Erscheint auch am Mauszeiger.",
        "What everyone notices at once: a scar, a scent, a striking sword. Also shown at the mouse pointer.",
        "Ce que chacun remarque aussitôt : une cicatrice, un parfum, une épée singulière. Affiché aussi au survol.",
        "傷跡、香り、目を引く剣など、誰もがすぐ気づくこと。マウスオーバー時にも表示されます。");

    public static string AddGlance(int count, int most) => T(
        $"Hinzufügen ({count}/{most})", $"Add ({count}/{most})", $"Ajouter ({count}/{most})", $"追加 ({count}/{most})");

    public static string RemoveGlance => T("Entfernen", "Remove", "Retirer", "削除");

    public static string ChooseIcon => T("Symbol wählen", "Choose an icon", "Choisir une icône", "アイコンを選択");

    public static string GlanceTitleHint => T("Kurz, etwa: Narbe", "Short, e.g. Scar", "Court, ex. : Cicatrice", "短く（例：傷跡）");

    public static string GlanceTextHint => T(
        "Was man dabei bemerkt", "What people notice about it", "Ce que l'on remarque", "気づくこと");

    public static string TraitsHeading => T("Wesenszüge", "Traits", "Traits de caractère", "性格の傾向");

    public static string TraitsHint => T(
        "Klick auf den Balken oder zieh den Punkt. Steht er in der Mitte, erscheint der Wesenszug nicht im Profil.",
        "Click the bar or drag the dot. While it sits in the middle, the trait does not appear in the profile.",
        "Cliquez sur la barre ou faites glisser le point. Au milieu, le trait n'apparaît pas dans le profil.",
        "バーをクリックするか、点をドラッグしてください。中央のままの項目は表示されません。");

    public static string TraitLeft(ProfileTrait trait) => trait switch
    {
        ProfileTrait.Order => T("Gesetzestreu", "Lawful", "Loyal", "秩序的"),
        ProfileTrait.Sociability => T("Gesellig", "Sociable", "Sociable", "社交的"),
        ProfileTrait.Forgiveness => T("Vergebend", "Forgiving", "Indulgent", "寛容"),
        ProfileTrait.Selflessness => T("Selbstlos", "Selfless", "Altruiste", "利他的"),
        ProfileTrait.Honesty => T("Ehrlich", "Honest", "Honnête", "正直"),
        ProfileTrait.Gentleness => T("Sanft", "Gentle", "Doux", "温和"),
        ProfileTrait.Reason => T("Vernünftig", "Rational", "Rationnel", "理性的"),
        ProfileTrait.Caution => T("Vorsichtig", "Cautious", "Prudent", "慎重"),
        ProfileTrait.Restraint => T("Enthaltsam", "Ascetic", "Ascète", "禁欲的"),
        ProfileTrait.Courage => T("Mutig", "Brave", "Courageux", "勇敢"),
        _ => "?",
    };

    public static string TraitRight(ProfileTrait trait) => trait switch
    {
        ProfileTrait.Order => T("Chaotisch", "Chaotic", "Chaotique", "混沌"),
        ProfileTrait.Sociability => T("Eigenbrötlerisch", "Reclusive", "Solitaire", "孤独を好む"),
        ProfileTrait.Forgiveness => T("Rachsüchtig", "Vindictive", "Rancunier", "執念深い"),
        ProfileTrait.Selflessness => T("Selbstsüchtig", "Selfish", "Égoïste", "利己的"),
        ProfileTrait.Honesty => T("Verlogen", "Deceitful", "Trompeur", "嘘つき"),
        ProfileTrait.Gentleness => T("Brutal", "Brutal", "Brutal", "残忍"),
        ProfileTrait.Reason => T("Abergläubisch", "Superstitious", "Superstitieux", "迷信的"),
        ProfileTrait.Caution => T("Impulsiv", "Impulsive", "Impulsif", "衝動的"),
        ProfileTrait.Restraint => T("Genießerisch", "Indulgent", "Bon vivant", "享楽的"),
        ProfileTrait.Courage => T("Ängstlich", "Timid", "Craintif", "臆病"),
        _ => "?",
    };

    // Das Verzeichnis
    public static string AddProfileHeading => T("Profil aufnehmen", "Add a profile", "Ajouter un profil", "プロフィールを追加");

    public static string PasteCodeLabel => T("Profilcode erhalten?", "Got a profile code?", "Vous avez reçu un code ?", "コードを受け取りましたか？");

    public static string PasteCodeHint => T(
        "Kopiere den ganzen Text mit dem Code, er beginnt mit RPC1-, und klick auf den Knopf.",
        "Copy the whole text with the code, it starts with RPC1-, and click the button.",
        "Copiez tout le texte contenant le code, qui commence par RPC1-, puis cliquez sur le bouton.",
        "RPC1-で始まるコードを含むテキスト全体をコピーして、ボタンを押してください。");

    public static string PasteCode => T(
        "Aus der Zwischenablage", "From the clipboard", "Depuis le presse-papiers", "クリップボードから");

    public static string CodeProblem(ProfileCodeProblem problem) => problem switch
    {
        ProfileCodeProblem.Missing => T(
            "In der Zwischenablage steht kein Profilcode.", "There is no profile code in the clipboard.",
            "Le presse-papiers ne contient aucun code de profil.", "クリップボードにプロフィールコードがありません。"),
        ProfileCodeProblem.Incomplete => T(
            "Dem Code fehlt das Ende, er schließt mit einem Punkt. Kopiere ihn noch einmal ganz.",
            "The end of the code is missing, it closes with a full stop. Copy all of it again.",
            "Il manque la fin du code, qui se termine par un point. Copiez-le de nouveau en entier.",
            "コードの末尾（ピリオド）が欠けています。もう一度全体をコピーしてください。"),
        ProfileCodeProblem.TooNew => T(
            "Der Code stammt aus einer neueren Version. Aktualisiere RP Companion.",
            "The code comes from a newer version. Please update RP Companion.",
            "Le code provient d'une version plus récente. Mettez RP Companion à jour.",
            "新しいバージョンのコードです。RP Companionを更新してください。"),
        _ => T(
            "Der Code ist beschädigt. Lass ihn dir noch einmal schicken.", "The code is damaged. Ask for it again.",
            "Le code est endommagé. Demandez-le de nouveau.", "コードが破損しています。もう一度送ってもらってください。"),
    };

    public static string OfferCheckSender => T(
        "Prüf, ob der Code wirklich von dieser Person kommt. Das Plugin kann das nicht erkennen.",
        "Check that the code really comes from this person. The plugin cannot tell.",
        "Vérifiez que le code vient bien de cette personne. Le plugin ne peut pas le savoir.",
        "本当に本人から届いたコードか確認してください。プラグインでは判別できません。");

    public static string OfferReplaces => T(
        "Ersetzt das Profil, das du schon hast. Deine Notizen bleiben.",
        "Replaces the profile you already have. Your notes stay.",
        "Remplace le profil que vous avez déjà. Vos notes sont conservées.",
        "既にあるプロフィールを置き換えます。メモは残ります。");

    public static string OfferIsOwn => T(
        "Das ist ein Profil deines eigenen Charakters. Es kommt zu deinen dazu.",
        "This is a profile of your own character. It is added to yours.",
        "C'est un profil de votre propre personnage. Il s'ajoute aux vôtres.",
        "自分のキャラクターのプロフィールです。自分の一覧に追加されます。");

    public static string TakeProfile => T("Übernehmen", "Add", "Ajouter", "追加する");

    public static string TakeAsOwn => T("Als eigenes Profil", "Add to my profiles", "Ajouter à mes profils", "自分のプロフィールに追加");

    public static string DiscardProfile => T("Verwerfen", "Discard", "Abandonner", "破棄");

    public static string DirectoryHeading => T("Bekannte Personen", "People you know", "Personnes connues", "知っている人");

    public static string DirectoryEmpty => T(
        "Noch niemand. Hier erscheint, wessen Profil du aufnimmst oder zu wem du dir etwas notierst.",
        "Nobody yet. People appear here once you add their profile or make a note about them.",
        "Encore personne. Apparaissent ici ceux dont vous ajoutez le profil ou sur qui vous prenez des notes.",
        "まだ誰もいません。プロフィールを追加するかメモを書くと、ここに表示されます。");

    public static string SearchPeople => T("Suchen", "Search", "Rechercher", "検索");

    public static string OnlyNotes => T("nur Notizen", "notes only", "notes seulement", "メモのみ");

    public static string ForgetHint => T(
        "Klick: ansehen. Strg + Rechtsklick: samt Notizen löschen.",
        "Click: view. Ctrl + right-click: delete including notes.",
        "Clic : voir. Ctrl + clic droit : supprimer, notes comprises.",
        "クリック：表示　Ctrl＋右クリック：メモごと削除");

    public static string InGameHeading => T("Im Spiel", "In the game", "En jeu", "ゲーム内");

    public static string ShowProfileTip => T(
        "Profil am Mauszeiger", "Profile at the mouse pointer", "Profil au survol", "マウスオーバーでプロフィール表示");

    public static string ShowProfileTipHint => T(
        "Zeigt das Wichtigste, wenn du mit der Maus auf jemanden aus deinem Verzeichnis zeigst.",
        "Shows the essentials when you point at someone from your directory.",
        "Affiche l'essentiel quand vous survolez quelqu'un de votre annuaire.",
        "名簿にいる人にマウスを合わせると、要点を表示します。");

    public static string ShowRpNames => T(
        "RP-Namen im Chat", "RP names in the chat", "Noms RP dans le chat", "チャットにRP名を表示");

    public static string ShowRpNamesHint => T(
        "Zeigt im Verlauf den Namen und die Farbe aus dem Profil statt des Charakternamens.",
        "Shows the name and colour from the profile in the chat history instead of the character's name.",
        "Affiche dans l'historique le nom et la couleur du profil au lieu du nom du personnage.",
        "履歴に、キャラクター名の代わりにプロフィールの名前と色を表示します。");

    public static string ProfileInGameMenu => T(
        "Eintrag im Menü des Spiels", "Entry in the game's menu", "Entrée dans le menu du jeu", "ゲームのメニューに追加");

    public static string ProfileInGameMenuHint => T(
        "Im Menü nach einem Rechtsklick auf Spieler steht dann \"RP-Profil\".",
        "Right-clicking a player then offers \"RP profile\".",
        "Un clic droit sur un joueur propose alors « Profil RP ».",
        "プレイヤーを右クリックしたメニューに「RPプロフィール」が表示されます。");
}
