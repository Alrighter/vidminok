using System.Text.RegularExpressions;

namespace Vidminok;

static partial class GenderDetector
{
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    static readonly Lazy<(Regex Masculine, Regex Feminine)> givenNames = new(() => (new Regex(MasculineGivenName, Options), new Regex(FeminineGivenName, Options)));
    static readonly Lazy<(Regex Masculine, Regex Feminine)> patronymicNames = new(() => (new Regex(MasculinePatronymicName, Options), new Regex(FemininePatronymicName, Options)));

    public static Gender? Detect(string? givenName, string? patronymicName) =>
        !string.IsNullOrEmpty(patronymicName) ? Detect(patronymicName!, patronymicNames.Value)
        : !string.IsNullOrEmpty(givenName) ? Detect(givenName!, givenNames.Value)
        : null;

    static Gender? Detect(string name, (Regex Masculine, Regex Feminine) patterns)
    {
        var word = Letters.Compose(name).ToLowerInvariant();
        var masculine = patterns.Masculine.Match(word);
        var feminine = patterns.Feminine.Match(word);
        if (!masculine.Success && !feminine.Success) return null;
        return masculine.Success && (!feminine.Success || masculine.Length > feminine.Length) ? Gender.Masculine : Gender.Feminine;
    }
}
