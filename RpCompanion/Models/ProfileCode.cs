using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RpCompanion.Models;

/// <summary>Ein weitergegebenes Profil und zu wem es gehört.</summary>
/// <param name="Name">Name des Charakters im Spiel.</param>
/// <param name="Date">Der Tag, an dem der Code entstand.</param>
public sealed record SharedProfile(string Name, string World, DateOnly Date, CharacterProfile Profile);

/// <summary>Warum sich ein Code nicht lesen lässt.</summary>
public enum ProfileCodeProblem
{
    None,

    /// <summary>In dem Text steckt gar keiner.</summary>
    Missing,

    /// <summary>Das Ende fehlt, meist nicht ganz kopiert.</summary>
    Incomplete,
    Damaged,

    /// <summary>Aus einer neueren Version des Plugins.</summary>
    TooNew,
}

/// <summary>
/// Ein Profil als kopierbarer Text. FFXIV hat keinen Kanal, über den Plugins sich unbemerkt
/// austauschen könnten; so geht es über Discord oder jeden anderen Weg, auf dem man Text schickt.
/// </summary>
public static partial class ProfileCode
{
    private const int Version = 1;

    // Der Punkt zeigt, dass nichts fehlt.
    private const char End = '.';

    // Ein volles Profil auf Japanisch bleibt weit darunter. Wer mehr schickt, führt etwas im Schilde.
    private const int MaxCodeLength = 100_000;
    private const int MaxJsonBytes = 200_000;

    public static string Write(SharedProfile shared)
    {
        var json = new JObject
        {
            ["owner"] = shared.Name,
            ["world"] = shared.World,
            ["date"] = shared.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["profile"] = ProfileJson.Write(shared.Profile),
        };

        using var packed = new MemoryStream();
        using (var brotli = new BrotliStream(packed, CompressionLevel.SmallestSize, leaveOpen: true))
            brotli.Write(Encoding.UTF8.GetBytes(json.ToString(Formatting.None)));

        // Das übliche Base64 und nicht die Fassung für Webadressen: Deren Unterstriche hielte
        // Discord für Kursivschrift.
        return $"RPC{Version}-{Convert.ToBase64String(packed.ToArray()).TrimEnd('=')}{End}";
    }

    /// <summary>Liest den Code aus einem Text; davor, dahinter und dazwischen darf Leerraum oder anderes stehen.</summary>
    public static (SharedProfile? Profile, ProfileCodeProblem Problem) Read(string? text)
    {
        var start = Start().Match(text ??= string.Empty);
        if (!start.Success)
            return (null, ProfileCodeProblem.Missing);

        if (int.Parse(start.Groups[1].ValueSpan, CultureInfo.InvariantCulture) > Version)
            return (null, ProfileCodeProblem.TooNew);

        var code = new StringBuilder();
        var complete = false;
        foreach (var letter in text.AsSpan(start.Index + start.Length))
        {
            if (letter == End)
            {
                complete = true;
                break;
            }

            // Lange Nachrichten bekommen unterwegs Umbrüche oder unsichtbare Zeichen.
            if (char.IsWhiteSpace(letter) || char.GetUnicodeCategory(letter) == UnicodeCategory.Format)
                continue;

            if (code.Length >= MaxCodeLength)
                return (null, ProfileCodeProblem.Damaged);

            code.Append(letter);
        }

        if (!complete)
            return (null, ProfileCodeProblem.Incomplete);

        return Unpack(code.Append('=', (4 - code.Length % 4) % 4).ToString()) is { } profile
            ? (profile, ProfileCodeProblem.None)
            : (null, ProfileCodeProblem.Damaged);
    }

    private static SharedProfile? Unpack(string base64)
    {
        try
        {
            using var brotli = new BrotliStream(new MemoryStream(Convert.FromBase64String(base64)), CompressionMode.Decompress);

            // Winzige Daten können sich zu riesigen entpacken, deshalb ist hier Schluss.
            var bytes = new byte[MaxJsonBytes + 1];
            var length = brotli.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
            if (length > MaxJsonBytes)
                return null;

            using var reader = new JsonTextReader(new StringReader(Encoding.UTF8.GetString(bytes, 0, length)))
            {
                MaxDepth = 8,
                DateParseHandling = DateParseHandling.None,
            };
            var json = JObject.Load(reader);
            var name = ProfileJson.Text(json, "owner", KnownPerson.NameLimit);
            var world = ProfileJson.Text(json, "world", KnownPerson.NameLimit);
            if (name.Length == 0 || world.Length == 0 || json["profile"] is not JObject profile)
                return null;

            return new SharedProfile(name, world, KnownPerson.ReadDate(json, "date") ?? default, ProfileJson.Read(profile));
        }
        catch (Exception ex) when (ex is FormatException or InvalidDataException or InvalidOperationException or JsonException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"RPC(\d{1,4})-")]
    private static partial Regex Start();
}
