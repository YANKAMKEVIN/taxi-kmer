# Mesures du lot 13 (vérification)

**Ce n'est pas une mesure de téléphone.** Mac de Kevin, Unity en mode lot, GPU bien plus rapide qu'un téléphone, et la machine était chargée par d'autres programmes (charge moyenne ~7) : les valeurs absolues bougent de ±30 % d'une série à l'autre. Seuls comptent les écarts nets entre niveaux et entre versions. Outil : `Assets/Tests/PlayMode/PerfPlayTests.cs` (`-testFilter Perf`, `TAXI_TAG`, `TAXI_PLUIE=1`) : 60 s de pilote automatique avec trafic après 8 s de chauffe, image par image sans limite de cadence ; temps d'image = simulation + rendu synchrone de la caméra principale (1280x720) avec relecture d'un pixel pour attendre le GPU.
Correction du 27/12 : les compteurs du moteur (appels de dessin, triangles, sommets, projeteurs d'ombre) SONT lisibles en mode lot avec `Unity.Profiling.ProfilerRecorder` ; ils sont dans la section « Allègement » plus bas. La colonne « triangles visibles » des tableaux ci-dessous est fausse (elle additionnait les maillages entiers des objets vus, pas ce qui est dessiné) : ne pas s'y fier.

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

## Allègement (27/12) : objectif Moyen au sec < 1,5 × l'avant, ~300 objets visibles

**Méthode.** La charge du Mac variait de 3 à 18 pendant la journée (autres sessions) : une série isolée ne vaut rien. La référence « avant » (6ed6767) est donc remesurée dans un second dossier de travail, **en alternance** avec la version courante (référence, courant, référence, courant), trois séries de 60 s par lancement ; seules les paires voisines se comparent. `tools/perf_mesure.sh <étiquette> [niveaux]` (coupe le son, prend le verrou, écrit `Logs/mesure/perf_<étiquette>.txt`). `ms/image` = simulation + rendu, comme plus haut ; « rendu seul » = le seul `Camera.Render()`.

### Par étape (Moyen, sec, trois séries)

| Étape | ms/image (3 séries) | objets visibles | triangles dessinés | référence voisine (ms) | rapport |
|---|---|---|---|---|---|
| Départ du jour (22333b4, occlusion ambiante coupée à Moyen) | 13.6 à 19.1 | ~386 | ~2,04 M | non alternée | ~3 |
| 1. Véhicules lointains en un rendu, décor des véhicules fusionné, passagers assis fusionnés | 11.96 / 11.69 / 12.26 | 226 à 229 | ~2,0 M | 6.73 / 5.59 / 6.36 | ~1,9 |
| 2. Sols, herbes et salissures sortis de la passe d'ombre | 12.05 / 11.75 / 11.75 | ~228 | ~1,8 M | 6.02 / 5.36 (calme), 9.16 / 8.29 (chargé) | pas de gain net |
| 3. Détails fins des façades (grilles, garde-corps, cadres, volets…) à part, coupés au-delà de 110 m | 8.60 / 10.50 / 9.93 | ~230 | ~1,35 M | 6.28 / 6.28 | ~1,54 |
| 4. Maillages simplifiés au loin (véhicules > 95 m, silhouettes > 60 m) | 13.59 / 12.72 / 13.62 (Mac chargé) | ~232 | ~0,9 M | 9.42 / 8.47 (même charge) | ~1,49 |

### Mesure finale alternée (Mac calme, charge 3 à 6)

| Version | Niveau | ms/image moy (séries) | rendu seul (ms) | objets visibles | appels de dessin | changements de matériau | triangles dessinés | projeteurs d'ombre |
|---|---|---|---|---|---|---|---|---|
| Avant (6ed6767) | Moyen | 5.08 / 5.69 | 2.20 / 2.44 | 220 / 234 | 586 / 611 | 10 | 0,22 à 0,23 M | 120 à 129 |
| Final | Moyen | 8.74 / 8.20 / 9.91 puis 8.49 / 7.96 / 8.49 | 3.47 à 3.95 | 227 à 250 | 741 à 781 | 60 | 0,85 à 0,94 M | 163 à 177 |
| Final | Bas | 5.85 | 2.50 | 139 | 411 | 34 | 0,44 M | 0 |
| Final | Haut | 13.45 | 6.09 | 302 | 1685 | 88 | 2,13 M | 355 |
| Final, pluie forcée | Moyen | 9.56 / 8.98 / 8.78 | 3.87 à 4.15 | 237 à 251 | — | — | — | — |

Séries de référence écartées : une à 5.52 ms qui n'a vu que 66 objets (parcours anormal), une à 9.12 ms (Mac chargé à ce moment).

**Verdict.** Médiane finale 8,49 ms contre 5,4 ms avant : **rapport ≈ 1,55 à 1,6** (1,6 aussi sur le rendu seul). L'objectif « moins de 1,5 × » est **frôlé mais pas garanti** ; l'objectif d'objets (~300) est tenu : ~235 visibles, soit le niveau d'avant les lots visuels. Il reste 4 × plus de triangles et 6 × plus de changements de matériau qu'avant.

**Pluie.** ~1 800 particules en tout sous la pluie à Moyen (~1 470 de pluie, plafond d'émission 1 500/s déjà en place depuis 22333b4, + ~330 d'ambiance), contre ~4 235 avant plafonnement ; surcoût ≈ 0,5 ms.

### Ce qui a été trouvé

- Après la fusion des pièces, le coût restant n'était plus le nombre d'objets mais les **triangles** : 2,04 M dessinés par image contre 0,22 M avant. Répartition mesurée objet par objet (`TAXI_NIVEAUX=Moyen:tout:<objet>` coupe un groupe) : bâtiments ~0,94 M (grilles, garde-corps et cadres dessinés jusqu'à 450 m), trafic ~0,46 M, foule ~0,32 M ; passe d'ombre ~0,45 M.
- Post-traitement, particules, ciel, échelle de rendu : pas de coût mesurable sur ce Mac (à revérifier sur téléphone, où les pixels coûtent plus).

### Ce qui a été fait

- `VehicleLod` : véhicule complet de près ; un seul rendu au-delà de 45 m (retour sous 40 m) ; maillage simplifié au-delà de 95 m (retour sous 88 m). Peinture, bande et vitres gardent leurs matériaux ; le reste passe sur une palette (`PaletteAtlas`, texture 128 × 1, un seul matériau).
- `PeopleMeshes` : passagers assis fusionnés dans leur pose ; silhouette simplifiée au-delà de 60 m (retour sous 54 m, cellules de 6 cm). `MeshSimplify.Cluster` : regroupement de sommets, garde le maillage d'origine si le gain est sous 20 %.
- `WorldBuilder` / `FacadeBuilder` : détails fins des façades dans des cellules de 50 m sur le calque 30, coupés par distance selon le niveau (`detailDistance` dans `quality.json` : Bas 80 m, Moyen 110 m, Haut 170 m). Routes, trottoirs, sol de marché, herbes et salissures ne projettent plus d'ombre.
- Occlusion ambiante : Haut seulement.

### Contrôles

- Planche de près avant/après : `docs/design/da/lod-lot13-pres.png` (`tools/lod_planche.sh`). Écart moyen par pixel entre pièces et fusion, sur 255 : taxi 0,14 ; voiture 0,01 ; minibus 0,01 ; mototaxi 0,09 ; passant 0,03 ; vue de conduite 0,03 ; piéton 0,56 (pose de marche contre pose de repos, pas un défaut).
- Test de budget `LodPlayTests.Moyen_ObjetsVisibles_SousLeBudget` : budget 261 (227 mesurés + 15 %) ; le test relève 211 en moyenne, 246 au maximum. Il vérifie aussi que chaque véhicule montre soit ses pièces, soit son rendu unique, jamais les deux.
- Tests : EditMode 434/434 ; PlayMode 22 tests, 17 réussis, 0 échec, 5 explicites (captures et mesures) non lancés par défaut.

### Leviers restants (non faits)

1. **Changements de matériau** : 60 contre 10. Regrouper les matériaux du mobilier, des étals et des scans (caisses, pneus, sacs : maillages non lisibles, donc non fusionnés aujourd'hui).
2. **Haut** : 1 685 appels, 2,1 M triangles ; il n'a pas été travaillé (objectif fixé sur Moyen).
3. Vrais maillages basse définition faits dans Blender pour personnes et véhicules (le regroupement de sommets est un pis-aller correct au loin seulement).
4. Oiseaux (18 objets) en un seul maillage ; disques d'ombre de contact (~30 visibles) à couper au loin.
5. **Téléphone** : rien de tout cela n'est mesuré sur Android.

## Lot 14 (27/12, branche claude/verif-14) : changements de passe, niveau Haut, transitions au loin

### Ce qui a été trouvé

- **Les 60 changements de passe ne venaient pas du nombre de matériaux** (103 visibles) mais de **12 variantes de shader entremêlées**. URP trie les objets opaques d'une même file par distance : crépi texturé, couleurs à plat, objets scannés et tissu s'entrecroisaient, d'où un changement presque à chaque objet. Les ombres n'y comptaient que pour 5.
- **Les objets scannés (pneus, sacs, bidons, caisses) coûtent peu** : ~30 visibles, ~120 000 triangles dessinés. L'ancien chiffre « 5 M de triangles par modèle » comptait le maillage commun à toutes les copies. Pas d'atlas fait : gain attendu trop faible.
- **Niveau Haut : l'occlusion ambiante redessinait tout le monde opaque une seconde fois** (passe de profondeur préalable) : 560 appels de dessin et 0,87 M de triangles par image.

### Ce qui a été fait

- `World.RenderOrder` : une file de rendu par variante (texturé 2000, à plat 2001, scanné 2002, tissu 2003, autres 2004 ; décalques à plat 2998, décalés 2999 ; oiseaux 2995 ; sol mouillé 2997). Les matériaux enregistrés portent leur file (outil `TaxiKmer.EditorTools.RenderOrderSetup.Run`, à relancer après l'ajout d'un matériau ; 33 matériaux rangés) ; ceux créés par le code sont rangés à la création.
- Teinte des pièces provisoires (clients, repères) par matériau partagé au lieu d'un bloc de propriétés (un bloc sort l'objet des lots).
- Monde fixe en moins de groupes : front de rue et murets avec les bâtiments (tous solides), lampadaires et mobilier de rue avec les bas-côtés. Les mêmes matériaux n'y sont plus redessinés groupe par groupe.
- Détails fins des façades hors de la passe d'ombres.
- Occlusion ambiante « après les opaques » (Haut ; Moyen ne l'utilise pas) : elle lit la profondeur déjà dessinée.
- Correction : un véhicule revenu de très loin gardait son maillage simplifié en mémoire pour l'éloignement suivant (`VehicleLod.SetFar`).

### Compteurs du moteur (séries de 60 s, sec)

| Niveau | Version | appels de dessin | changements de passe | triangles dessinés | objets visibles |
|---|---|---|---|---|---|
| Moyen | Avant les lots visuels (6ed6767) | 602 à 619 | 9 | 0,21 à 0,23 M | 215 à 226 |
| Moyen | Lot 13 | 741 à 781 | 60 | 0,85 à 0,94 M | 227 à 250 |
| Moyen | Lot 14 | 662 à 720 | 32 à 34 | 0,86 à 0,96 M | 219 à 247 |
| Haut | Lot 13 | 1 685 à 1 699 | 86 à 88 | 2,11 à 2,13 M | 301 |
| Haut | Lot 14 | 937 à 980 | 46 | 1,25 à 1,31 M | 285 à 305 |
| Bas | Lot 13 | 411 | 34 | 0,44 M | 139 |
| Bas | Lot 14 | 329 | 13 | 0,36 M | 102 |

Objectif de 15 à 20 changements à Moyen : **non atteint (33)**. Reste : ~5 pour les ombres, 4 couches d'horizon (4 matériaux), ciel, nuages, feuillage, particules, décalques, et les 4 variantes opaques.

### Temps d'image à Moyen, sec : quatre tours alternés (référence, lot 14, référence, lot 14…), deux séries de 30 s par lancement

Le Mac passait d'un régime à l'autre pendant la mesure (autres sessions sur la carte graphique) : chaque version montre deux paliers. On compare palier à palier.

| Palier | Avant (6ed6767), ms/image | Lot 14, ms/image | Rapport |
|---|---|---|---|
| Calme | 5.77 / 5.38 / 4.94 (image seule, médiane 2,5 à 2,7) | 7.54 / 7.85 (image seule, médiane 3,8) | **≈ 1,4 à 1,45** |
| Chargé | 8.17 / 8.07 / 8.09 / 7.47 (médiane 4,0 à 4,3) | 11.86 / 11.20 / 11.80 / 11.89 / 11.38 / 10.95 (médiane 5,8 à 6,4) | **≈ 1,4 à 1,45** |

`ms/image` = simulation + rendu, comme plus haut ; « image seule » = temps d'une image sans recompter le rendu (nouveau dans l'outil, avec médiane et 10e centile).
**Verdict : ≈ 1,4 à 1,45 fois l'avant, contre 1,55 à 1,6 au lot 13.** Sous 1,5 sur les deux paliers, mais pas « franchement » : la marge est de quelques pour cent et la mesure reste bruitée. Ce qui pèse encore, ce sont les triangles (0,9 M contre 0,22 M), pas les appels (au niveau d'avant à 10 % près).
Un premier tour à 60 s par série, Mac chargé à 8 à 14, était inexploitable (référence de 4.73 à 7.43, lot 14 de 8.46 à 11.98).

Haut (60 s, Mac chargé) : 13.66 / 15.69 ms contre 13.4 au lot 13 sur Mac calme ; en séries courtes dans les mêmes conditions : 13.85 ms avec la passe de profondeur, 11.56 ms sans. Bas : 7.44 ms (chargé).

### Contrôles

- Haut, de près, avant/après (5 vues, temps sec imposé `TAXI_SEC=1`) : écarts de 0,6 à 1,6 sur 255, dus aux personnes qui bougent (5,7 sur une vue où un passant traverse) ; aucune différence de rendu vue à l'œil.
- **Suites d'approche** (`tools/lod_approche.sh`, planche `docs/design/da/approche-lot14.png`) : véhicule à 150, 100, 91, 60, 42 et 25 m ; passant à 100, 57 et 30 m ; façade à 150, 122, 112, 108, 98 et 60 m. À chaque seuil, deux prises du même endroit avec l'une et l'autre version :
  - véhicule simplifié / rendu unique à 91 m : écart 0,04 sur 255, 0,03 % des pixels nettement changés ;
  - véhicule rendu unique / pièces à 42 m : 0,01 sur 255, 0,00 % ;
  - passant simplifié / complet à 57 m : 0,05 sur 255, 0,05 % ;
  - façade avec / sans détails fins à 112 m : 0,20 sur 255, 0,26 % ; à 122 m : 0,17 sur 255.
  Aucun saut visible à l'œil sur la planche ; pas de correction nécessaire en dehors de celle de `VehicleLod`.
- Budgets (`LodPlayTests.Moyen_ObjetsVisibles_SousLeBudget`) : objets visibles 261 (inchangé : ce test relève 227 en moyenne, soit la même valeur plus 15 %), appels de dessin 785 (682 relevés), changements de passe 36 (31 relevés). Nouveau test : chaque matériau enregistré porte déjà la file de sa variante.
- Tests : EditMode 434/434 ; PlayMode 24 tests, 18 réussis, 0 échec, 6 à la demande. Au premier passage, le parcours d'une journée a échoué une fois (« Jour suivant : attendu 2, obtenu 1 ») Mac chargé à 12 ; seul puis dans la série complète relancée, il passe. Non expliqué : à surveiller.

### Leviers restants

1. Triangles à Moyen : 4 fois ceux d'avant. Vrais maillages basse définition (Blender) pour personnes et véhicules ; simplifier aussi les objets scannés au loin.
2. Changements de passe : horizon en un seul maillage (4 → 1), variantes « à plat » et « scanné » réunies avec le texturé par des cartes neutres.
3. Teinte par couleur de sommet pour les bâches, les marchandises et les taches (mêmes textures, seules les teintes diffèrent) : demande d'ajouter les couleurs de sommet aux maillages du monde.
4. Téléphone : toujours rien de mesuré sur Android.
