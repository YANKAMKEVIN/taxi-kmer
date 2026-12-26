# Mesures du lot 13 (vérification)

**Ce n'est pas une mesure de téléphone.** Mac de Kevin, Unity en mode lot, GPU bien plus rapide qu'un téléphone, et la machine était chargée par d'autres programmes (charge moyenne ~7) : les valeurs absolues bougent de ±30 % d'une série à l'autre. Seuls comptent les écarts nets entre niveaux et entre versions. Outil : `Assets/Tests/PlayMode/PerfPlayTests.cs` (`-testFilter Perf`, `TAXI_TAG`, `TAXI_PLUIE=1`) : 60 s de pilote automatique avec trafic après 8 s de chauffe, image par image sans limite de cadence ; temps d'image = simulation + rendu synchrone de la caméra principale (1280x720) avec relecture d'un pixel pour attendre le GPU.
Pas de nombre d'appels de dessin : le compteur d'Unity n'est pas disponible en mode lot ; « objets visibles » (rendus vus par la caméra) en est l'image.

## Résultats (par niveau, parcours de 60 s, sec sauf mention)

| Version | Niveau | ms/image moy | ms/image p95 | objets visibles | triangles visibles (M) | particules |
|---|---|---|---|---|---|---|
| Avant (6ed6767, 25/12) | Bas | 4.92 | 8.10 | 120 | 2.46 | 0 |
| Avant (6ed6767, 25/12) | Moyen | 6.37 | 9.79 | 222 | 3.43 | 0 |
| Avant (6ed6767, 25/12) | Haut | 5.22 | 9.08 | 273 | 4.4 | 0 |
| Après lots 6 à 12, avant réduction | Bas | 8.55 | 14.21 | 257 | 2.0 | 281 |
| Après lots 6 à 12, avant réduction | Moyen | 30.13 | 47.19 | 772 | 3.6 | 330 |
| Après lots 6 à 12, avant réduction | Haut | 36.31 | 57.52 | 934 | 4.39 | 316 |
| Après réduction (final) | Bas | 9.16 | 12.38 | 320 | 2.35 | 281 |
| Après réduction (final) | Moyen | 16.26 | 25.75 | 586 | 3.43 | 328 |
| Après réduction (final) | Haut | 20.17 | 22.97 | 795 | 4.75 | 324 |
| Final, sous la pluie | Bas | 8.31 | 14.89 | 292 | 2.26 | 282 |
| Final, sous la pluie | Moyen | 24.02 | 38.56 | 594 | 3.47 | 4235 |
| Final, sous la pluie | Haut | 26.84 | 40.31 | 785 | 4.7 | 4235 |

## Ce que montrent les chiffres

- **Les triangles n'ont pas explosé** (3,4 M visibles à Moyen avant comme après) : collines, balcons, marchandises ne pèsent pas côté géométrie.
- **Le surcoût vient du nombre d'objets** : ~210 → ~770 objets visibles à Moyen. Cause : les silhouettes. Moyen voit ~54 personnes (contre ~15 ; la foule immobile des marchés compte 112 silhouettes) et chacune est faite de ~9 pièces (corps, 2 cuisses, 2 mollets, 2 bras, 2 avant-bras) plus un disque d'ombre : lot 12 (personnages articulés) et foule des lots 5 à 9.
- **Réduction faite** : au-delà de 25 m, bras et avant-bras (piétons et foule) ne sont plus dessinés ; les membres ne projettent plus d'ombre. Effet : ~770 → ~590 objets visibles à Moyen ; temps d'image environ moitié moindre à Moyen, sec (30 → 16 ms moy), mais le surcoût reste ~3× celui d'avant.
- **Reste à faire (non fait, à décider)** : (1) fusionner chaque personne immobile de la foule en un seul rendu (maillage cuit, 112 × 9 → 112 × 1) ; (2) retirer au loin le disque d'ombre de contact (~57 à Moyen) et les mollets des silhouettes lointaines ; (3) vérifier les roues (~60 « Roue D » visibles) et le trafic. La pluie ajoute ~4 000 particules (contre ~330 sec) : surcoût moyen de ~+8 ms (bruité) à Moyen sur Mac ; Bas ne garde que le sol mouillé.
- **Bas** coûte ~2× moins que Moyen et Haut (~9 ms contre 16 et 20 après réduction ; mais il a lui aussi doublé : ~5 ms avant) : les effets coûteux (ombres, nuages, oiseaux, fumées, gouttes) sont bien coupés.

## Qualité Bas/Moyen/Haut (captures)

`docs/design/da/qualite-lot13-sec.png` et `qualite-lot13-pluie.png`, mêmes points de vue : conduite, marché, vue de dessus. En Bas : rien de cassé (aucun matériau rose, aucun objet manquant), mais sans ombres portées, sans nuages ni oiseaux, sans fumée d'échappement ; pluie = sol mouillé seulement. Haut : nuages plus gros.

## Journée complète en pilote automatique

`ParcoursPlayTests` (`TAXI_PLUIE=1` force la pluie) : une journée sèche et une sous la pluie vont toutes deux jusqu'à 20:00, le bilan s'affiche, le test passe (151 s et 138 s). Journal du jeu : aucune erreur ni avertissement du jeu ; seuls messages : informations de construction du monde et le bouchon de vibration de l'éditeur. Limites : la journée est accélérée ×4 puis finie par le test ; pas de contrôle visuel automatique pendant ces journées au-delà des captures du parcours ; sur téléphone et au niveau Bas : non vérifié.
