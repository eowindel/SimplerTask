#!/usr/bin/env bash
# Compile TestSimplerTasks.exe (nécessite mono-devel).
set -euo pipefail
cd "$(dirname "$0")"

notes=$(grep -m1 -oP '^## \[\K[0-9]+\.[0-9]+\.[0-9]+' CHANGELOG.md)
code=$(grep -oP 'AssemblyInformationalVersion\("\K[^"]+' Program.cs)
[ "$notes" = "$code" ] || { echo "Versions différentes : CHANGELOG.md=$notes, Program.cs=$code" >&2; exit 1; }

mkdir -p dist
mcs -target:winexe -platform:anycpu -codepage:utf8 \
    -out:dist/TestSimplerTasks.exe \
    -win32icon:icon.ico \
    -resource:CHANGELOG.md,CHANGELOG.md \
    -r:System.Windows.Forms.dll -r:System.Drawing.dll \
    Program.cs
cp TestSimplerTasks.portal.json dist/
echo "OK : $PWD/dist/TestSimplerTasks.exe (v$code)"
