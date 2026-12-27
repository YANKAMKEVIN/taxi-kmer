#!/usr/bin/env bash
# Suites d'images en approche (LodPlayTests.Lod_Approche_SuiteDImages) sous le verrou Unity, son coupé, puis planche.
# Usage : tools/lod_approche.sh [sortie]     Variable : TAXI_QUALITE=Bas|Moyen|Haut (Moyen par défaut)
set -uo pipefail
cd "$(dirname "$0")/.."
osascript -e 'set volume output muted true' 2>/dev/null || true
source tools/ci/unity_lock.sh
unity_lock_acquire || exit 1
UNITY=${UNITY:-/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity}
"$UNITY" -batchmode -muet -projectPath . -runTests -testPlatform PlayMode -testFilter Lod_Approche_SuiteDImages -testResults Logs/approche.xml -logFile Logs/approche.log
grep -a "error CS" Logs/approche.log | sort -u | head
cat Logs/approche/rapport.txt 2>/dev/null || { echo "Pas de captures"; grep -a "Lod_Approche" -A6 Logs/approche.log | head -30; exit 1; }
/usr/bin/python3 tools/art/planche_approche.py Logs/approche "${1:-docs/design/da/approche-lot14.png}"
