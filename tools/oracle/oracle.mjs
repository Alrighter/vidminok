import { createRequire } from 'node:module';
import { closeSync, openSync, readFileSync, writeSync } from 'node:fs';
import { join } from 'node:path';

const shevchenko = createRequire(import.meta.url)('shevchenko');
const [upstream, output, shard = '0', shards = '1', step = '1'] = process.argv.slice(2);
const read = (path) => readFileSync(join(upstream, 'src', path), 'utf8');
const title = (word) => word.replace(/(^|-)(.)/g, (_, dash, letter) => dash + letter.toUpperCase());

const familyNames = read('anthroponym-declension/family-name-classifier/data/family-names.csv')
  .split(/\r?\n/).slice(1).filter(Boolean);
const givenNames = Object.keys(JSON.parse(read('gender-detection/data/given-names-genders.json')));
const people = JSON.parse(read('anthroponym-declension/anthroponym-inflector.test-data.json'))
  .map((person) => person.grammaticalCases.nominative.split(' '));
const ordinals = JSON.parse(read('ordinal-numeral-declension/ordinal-numeral-declension.test-data.json'))
  .map((ordinal) => ordinal.grammaticalCases.nominative);

const names = [];
for (const name of familyNames) names.push([null, null, title(name)]);
for (const name of givenNames) names.push([title(name), null, null], [name.toUpperCase(), null, name.toUpperCase()]);
for (const [family, given, patronymic] of people) {
  names.push([given, patronymic, family], [given.toUpperCase(), patronymic.toUpperCase(), family.toUpperCase()]);
  names.push([given.toLowerCase(), patronymic.toLowerCase(), family.toLowerCase()]);
  names.push([given.normalize('NFD'), patronymic.normalize('NFD'), family.normalize('NFD')]);
}
for (let i = 0; i + 1 < familyNames.length; i += 10) {
  const [first, second] = [familyNames[i], familyNames[i + 1]];
  names.push([null, null, `${title(first)}-${title(second)}`], [null, null, `${first}-${second}`.toUpperCase()]);
}
for (const word of ordinals) names.push([word, word, word], [null, null, `12-${word}`], [null, null, `${word}-${word}`]);
for (const word of ['', '-', '--', '-а', 'а-', 'Й', 'Я', 'Ля', 'Smith', 'Wójcik', 'О’Коннор', "Лук'яненко", 'Лукʼяненко', 'Лук`яненко',
  'Дем’ян', 'ДеМченко', 'дЕМЧЕНКО', 'мак-Доналд', 'Нечуй-Левицький', 'Драй-Хмара', 'Кос-Анатольський', 'Іваненко ', ' Іваненко', 'Іваненко\n',
  'Коваль\n', 'Коваль\r', 'Іва\nненко', 'Косач\u2028', 'Ан\nна', 'Білий\n', '\nВелика', 'Тара\u2028ненка', '٣-й', '3-й', '3й', '1-ша рота', 'фон дер Ляєн', 'Ибн-Сина', 'Ёлкина', 'Ы', '🙂', 'Іван🙂', 'ґудзь', 'ҐУДЗЬ'])
  names.push([word, word, word]);

const cases = ['inNominative', 'inGenitive', 'inDative', 'inAccusative', 'inInstrumental', 'inLocative', 'inVocative'];
const file = openSync(output, 'w');
let lines = [];
for (let i = Number(shard) * Number(step); i < names.length; i += Number(shards) * Number(step)) {
  const [givenName, patronymicName, familyName] = names[i];
  const input = Object.fromEntries(Object.entries({ givenName, patronymicName, familyName }).filter(([, value]) => value != null));
  const forms = [];
  for (const gender of ['masculine', 'feminine'])
    for (const grammaticalCase of cases) {
      const form = await shevchenko[grammaticalCase]({ gender, ...input });
      forms.push([form.givenName ?? null, form.patronymicName ?? null, form.familyName ?? null]);
    }
  lines.push(JSON.stringify({ name: names[i], gender: await shevchenko.detectGender(input), forms }));
  if (lines.length === 1000) { writeSync(file, lines.join('\n') + '\n'); lines = []; }
}
if (lines.length) writeSync(file, lines.join('\n') + '\n');
closeSync(file);
