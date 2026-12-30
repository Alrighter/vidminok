namespace Vidminok;

/// <summary>Українські імʼя, по батькові та прізвище. Будь-яку частину можна пропустити.</summary>
/// <param name="GivenName">Імʼя.</param>
/// <param name="PatronymicName">По батькові.</param>
/// <param name="FamilyName">Прізвище.</param>
public sealed record PersonName(string? GivenName = null, string? PatronymicName = null, string? FamilyName = null)
{
    /// <summary>Ставить імʼя у відмінок. Вихідне імʼя має бути в називному відмінку.</summary>
    /// <param name="grammaticalCase">Потрібний відмінок.</param>
    /// <param name="gender">Рід людини.</param>
    /// <exception cref="ArgumentOutOfRangeException">Невідомий відмінок або рід.</exception>
    public PersonName In(GrammaticalCase grammaticalCase, Gender gender)
    {
        if (grammaticalCase is < GrammaticalCase.Nominative or > GrammaticalCase.Vocative)
            throw new ArgumentOutOfRangeException(nameof(grammaticalCase), grammaticalCase, null);
        if (gender is not (Gender.Masculine or Gender.Feminine))
            throw new ArgumentOutOfRangeException(nameof(gender), gender, null);
        return new PersonName(
            Inflector.GivenName(GivenName, grammaticalCase, gender),
            Inflector.PatronymicName(PatronymicName, grammaticalCase, gender),
            Inflector.FamilyName(FamilyName, grammaticalCase, gender));
    }

    /// <summary>Ставить імʼя у відмінок і сам визначає рід за по батькові або імʼям.</summary>
    /// <param name="grammaticalCase">Потрібний відмінок.</param>
    /// <exception cref="InvalidOperationException">Рід визначити не вдалося. Передайте його явно.</exception>
    public PersonName In(GrammaticalCase grammaticalCase) =>
        In(grammaticalCase, DetectGender() ?? throw new InvalidOperationException("The gender cannot be detected from this name. Pass it explicitly."));

    /// <summary>Визначає рід за по батькові, а без нього за імʼям. Прізвище не враховується.</summary>
    /// <returns>Рід або null, якщо визначити не вдалося.</returns>
    public Gender? DetectGender() => GenderDetector.Detect(GivenName, PatronymicName);

    /// <summary>Повертає прізвище, імʼя та по батькові через пробіл.</summary>
    public override string ToString() =>
        string.Join(" ", new[] { FamilyName, GivenName, PatronymicName }.Where(part => !string.IsNullOrEmpty(part)));
}
