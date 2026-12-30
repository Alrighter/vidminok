using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Vidminok.Tests;

public class PersonNameTests
{
    static readonly PersonName shevchenko = new("Тарас", "Григорович", "Шевченко");

    [Theory]
    [InlineData(GrammaticalCase.Nominative, "Шевченко Тарас Григорович")]
    [InlineData(GrammaticalCase.Genitive, "Шевченка Тараса Григоровича")]
    [InlineData(GrammaticalCase.Dative, "Шевченку Тарасу Григоровичу")]
    [InlineData(GrammaticalCase.Accusative, "Шевченка Тараса Григоровича")]
    [InlineData(GrammaticalCase.Instrumental, "Шевченком Тарасом Григоровичем")]
    [InlineData(GrammaticalCase.Locative, "Шевченкові Тарасові Григоровичу")]
    [InlineData(GrammaticalCase.Vocative, "Шевченку Тарасе Григоровичу")]
    public void Every_case(GrammaticalCase grammaticalCase, string expected)
    {
        Assert.Equal(expected, shevchenko.In(grammaticalCase, Gender.Masculine).ToString());
        Assert.Equal(expected, shevchenko.In(grammaticalCase).ToString());
    }

    public static TheoryData<string, Gender, GrammaticalCase, string> People()
    {
        var data = new TheoryData<string, Gender, GrammaticalCase, string>();
        using var people = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "people.json")));
        foreach (var person in people.RootElement.EnumerateArray())
        {
            var gender = Enum.Parse<Gender>(person.GetProperty("gender").GetString()!, ignoreCase: true);
            var forms = person.GetProperty("grammaticalCases");
            foreach (var grammaticalCase in Enum.GetValues<GrammaticalCase>())
                data.Add(forms.GetProperty("nominative").GetString()!, gender, grammaticalCase, forms.GetProperty(grammaticalCase.ToString().ToLowerInvariant()).GetString()!);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(People))]
    public void Examples_of_the_original(string nominative, Gender gender, GrammaticalCase grammaticalCase, string expected)
    {
        var parts = nominative.Split(' ');
        Assert.Equal(expected, new PersonName(parts[1], parts[2], parts[0]).In(grammaticalCase, gender).ToString());
    }

    [Theory]
    [InlineData("Нечуй-Левицький", "Нечуя-Левицького")]
    [InlineData("Драй-Хмара", "Драй-Хмари")]
    [InlineData("ШЕВЧЕНКО", "ШЕВЧЕНКА")]
    [InlineData("Лук'яненко", "Лук'яненка")]
    [InlineData("Лук’яненко", "Лук’яненка")]
    [InlineData("Smith", "Smith")]
    [InlineData("", "")]
    public void Family_names(string nominative, string genitive) =>
        Assert.Equal(genitive, new PersonName(FamilyName: nominative).In(GrammaticalCase.Genitive, Gender.Masculine).FamilyName);

    [Fact]
    public void Missing_parts_stay_missing()
    {
        Assert.Equal(new PersonName(GivenName: "Марії"), new PersonName("Марія").In(GrammaticalCase.Genitive));
        Assert.Equal(new PersonName(), new PersonName().In(GrammaticalCase.Genitive, Gender.Feminine));
    }

    [Theory]
    [InlineData(null, "Петрівна", Gender.Feminine)]
    [InlineData("Микола", null, Gender.Masculine)]
    [InlineData("Микола", "Петрівна", Gender.Feminine)]
    [InlineData("Марія", "", Gender.Feminine)]
    [InlineData(null, null, null)]
    [InlineData("Smith", null, null)]
    public void Gender_comes_from_the_patronymic_or_the_given_name(string? givenName, string? patronymicName, Gender? expected) =>
        Assert.Equal(expected, new PersonName(givenName, patronymicName, "Косач").DetectGender());

    [Fact]
    public void Wrong_input_is_refused()
    {
        Assert.Throws<InvalidOperationException>(() => new PersonName(FamilyName: "Косач").In(GrammaticalCase.Genitive));
        Assert.Throws<ArgumentOutOfRangeException>(() => shevchenko.In((GrammaticalCase)7, Gender.Masculine));
        Assert.Throws<ArgumentOutOfRangeException>(() => shevchenko.In(GrammaticalCase.Genitive, (Gender)2));
    }

    [Fact]
    public void Decomposed_letters_work()
    {
        var name = "Білий".Normalize(NormalizationForm.FormD);
        Assert.Equal("Білого", new PersonName(FamilyName: name).In(GrammaticalCase.Genitive, Gender.Masculine).FamilyName);
        Assert.Equal("їйЇЙ", Letters.Compose("і\u0308и\u0306І\u0308И\u0306"));
    }

    [Theory]
    [InlineData("tr-TR")]
    [InlineData("uk-UA")]
    public void Culture_does_not_matter(string culture)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);
            Assert.Equal("ІВАНЕНКА ІГОРЯ", new PersonName("ІГОР", FamilyName: "ІВАНЕНКО").In(GrammaticalCase.Genitive, Gender.Masculine).ToString());
        }
        finally { CultureInfo.CurrentCulture = before; }
    }
}
