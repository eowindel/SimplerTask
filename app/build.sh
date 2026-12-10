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
mcs "${common[@]}" -out:dist/tests.exe src/Model.cs src/Review.cs src/ViewState.cs tests/Tests.cs
mono dist/tests.exe
rm dist/tests.exe

mcs "${common[@]}" -target:winexe -platform:x64 \
    -out:dist/SimplerTasks.exe \
    -win32icon:icon.ico \
    -resource:CHANGELOG.md,CHANGELOG.md \
    -resource:ui/column.html,column.html -resource:ui/review.html,review.html \
    -resource:ui/effects.js,effects.js -resource:lib/three.min.js,three.min.js \
    -r:"$ref/System.Web.Extensions.dll" \
    -r:lib/Microsoft.Web.WebView2.Core.dll -r:lib/Microsoft.Web.WebView2.WinForms.dll \
    -r:"$ref/System.Windows.Forms.dll" -r:"$ref/System.Drawing.dll" \
    src/*.cs
cp portal.json SimplerTasks.exe.config lib/*.dll lib/*.txt dist/

# Une archive prête à décompresser : un dossier SimplerTasks avec tout ce qu'il faut.
rm -rf dist/zip dist/SimplerTasks-*.zip
mkdir -p dist/zip/SimplerTasks
cp dist/*.exe dist/*.config dist/*.dll dist/portal.json dist/*.txt dist/zip/SimplerTasks/
(cd dist/zip && python3 -I -m zipfile -c "../SimplerTasks-$code.zip" SimplerTasks)
rm -rf dist/zip
echo "OK : $PWD/dist/SimplerTasks.exe (v$code)"
