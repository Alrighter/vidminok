using System.Text;

namespace Vidminok;

static class Inflector
{
    const string Vowels = "аоуеиіяюєїАОУЕИІЯЮЄЇ";

    public static string? GivenName(string? name, GrammaticalCase grammaticalCase, Gender gender) =>
        Inflect(name, (part, _) => Rules.Apply(part, grammaticalCase, gender, WordClass.Noun, NameParts.Given));

    public static string? PatronymicName(string? name, GrammaticalCase grammaticalCase, Gender gender) =>
        Inflect(name, (part, _) => Rules.Apply(part, grammaticalCase, gender, null, NameParts.Patronymic, strict: true));

    public static string? FamilyName(string? name, GrammaticalCase grammaticalCase, Gender gender) =>
        Inflect(name, (part, isLast) =>
            !isLast && part.Count(letter => Vowels.IndexOf(letter) >= 0) == 1 ? part
            : Rules.Apply(part, grammaticalCase, gender, IsUncertain(part, gender) ? FamilyNameClassifier.Classify(part) : null, NameParts.Family));

    static string? Inflect(string? name, Func<string, bool, string> inflect)
    {
        if (string.IsNullOrEmpty(name)) return name;
        var parts = new List<string>();
        foreach (var part in Letters.Compose(name!).Split('-'))
        {
            if (parts.Count > 0 && parts[parts.Count - 1] is { Length: > 0 } previous && previous[previous.Length - 1] is >= '0' and <= '9')
                parts[parts.Count - 1] = $"{previous}-{part}";
            else parts.Add(part);
        }
        var result = new StringBuilder(name!.Length + 8);
        for (var i = 0; i < parts.Count; i++)
        {
            if (i > 0) result.Append('-');
            result.Append(inflect(parts[i], i == parts.Count - 1));
        }
        return result.ToString();
    }

    static bool IsUncertain(string name, Gender gender)
    {
        if (name.Length == 0) return false;
        var last = char.ToLowerInvariant(name[name.Length - 1]);
        if (gender == Gender.Feminine)
            return last is 'а' or 'я' && name[0] is not (>= '0' and <= '9') && !name.Any(Letters.IsLineBreak);
        if (name.Length < 2) return false;
        var previous = char.ToLowerInvariant(name[name.Length - 2]);
        return last == 'й' && (previous is 'о' or 'и' or 'і') || last == 'х' && previous == 'и';
    }
}
