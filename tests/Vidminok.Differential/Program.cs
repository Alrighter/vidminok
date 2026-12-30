using System.Text;
using System.Text.Json;
using Vidminok;

Console.OutputEncoding = Encoding.UTF8;
if (args.Length == 0)
{
    Console.Error.WriteLine("Usage: Vidminok.Differential <oracle.jsonl>...");
    return 2;
}

int names = 0, forms = 0, genders = 0, different = 0;
Parallel.ForEach(args.SelectMany(File.ReadLines), line =>
{
    using var document = JsonDocument.Parse(line);
    var row = document.RootElement;
    var name = Read(row.GetProperty("name"));
    Interlocked.Increment(ref names);

    var expectedGender = row.GetProperty("gender").GetString();
    var actualGender = name.DetectGender()?.ToString().ToLowerInvariant();
    Interlocked.Increment(ref genders);
    if (expectedGender != actualGender) Report(name, "gender", expectedGender, actualGender);

    var index = 0;
    foreach (var form in row.GetProperty("forms").EnumerateArray())
    {
        var gender = index < 7 ? Gender.Masculine : Gender.Feminine;
        var grammaticalCase = (GrammaticalCase)(index++ % 7);
        var expected = Read(form);
        var actual = name.In(grammaticalCase, gender);
        Interlocked.Add(ref forms, new[] { name.GivenName, name.PatronymicName, name.FamilyName }.Count(part => part != null));
        if (actual != expected) Report(name, $"{grammaticalCase} {gender}", Show(expected), Show(actual));
    }
    if (index != 14) throw new InvalidDataException($"{Show(name)} has {index} forms.");
});

Console.WriteLine($"{names} names, {forms} forms, {genders} genders, {different} differences, {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
return different == 0 && names > 0 ? 0 : 1;

void Report(PersonName name, string what, string? expected, string? actual)
{
    if (Interlocked.Increment(ref different) <= 30) Console.WriteLine($"{Show(name)} {what}: expected {expected ?? "null"}, got {actual ?? "null"}");
}

static string Show(PersonName name) => JsonSerializer.Serialize(new[] { name.GivenName, name.PatronymicName, name.FamilyName }, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

static PersonName Read(JsonElement parts) => new(parts[0].GetString(), parts[1].GetString(), parts[2].GetString());
