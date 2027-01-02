#!/usr/bin/env bash
# Lance une plateforme de tests Unity (EditMode ou PlayMode) et résume le résultat ; code de sortie non nul en cas d'échec.
# Usage : tools/ci/unity_tests.sh EditMode|PlayMode   (variable UNITY : chemin de l'éditeur)
set -uo pipefail
cd "$(dirname "$0")/../.."
PLATFORM=$1
source tools/ci/unity_lock.sh
unity_lock_acquire || exit 1   # un seul Unity à la fois sur ce Mac
UNITY=${UNITY:-/Applications/Unity/Hub/Editor/6000.3.28f1/Unity.app/Contents/MacOS/Unity}
XML=Logs/$(echo "$PLATFORM" | tr '[:upper:]' '[:lower:]').xml
mkdir -p Logs
rm -f "$XML"   # sinon un ancien résultat est relu comme celui de cette exécution quand Unity ne démarre pas
ARGS=(-batchmode -muet -projectPath . -runTests -testPlatform "$PLATFORM" -testResults "$XML" -logFile "Logs/$PLATFORM.log")
[[ $PLATFORM == EditMode ]] && ARGS=(-nographics "${ARGS[@]}")
"$UNITY" "${ARGS[@]}"
code=$?
if [[ ! -f $XML ]]; then
  echo "::error::Pas de résultats $PLATFORM (Unity code $code ; compilation, licence ou projet déjà ouvert ?)"
  tail -n 25 "Logs/$PLATFORM.log" 2>/dev/null
  grep -E "error CS" "Logs/$PLATFORM.log" | sort -u | head -30
  exit 1
fi
summary() {  # résume un fichier de résultats ; code 0 = aucun échec
python3 - "$1" <<'PY'
import sys, xml.etree.ElementTree as E
root = E.parse(sys.argv[1]).getroot()
print(f"{root.get('total')} tests, {root.get('passed')} réussis, {root.get('failed')} échoués")
failed = 0
for t in root.iter('test-case'):
    if t.get('result') == 'Failed':
        failed += 1
        m = t.find('.//message')
        print(f"::error::{t.get('fullname')} : {(m.text or '').strip()[:400] if m is not None else ''}  [durée {float(t.get('duration') or 0):.0f} s]")
sys.exit(1 if failed else 0)
PY
}
summary "$XML" && exit $code

# Reprise unique des seuls tests en échec (lot 18) : un blocage de la machine (charge, mémoire, disque : le 2/1/2027 un test
# de 10 s a duré 467 s, puis le suivant 65 s au lieu de 10, puis tout est redevenu normal) ne doit pas bloquer une fusion.
# Un vrai défaut échoue de nouveau et fait échouer la CI ; la reprise est signalée en avertissement. TAXI_SANS_REPRISE=1 la coupe.
if [[ ${TAXI_SANS_REPRISE:-0} != 1 ]]; then
  FILTER=$(python3 - "$XML" <<'PY'
import sys, xml.etree.ElementTree as E
print(";".join(t.get('fullname') for t in E.parse(sys.argv[1]).getroot().iter('test-case') if t.get('result') == 'Failed'))
PY
)
  if [[ -n $FILTER ]]; then
    echo "::warning::Reprise unique des tests en échec : $FILTER"
    RXML=Logs/$(echo "$PLATFORM" | tr '[:upper:]' '[:lower:]')_reprise.xml
    rm -f "$RXML"
    RARGS=(-batchmode -muet -projectPath . -runTests -testPlatform "$PLATFORM" -testFilter "$FILTER" -testResults "$RXML" -logFile "Logs/${PLATFORM}_reprise.log")
    [[ $PLATFORM == EditMode ]] && RARGS=(-nographics "${RARGS[@]}")
    "$UNITY" "${RARGS[@]}"
    if [[ -f $RXML ]] && summary "$RXML"; then
      echo "::warning::Les tests en échec ont réussi à la reprise (blocage de la machine probable) : ${FILTER}"
      exit 0
    fi
  fi
fi
exit $code
