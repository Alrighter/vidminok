using System.Text;
using System.Text.RegularExpressions;

namespace Vidminok;

enum WordClass { Noun, Adjective }

[Flags]
enum NameParts { Any = 0, Given = 1, Patronymic = 2, Family = 4 }

[Flags]
enum Genders { None = 0, Masculine = 1, Feminine = 2 }

sealed class Rule(int priority, WordClass wordClass, Genders genders, NameParts parts, string find, string modify, string?[] commands)
{
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    readonly Lazy<Regex> find = new(() => new Regex(find, Options));
    readonly Lazy<Regex> modify = new(() => new Regex(modify, Options));

    public int Priority => priority;
    public WordClass WordClass => wordClass;
    public Genders Genders => genders;
    public NameParts Parts => parts;

    public bool Matches(string word) => find.Value.IsMatch(word);

    public string Apply(string word, GrammaticalCase grammaticalCase)
    {
        if (commands[(int)grammaticalCase] is not { } command) return word;
        var steps = command.Split('|');
        return Letters.CopyCase(word, modify.Value.Replace(word, match =>
        {
            var result = new StringBuilder();
            for (var i = 1; i < match.Groups.Count; i++)
            {
                var step = i <= steps.Length ? steps[i - 1] : "";
                if (step.Length == 0) result.Append(match.Groups[i].Value);
                else if (step[0] == '+') result.Append(match.Groups[i].Value).Append(step, 1, step.Length - 1);
                else result.Append(step, 1, step.Length - 1);
            }
            return result.ToString();
        }));
    }
}

static partial class Rules
{
    public static string Apply(string word, GrammaticalCase grammaticalCase, Gender gender, WordClass? wordClass, NameParts part, bool strict = false)
    {
        var wanted = gender == Gender.Masculine ? Genders.Masculine : Genders.Feminine;
        Rule? found = null;
        foreach (var rule in All)
        {
            if (found != null && rule.Priority < found.Priority) break;
            var special = (rule.Parts & part) != 0;
            if (found != null && !special) continue;
            if ((rule.Genders & wanted) == 0 || !special && (strict || rule.Parts != NameParts.Any)) continue;
            if (wordClass != null && rule.WordClass != wordClass) continue;
            if (!rule.Matches(word)) continue;
            found = rule;
            if (special) break;
        }
        return found?.Apply(word, grammaticalCase) ?? word;
    }
}
