#!/usr/bin/env bash
# Verrou « un seul Unity à la fois » sur ce Mac (CI et lancements locaux du projet) : deux Unity en même temps font
# échouer des tests avec « The message header is corrupted ». Le verrou est un dossier créé par mkdir (atomique).
# Usage : source tools/ci/unity_lock.sh ; unity_lock_acquire   (libération automatique à la sortie du script par trap)
#         tools/ci/unity_lock.sh <commande…>                  (exécute la commande sous verrou)
UNITY_LOCK_DIR=${UNITY_LOCK_DIR:-/tmp/taxikmer-unity.lock}
UNITY_LOCK_MAX_WAIT=${UNITY_LOCK_MAX_WAIT:-5400}   # secondes d'attente au plus (90 min)

unity_lock_acquire() {
  local waited=0 owner
  while ! mkdir "$UNITY_LOCK_DIR" 2>/dev/null; do
    owner=$(cat "$UNITY_LOCK_DIR/pid" 2>/dev/null || true)
    # Verrou orphelin (processus mort) : on le reprend.
    if [[ -n $owner ]] && ! kill -0 "$owner" 2>/dev/null; then rm -rf "$UNITY_LOCK_DIR"; continue; fi
    if (( waited >= UNITY_LOCK_MAX_WAIT )); then echo "::error::Verrou Unity toujours pris par le processus ${owner:-?} après ${waited}s" >&2; return 1; fi
    (( waited % 60 == 0 )) && echo "En attente du verrou Unity (pris par ${owner:-?}) : ${waited}s" >&2
    sleep 5; waited=$((waited + 5))
  done
  echo $$ > "$UNITY_LOCK_DIR/pid"
  trap 'rm -rf "$UNITY_LOCK_DIR"' EXIT
}

if [[ ${BASH_SOURCE[0]} == "$0" ]]; then
  [[ $# -gt 0 ]] || { echo "Usage : $0 commande…" >&2; exit 2; }
  unity_lock_acquire || exit 1
  "$@"
fi
