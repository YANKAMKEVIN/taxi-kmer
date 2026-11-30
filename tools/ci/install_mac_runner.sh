#!/usr/bin/env bash
# À lancer une fois par Kevin sur son Mac (relançable ; installe aussi un chien de garde qui le réinscrit au besoin) : installe l'exécuteur GitHub Actions de taxi-kmer (étiquette « unity »), qui
# démarre tout seul avec la session. Il fait tourner .github/workflows/unity.yml (tests Unity, parcours, APK).
# --watchdog-only : installe seulement le chien de garde. Prérequis : gh connecté (gh auth status), Unity 6000.3.28f1 installé et activé dans Unity Hub.
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)" # avant le cd vers l'exécuteur (le chien de garde est à côté de ce script)
REPO=YANKAMKEVIN/taxi-kmer
DIR="$HOME/actions-runner-taxi-kmer"
VERSION=$(gh api repos/actions/runner/releases/latest --jq .tag_name | sed 's/^v//')
ARCH=$( [[ $(uname -m) == arm64 ]] && echo arm64 || echo x64 )
mkdir -p "$DIR" && cd "$DIR"
if [[ "${1:-}" != "--watchdog-only" ]]; then
if [[ ! -f ./config.sh ]]; then
  echo "Téléchargement de l'exécuteur GitHub $VERSION ($ARCH)…"
  curl -fsSL -o runner.tar.gz "https://github.com/actions/runner/releases/download/v$VERSION/actions-runner-osx-$ARCH-$VERSION.tar.gz"
  tar xzf runner.tar.gz && rm runner.tar.gz
fi
# Relançable : si l'exécuteur existe déjà (GitHub l'a oublié, Mac en veille…), on l'arrête et on le réinscrit.
if [[ -f .service ]]; then ./svc.sh stop || true; ./svc.sh uninstall || true; fi
if [[ -f .runner || -f .runner_migrated ]]; then
  REMOVE=$(gh api -X POST "repos/$REPO/actions/runners/remove-token" --jq .token)
  ./config.sh remove --token "$REMOVE" || rm -f .runner .runner_migrated .credentials .credentials_migrated .credentials_rsaparams
fi
TOKEN=$(gh api -X POST "repos/$REPO/actions/runners/registration-token" --jq .token)
./config.sh --unattended --replace --url "https://github.com/$REPO" --token "$TOKEN" \
  --name "mac-de-kevin" --labels unity --work _work
./svc.sh install
./svc.sh start
fi
# Chien de garde (une fois) : réinscrit l'exécuteur si GitHub l'oublie pendant que le Mac dort.
if [[ "${1:-}" != "--no-watchdog" ]]; then
  WATCH="$HERE/runner_watchdog.sh"
  PLIST="$HOME/Library/LaunchAgents/com.taxikmer.runner-watchdog.plist"
  printf '%s\n' '<?xml version="1.0" encoding="UTF-8"?>' \
    '<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">' \
    '<plist version="1.0"><dict>' \
    '<key>Label</key><string>com.taxikmer.runner-watchdog</string>' \
    "<key>ProgramArguments</key><array><string>/bin/bash</string><string>$WATCH</string></array>" \
    '<key>StartInterval</key><integer>600</integer><key>RunAtLoad</key><true/>' \
    "<key>StandardOutPath</key><string>$HOME/Library/Logs/taxikmer-runner-watchdog.log</string>" \
    "<key>StandardErrorPath</key><string>$HOME/Library/Logs/taxikmer-runner-watchdog.log</string>" \
    '</dict></plist>' > "$PLIST"
  launchctl unload "$PLIST" 2>/dev/null || true
  launchctl load "$PLIST"
fi
echo "Exécuteur installé : https://github.com/$REPO/settings/actions/runners"
