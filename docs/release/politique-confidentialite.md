# Politique de confidentialité — Taxi Kmer / Privacy policy — Taxi Kmer

*Brouillon à relire par Kevin avant publication (dernière mise à jour : 2026-12-20). Décrit l'état réel du code : aucune donnée n'est envoyée hors du téléphone.*

## Français

**Éditeur** : Kevin Yankam (contact : à renseigner avant publication).

1. **Données collectées** : aucune. Taxi Kmer ne demande aucun compte, aucun e-mail, aucune localisation, aucun accès au micro, à l'appareil photo ou aux contacts.
2. **Sauvegarde** : la progression (journées, argent, réputation, papiers, réglages de qualité) est écrite dans un fichier **sur votre téléphone** uniquement. Désinstaller le jeu l'efface.
3. **Réseau** : le jeu n'a pas besoin d'Internet pour jouer et ne déclare pas la permission Internet (`ForceInternetPermission: 0`).
4. **Publicité et suivi** : aucun SDK publicitaire, aucun traceur, aucun achat intégré à ce jour.
5. **Enfants** : le jeu ne collecte rien ; son thème (conduite, contrôles de police, argent) vise un public adolescent et adulte.
6. **Cartes** : le tracé des routes provient d'OpenStreetMap © contributeurs OpenStreetMap, licence ODbL.
7. **Changements** : toute évolution (publicité, compte, classement en ligne) mettra cette page à jour avant sa sortie.

## English

**Publisher**: Kevin Yankam (contact: to be filled in before publication).

1. **Data collected**: none. Taxi Kmer asks for no account, e-mail, location, microphone, camera or contacts access.
2. **Saved game**: progress (days, money, reputation, papers, quality settings) is stored in a file **on your phone** only. Uninstalling the game deletes it.
3. **Network**: the game needs no Internet connection and does not request the Internet permission.
4. **Ads and tracking**: no ad SDK, no tracker, no in-app purchase at this time.
5. **Children**: the game collects nothing; its theme (driving, police checks, money) targets teens and adults.
6. **Maps**: road layout from OpenStreetMap © OpenStreetMap contributors, ODbL licence.
7. **Changes**: any change (ads, accounts, online leaderboard) will update this page before release.

## À vérifier avant publication (Claude, 2026-12-20)
- `ProjectSettings/ProjectSettings.asset` : `submitAnalytics: 1` est le réglage de l'éditeur Unity ; vérifier dans l'APK de sortie qu'aucune télémétrie Unity ne part (sinon la phrase 1 serait fausse).
- Le module `com.unity.modules.unitywebrequest` est dans le manifeste mais aucun appel réseau n'existe dans `Assets/Scripts`.
- Héberger cette page à une adresse publique (GitHub Pages) : le Play Store exige une URL.
