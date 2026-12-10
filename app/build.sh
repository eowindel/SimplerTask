#!/usr/bin/env bash
# Teste puis compile SimplerTasks.exe (nécessite mono-devel).
set -euo pipefail
cd "$(dirname "$0")"

notes=$(grep -m1 -oP '^## \[\K[0-9]+\.[0-9]+\.[0-9]+' CHANGELOG.md)
code=$(grep -oP 'AssemblyInformationalVersion\("\K[^"]+' src/Program.cs)
[ "$notes" = "$code" ] || { echo "Versions différentes : CHANGELOG.md=$notes, Program.cs=$code" >&2; exit 1; }

# Compiler contre les définitions du .NET Framework de Windows, pas contre celles de Mono.
ref=/usr/lib/mono/4.7.1-api
[ -f "$ref/mscorlib.dll" ] || { echo "Définitions .NET introuvables : $ref" >&2; exit 1; }
common=(-nostdlib -noconfig -codepage:utf8 -r:"$ref/mscorlib.dll" -r:"$ref/System.dll" -r:"$ref/System.Core.dll" -r:"$ref/System.Xml.dll")

mkdir -p dist
mcs "${common[@]}" -out:dist/tests.exe src/Model.cs src/Review.cs tests/Tests.cs
mono dist/tests.exe
rm dist/tests.exe

mcs "${common[@]}" -target:winexe -platform:anycpu \
    -out:dist/SimplerTasks.exe \
    -win32icon:icon.ico \
    -resource:CHANGELOG.md,CHANGELOG.md \
    -r:"$ref/System.Windows.Forms.dll" -r:"$ref/System.Drawing.dll" \
    src/*.cs
cp portal.json dist/
echo "OK : $PWD/dist/SimplerTasks.exe (v$code)"
