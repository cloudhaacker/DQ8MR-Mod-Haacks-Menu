#!/usr/bin/env bash
# Builds and runs the offline engine tests (needs mcs and mono).
# Usage: tests/run.sh [MANAGED_DIR [MELONLOADER_DIR]]
#   MANAGED_DIR      also check that the engine compiles against the game's own mscorlib (older .NET than the system's)
#   MELONLOADER_DIR  also test telling plugins from mods, with two tiny real MelonLoader DLLs and MelonLoader's Cecil
set -euo pipefail
here=$(cd "$(dirname "$0")/.." && pwd)
out=${OUT:-/tmp/modhaacks-tests}
mkdir -p "$out"
mcs -nowarn:1701 -out:"$out/EngineTests.exe" "$here"/src/Engine/*.cs "$here/tests/EngineTests.cs"
if [ $# -ge 1 ]; then
  mcs -target:library -nostdlib -noconfig -out:"$out/EngineGameProfile.dll" -r:"$1/mscorlib.dll" -r:"$1/System.dll" -r:"$1/System.Core.dll" "$here"/src/Engine/*.cs
  echo "engine compiles against the game's mscorlib"
fi
if [ $# -ge 2 ]; then
  mcs -target:library -nowarn:1701 -define:PLUGIN -out:"$out/TestPlugin.dll" -r:"$2/MelonLoader.dll" "$here/tests/TestMelons.cs"
  mcs -target:library -nowarn:1701 -out:"$out/TestMod.dll" -r:"$2/MelonLoader.dll" "$here/tests/TestMelons.cs"
  mono "$out/EngineTests.exe" "$2" "$out"
else
  mono "$out/EngineTests.exe"
fi
