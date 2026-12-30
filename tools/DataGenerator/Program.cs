using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: DataGenerator <folder of shevchenko-js> <output folder>");
    return 2;
}

var source = Path.Combine(args[0], "src");
var output = args[1];
string[] cases = ["nominative", "genitive", "dative", "accusative", "instrumental", "locative", "vocative"];

var ruleFiles = new[] { "adjective", "exception", "noun", "ordinal-numeral" }
    .Select(name => File.ReadAllText(Path.Combine(source, $"word-declension/rules/{name}-declension-rules.json")));
var macros = new Dictionary<string, string>
{
    ["[апостроф]"] = "['’ʼ]",
    ["[голосний]"] = "[аеєиіїоуюя]",
    ["[приголосний]"] = "([бвгґджзйклмнпрстфхцчшщ]|дз|дж)",
    ["[твердий_приголосний]"] = "([бвгґджзклмнпрстфхцчшщ]|дз|дж)",
    ["[губний_приголосний]"] = "[бпвмф]",
};
var rules = ruleFiles
    .Select(text => macros.Aggregate(text, (result, macro) => result.Replace(macro.Key, macro.Value)))
    .SelectMany(text => JsonDocument.Parse(text).RootElement.EnumerateArray())
    .OrderByDescending(rule => rule.GetProperty("priority").GetInt32())
    .ToArray();

var code = new StringBuilder("namespace Vidminok;\n\nstatic partial class Rules\n{\n    static readonly Rule[] All =\n    [\n");
foreach (var rule in rules)
{
    var pattern = rule.GetProperty("pattern");
    var commands = cases.Select(name => Commands(rule.GetProperty("grammaticalCases").GetProperty(name)));
    code.Append($"        new({rule.GetProperty("priority").GetInt32()}, WordClass.{Pascal(rule.GetProperty("wordClass").GetString()!)}, ")
        .Append($"{Flags("Genders", rule.GetProperty("gender"), Pascal)}, {Flags("NameParts", rule.GetProperty("applicationType"), text => Pascal(text.Replace("Name", "")))}, ")
        .Append($"{Literal(Pattern(pattern.GetProperty("find").GetString()!))}, {Literal(Pattern(pattern.GetProperty("modify").GetString()!))}, ")
        .Append($"[{string.Join(", ", commands)}]),\n");
}
Write("Rules.Data.cs", code.Append("    ];\n}\n"));

using var bundle = JsonDocument.Parse(File.ReadAllText(Path.Combine(source, "anthroponym-declension/family-name-classifier/artifacts/model.bundle.json")));
var weights = MemoryMarshal.Cast<byte, float>(bundle.RootElement.GetProperty("weightData").GetBytesFromBase64()).ToArray();
var shapes = bundle.RootElement.GetProperty("weightSpecs").EnumerateArray()
    .Select(spec => string.Join("x", spec.GetProperty("shape").EnumerateArray().Select(size => size.GetInt32()))).ToArray();
string[] knownShapes = ["34x16", "16x16", "16x16", "16", "16x1", "1"];
if (!shapes.SequenceEqual(knownShapes)) throw new InvalidDataException($"The model has a new shape: {string.Join(", ", shapes)}.");
using var known = JsonDocument.Parse(File.ReadAllText(Path.Combine(source, "anthroponym-declension/family-name-classifier/cache/incorrect-predictions.json")));
var exceptions = known.RootElement.EnumerateObject().ToLookup(word => word.Value.GetString(), word => word.Name);
code = new StringBuilder("namespace Vidminok;\n\nstatic partial class FamilyNameClassifier\n{\n");
var offset = 0;
foreach (var (name, size) in new[] { ("Embeddings", 544), ("Kernel", 256), ("RecurrentKernel", 256), ("Bias", 16), ("DenseKernel", 16), ("DenseBias", 1) })
{
    code.Append($"    static readonly float[] {name} =\n    [\n");
    foreach (var row in weights.Skip(offset).Take(size).Chunk(16)) code.Append($"        {string.Join(", ", row.Select(value => $"{value:R}f"))},\n");
    code.Append("    ];\n\n");
    offset += size;
}
if (offset != weights.Length) throw new InvalidDataException("The model has a new number of weights.");
Write("FamilyNameClassifier.Data.cs", code
    .Append($"    const string NounExceptions = {Literal(string.Join(' ', exceptions["noun"]))};\n\n")
    .Append($"    const string AdjectiveExceptions = {Literal(string.Join(' ', exceptions["adjective"]))};\n}}\n"));

code = new StringBuilder("namespace Vidminok;\n\nstatic partial class GenderDetector\n{\n");
foreach (var (file, name) in new[] { ("given-name", "GivenName"), ("patronymic-name", "PatronymicName") })
{
    using var genders = JsonDocument.Parse(File.ReadAllText(Path.Combine(source, $"gender-detection/artifacts/{file}-rules.json")));
    foreach (var gender in new[] { "masculine", "feminine" })
        code.Append($"    const string {Pascal(gender)}{name} = {Literal(Pattern(genders.RootElement.GetProperty(gender).GetString()!))};\n");
}
Write("GenderDetector.Data.cs", code.Append("}\n"));
Console.WriteLine($"{rules.Length} rules, {weights.Length} weights, {exceptions.Sum(group => group.Count())} exceptions");
return 0;

void Write(string file, StringBuilder text) => File.WriteAllText(Path.Combine(output, file), text.ToString());

static string Commands(JsonElement variants)
{
    if (variants.GetArrayLength() == 0) return "null";
    var steps = variants[0].EnumerateObject().ToDictionary(step => int.Parse(step.Name), step => step.Value);
    if (steps.Count == 0) return "\"\"";
    return Literal(string.Join('|', Enumerable.Range(0, steps.Keys.Max() + 1).Select(i => !steps.TryGetValue(i, out var step) ? ""
        : (step.GetProperty("action").GetString() switch { "append" => "+", "replace" => "=", var action => throw new InvalidDataException($"New action {action}.") }) + step.GetProperty("value").GetString())));
}

static string Pattern(string pattern)
{
    var result = new StringBuilder();
    var inClass = false;
    for (var i = 0; i < pattern.Length; i++)
    {
        var letter = pattern[i];
        if (letter == '\\')
        {
            var escaped = pattern[++i];
            result.Append(escaped switch
            {
                'd' => inClass ? "0-9" : "[0-9]",
                's' or 'S' when inClass => $"\\{escaped}",
                _ => throw new InvalidDataException($"New escape \\{escaped} in {pattern}."),
            });
            continue;
        }
        if (letter == '[') inClass = true;
        else if (letter == ']') inClass = false;
        result.Append(letter switch
        {
            '$' when !inClass => "\\z",
            '.' when !inClass => "[^\\n\\r\\u2028\\u2029]",
            _ => letter.ToString(),
        });
    }
    return result.ToString();
}

static string Flags(string type, JsonElement values, Func<string, string> name) =>
    values.GetArrayLength() == 0 ? $"{type}.{(type == "NameParts" ? "Any" : "None")}"
    : string.Join(" | ", values.EnumerateArray().Select(value => $"{type}.{name(value.GetString()!)}"));

static string Pascal(string text) => char.ToUpperInvariant(text[0]) + text[1..];

static string Literal(string text) => $"\"{text.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";
