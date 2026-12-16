using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Oficina.Domain;

public static partial class Profanity
{
    private static readonly HashSet<string> Words = new string[]
    {
        "porra", "merda", "bosta", "caralho", "cacete", "puta", "puto", "putaria", "puteiro",
        "foda", "fodase", "foder", "fode", "fodeu", "fuder", "fudeu", "fodido", "fodida", "fudido", "fudida",
        "cu", "cuzao", "cuzona", "buceta", "boceta", "xoxota", "xereca", "punheta", "siririca",
        "viado", "corno", "arrombado", "arrombada", "otario", "otaria", "babaca", "idiota", "imbecil",
        "retardado", "retardada", "mongoloide", "vagabundo", "vagabunda", "desgracado", "desgracada",
        "fdp", "pqp", "vsf", "vsfd", "vtnc", "tnc", "tmnc", "vtmnc", "krl", "crl", "kct", "pnc", "prr",
        "fuck", "fucking", "fucker", "motherfucker", "shit", "bitch", "asshole", "cunt", "nigger", "nigga"
    }.Select(Squeeze).ToHashSet();

    public static bool Contains(string text) =>
        Tokens(text, swapSymbols: false).Any(IsOffensive) || Tokens(text, swapSymbols: true).Any(IsOffensive);

    private static bool IsOffensive(string word) =>
        Words.Contains(word) || (word.Length > 3 && word.EndsWith('s') && Words.Contains(word[..^1]));

    private static IEnumerable<string> Tokens(string text, bool swapSymbols)
    {
        var plain = new StringBuilder(text.Length);
        foreach (var c in text.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;
            plain.Append(swapSymbols ? Swap(c) : c);
        }

        var letters = new StringBuilder();
        foreach (var piece in Letters().Matches(plain.ToString()).Select(m => m.Value))
        {
            if (piece.Length == 1)
            {
                letters.Append(piece);
                continue;
            }
            if (letters.Length > 0)
            {
                yield return Squeeze(letters.ToString());
                letters.Clear();
            }
            yield return Squeeze(piece);
        }
        if (letters.Length > 0)
            yield return Squeeze(letters.ToString());
    }

    private static char Swap(char c) => c switch
    {
        '0' => 'o', '1' => 'i', '3' => 'e', '4' => 'a', '5' => 's', '7' => 't',
        '@' => 'a', '$' => 's', '!' => 'i',
        _ => c
    };

    private static string Squeeze(string word)
    {
        var result = new StringBuilder(word.Length);
        foreach (var c in word)
            if (result.Length == 0 || result[^1] != c)
                result.Append(c);
        return result.ToString();
    }

    [GeneratedRegex("[a-z]+")]
    private static partial Regex Letters();
}
