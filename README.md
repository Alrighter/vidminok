# Vidminok

[![ci](https://github.com/Alrighter/vidminok/actions/workflows/ci.yml/badge.svg)](https://github.com/Alrighter/vidminok/actions/workflows/ci.yml)

**Відмінювання українських ПІБ для .NET.** Без залежностей, працює з Native AOT.

```csharp
using Vidminok;

var name = new PersonName("Тарас", "Григорович", "Шевченко");

name.In(GrammaticalCase.Genitive).ToString();   // Шевченка Тараса Григоровича
name.In(GrammaticalCase.Dative).FamilyName;     // Шевченку
name.In(GrammaticalCase.Vocative).GivenName;    // Тарасе
```

Це порт бібліотеки [shevchenko.js](https://github.com/tooleks/shevchenko-js) 4.0.3 на C#. Відповіді ті самі:

| Порівняння з оригіналом | |
|---|---:|
| Записів імен | 123 758 |
| Порівняних форм (2 роди, 7 відмінків) | 1 791 006 |
| Розбіжностей | **0** |

Основа перевірки: понад 100 тисяч прізвищ із корпусу оригіналу. До них додані імена, повні ПІБ, подвійні прізвища, різний регістр і навмисно дивні рядки. Порівняння йде в CI на кожен коміт на .NET 10, .NET 8 і .NET Framework 4.8.

## Встановлення

Пакета ще немає на NuGet, тому візьміть його з [останнього релізу](https://github.com/Alrighter/vidminok/releases/latest):

```sh
curl -L --create-dirs -o packages/Vidminok.0.1.0.nupkg https://github.com/Alrighter/vidminok/releases/download/v0.1.0/Vidminok.0.1.0.nupkg
dotnet nuget add source "$PWD/packages" --name vidminok
dotnet add package Vidminok
```

У Windows PowerShell 5.1 пишіть `curl.exe` замість `curl`.

Підтримуються .NET 8 і новіші, а через .NET Standard 2.0 ще й .NET Framework 4.8.

## Використання

Будь-яку частину імені можна пропустити:

```csharp
new PersonName(FamilyName: "Нечуй-Левицький").In(GrammaticalCase.Genitive, Gender.Masculine);
// FamilyName = Нечуя-Левицького
```

Рід визначається за по батькові, а без нього за імʼям:

```csharp
new PersonName("Лариса", "Петрівна", "Косач").DetectGender();   // Feminine
new PersonName(FamilyName: "Косач").DetectGender();             // null
```

Якщо рід визначити не вдалося, `In(відмінок)` кидає `InvalidOperationException`. Коли рід людини вам відомий, завжди передавайте його: `name.In(GrammaticalCase.Dative, Gender.Feminine)`.

Що треба знати:

- Імена мають бути українською і в називному відмінку, без пробілів на краях.
- Регістр літер зберігається: `ШЕВЧЕНКО` стає `ШЕВЧЕНКА`.
- Слово, для якого немає правила, повертається без змін.
- Методи синхронні й безпечні для кількох потоків.
- На ноутбуці одне повне ПІБ займає близько 30 мкс. Перший виклик довший: 18 мс, з Native AOT 2 мс.

## Помилки у відмінках

Правила мови належать оригіналу, і порт навмисно повторює їх разом із помилками. Якщо форма неправильна, перевірте її на [сайті shevchenko.js](https://shevchenko-js.tooleks.com). Помиляється так само? Напишіть [туди](https://github.com/tooleks/shevchenko-js/issues). Відповіді різні? Це помилка порту, напишіть [сюди](https://github.com/Alrighter/vidminok/issues).

Щотижня GitHub Action перевіряє, чи вийшла нова версія оригіналу. Якщо так, він оновлює дані, порівнює всі форми і відкриває pull request.

## Чого тут немає

Військових звань (для них є [розширення оригіналу](https://github.com/tooleks/shevchenko-ext-military)), посад, інших мов і визначення роду за прізвищем.

## Інші варіанти

- [shevchenko.js](https://github.com/tooleks/shevchenko-js): оригінал для JavaScript, з Docker-образом і модулем WebAssembly.
- [ShevchenkoLibrary](https://www.nuget.org/packages/ShevchenkoLibrary): інший порт на .NET, працює через ML.NET.
- [ShevchenkoJsNet](https://www.nuget.org/packages/ShevchenkoJsNet): запускає сам JavaScript у рушії V8.

## Розробка

```sh
dotnet test tests/Vidminok.Tests   # секунди
bash tools/update.sh 4.0.3         # дані оригіналу і порівняння всіх форм, потрібен Node.js, близько 2 хвилин
```

Файли `*.Data.cs` згенеровані з даних оригіналу. Їх не треба правити руками.

## In English

Vidminok declines Ukrainian personal names in .NET: all seven cases, no dependencies, Native AOT. It is a C# port of shevchenko.js 4.0.3 and gives the same answer for all 1,791,006 compared forms.

## Ліцензія

MIT. Правила, модель і словники взяті із shevchenko.js (MIT, © Oleksandr Tolochko, Tetyana Tolochko, Anna Tolochko), див. [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

Код написаний AI-асистентом під моїм керівництвом.
