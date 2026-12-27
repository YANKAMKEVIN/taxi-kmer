#!/usr/bin/env bash
# Planche de près « pièces détaillées / fusionné » (LodPlayTests) sous le verrou Unity, son coupé, puis assemblage.
set -uo pipefail
cd "$(dirname "$0")/.."
osascript -e 'set volume output muted true' 2>/dev/null || true
source tools/ci/unity_lock.sh
unity_lock_acquire || exit 1
UNITY=${UNITY:-/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity}
rm -rf Logs/lod
"$UNITY" -batchmode -muet -projectPath . -runTests -testPlatform PlayMode -testFilter Lod_Planche_PiecesContreFusion -testResults Logs/lod.xml -logFile Logs/lod.log
grep -a "Planche des fusions\|error CS" Logs/lod.log | sort -u | head
/usr/bin/python3 tools/art/planche_lod.py Logs/lod "${1:-docs/design/da/lod-lot13-pres.png}"
