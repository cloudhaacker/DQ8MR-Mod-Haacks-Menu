#!/usr/bin/env bash
# Builds and runs the offline engine tests (needs mcs and mono). Optional: MANAGED_DIR to also check that the engine
# compiles against the game's own mscorlib (the game's .NET is older than the system's).
set -euo pipefail
here=$(cd "$(dirname "$0")/.." && pwd)
out=${OUT:-/tmp/modhaacks-tests}
mkdir -p "$out"
mcs -nowarn:1701 -out:"$out/EngineTests.exe" "$here"/src/Engine/*.cs "$here/tests/EngineTests.cs"
if [ $# -ge 1 ]; then
  mcs -target:library -nostdlib -noconfig -out:"$out/EngineGameProfile.dll" -r:"$1/mscorlib.dll" -r:"$1/System.dll" -r:"$1/System.Core.dll" "$here"/src/Engine/*.cs
  echo "engine compiles against the game's mscorlib"
fi
mono "$out/EngineTests.exe"
