using System.Text;

namespace Vidminok;

static class Letters
{
    public static bool IsLineBreak(char letter) => letter is '\n' or '\r' or '\u2028' or '\u2029';

    public static string Compose(string text)
    {
        var composed = text.Normalize(NormalizationForm.FormC);
        return composed.IndexOfAny(['\u0306', '\u0308']) < 0 ? composed : composed
            .Replace("и\u0306", "й").Replace("И\u0306", "Й")
            .Replace("і\u0308", "ї").Replace("І\u0308", "Ї");
    }

    public static string CopyCase(string template, string word)
    {
        var result = word.ToCharArray();
        for (var i = 0; i < result.Length; i++)
        {
            var letter = template[Math.Min(i, template.Length - 1)];
            result[i] = letter == char.ToLowerInvariant(letter) ? char.ToLowerInvariant(result[i])
                : letter == char.ToUpperInvariant(letter) ? char.ToUpperInvariant(result[i])
                : result[i];
        }
        return new string(result);
    }
}
