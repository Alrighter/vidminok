using System.Diagnostics;
using Vidminok;

var start = Stopwatch.GetTimestamp();
var first = new PersonName("Тарас", "Григорович", "Шевченко").In(GrammaticalCase.Genitive);
var firstCall = Stopwatch.GetElapsedTime(start);
string[] expected = ["Шевченка Тараса Григоровича", "Косач Лариси Петрівни", "Білої Марії", "Андрія"];
string[] actual =
[
    first.ToString(),
    new PersonName("Лариса", "Петрівна", "Косач").In(GrammaticalCase.Genitive).ToString(),
    new PersonName("Марія", FamilyName: "Біла").In(GrammaticalCase.Genitive).ToString(),
    new PersonName("Андрі\u0438\u0306").In(GrammaticalCase.Genitive, Gender.Masculine).ToString(),
];

PersonName[] people = [new("Тарас", "Григорович", "Шевченко"), new("Лариса", "Петрівна", "Косач"), new("Марія", "Іванівна", "Біла"), new("Петро", "Іванович", "Лисий")];
var times = new List<double>();
var length = 0;
for (var round = 0; round < 9; round++)
{
    start = Stopwatch.GetTimestamp();
    for (var i = 0; i < 4000; i++) length += people[i % 4].In(GrammaticalCase.Dative).FamilyName!.Length;
    times.Add(Stopwatch.GetElapsedTime(start).TotalMicroseconds / 4000);
}
Console.WriteLine($"first call {firstCall.TotalMilliseconds:0.0} ms, then {times.Order().ElementAt(4):0} us per full name, checksum {length}");
foreach (var (wanted, got) in expected.Zip(actual).Where(pair => pair.First != pair.Second)) Console.WriteLine($"expected {wanted}, got {got}");
return expected.SequenceEqual(actual) ? 0 : 1;
