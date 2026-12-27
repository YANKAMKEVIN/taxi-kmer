#!/usr/bin/env bash
# Mesure de coût (PerfPlayTests, catégorie Perf) sous le verrou Unity, son du Mac coupé.
# Usage : tools/perf_mesure.sh <tag> [niveaux]     ex. tools/perf_mesure.sh e3 Moyen,Moyen,Moyen
# Variables utiles : TAXI_PLUIE=1 (pluie forcée), TAXI_DETAIL=1 (recensement fin des objets et des matériaux visibles),
# TAXI_DUREE=25 (secondes par série, 60 par défaut : plus court pour les essais d'attribution).
# Rapport : Logs/mesure/perf_<tag>.txt
set -uo pipefail
cd "$(dirname "$0")/.."
TAG=${1:?tag}
export TAXI_TAG=$TAG TAXI_NIVEAUX=${2:-Moyen,Moyen,Moyen}
osascript -e 'set volume output muted true' 2>/dev/null || true
source tools/ci/unity_lock.sh
unity_lock_acquire || exit 1
UNITY=${UNITY:-/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity}
mkdir -p Logs/mesure
rm -f "Logs/mesure/perf_$TAG.txt"
"$UNITY" -batchmode -muet -projectPath . -runTests -testPlatform PlayMode -testFilter Perf -testResults "Logs/perf_$TAG.xml" -logFile "Logs/perf_$TAG.log"
code=$?
if [[ -f Logs/mesure/perf_$TAG.txt ]]; then cat "Logs/mesure/perf_$TAG.txt"; else echo "Pas de rapport (code $code)"; grep -aE "error CS" "Logs/perf_$TAG.log" | sort -u | head -20; tail -n 15 "Logs/perf_$TAG.log"; exit 1; fi
