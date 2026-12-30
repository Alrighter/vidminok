#!/bin/bash
set -euo pipefail
version=${1:?Usage: tools/update.sh <version of shevchenko-js>}
[[ $version =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "Not a version: $version" >&2; exit 2; }
cd "$(dirname "$0")/.."
rm -rf .upstream
git -c advice.detachedHead=false clone -q --depth 1 --branch "v$version" https://github.com/tooleks/shevchenko-js .upstream
dotnet run --project tools/DataGenerator -- .upstream src/Vidminok
cp .upstream/src/anthroponym-declension/anthroponym-inflector.test-data.json tests/Vidminok.Tests/people.json
{ printf 'Vidminok is a C# port of shevchenko.js %s (https://github.com/tooleks/shevchenko-js).\nIts declension rules, classifier weights, exception list and gender rules are included under this license:\n\n' "$version"; tr -d '\r' < .upstream/LICENSE; } > THIRD-PARTY-NOTICES.txt
echo "$version" > UPSTREAM_VERSION
(cd tools/oracle && npm install --silent --no-fund --no-audit --save-exact "shevchenko@$version")
rm -f oracle-*.jsonl
jobs=()
for shard in 0 1 2 3; do node tools/oracle/oracle.mjs .upstream "oracle-$shard.jsonl" "$shard" 4 & jobs+=($!); done
for job in "${jobs[@]}"; do wait "$job"; done
dotnet run --project tests/Vidminok.Differential -c Release -f net10.0 -- oracle-?.jsonl
