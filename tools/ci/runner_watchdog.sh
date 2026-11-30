#!/usr/bin/env bash
# Chien de garde de l'exécuteur GitHub du Mac (lancé toutes les 10 minutes par launchd, voir install_mac_runner.sh) :
# si GitHub l'a oublié (le Mac a dormi longtemps) ou si son service s'est arrêté, il le réinscrit.
set -uo pipefail
export PATH="/opt/homebrew/bin:/usr/local/bin:$PATH"
REPO=YANKAMKEVIN/taxi-kmer
state() { gh api "repos/$REPO/actions/runners" --jq '.runners[] | select(.name=="mac-de-kevin") | .status' 2>/dev/null; }
[[ $(state) == online ]] && exit 0
# Hors ligne : une minute pour que le service se reconnecte de lui-même après un réveil, puis réinscription.
sleep 60
[[ $(state) == online ]] && exit 0
echo "$(date) : exécuteur hors ligne, réinscription"
"$(dirname "$0")/install_mac_runner.sh" --no-watchdog
