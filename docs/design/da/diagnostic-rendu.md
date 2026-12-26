# Diagnostic du rendu — ce qui sépare Taxi Kmer d'un jeu mobile commercial

*Pour préparer une décision de Kevin. Rien n'est installé ni téléchargé, aucune génération payante. Images : `docs/design/da/monde-lot9-avant-apres.png` (conduite, place du marché, façade) et la planche du lot 7.*

## En une phrase
Le décor (bâtiments, sol, ciel, bâches) tient la route ; ce qui trahit le prototype, ce sont **les personnages et les objets à base de boîtes**, puis la **lumière plate** et l'**absence de post-traitement**.

## 1. Personnages — l'écart le plus grand
**Ce que je vois** (conduite, place) : corps en capsules, tête en bille, bras collés, pas de doigts, visages sans expression ; une même silhouette recolorée. Les jambes marchent (±28°) mais le haut du corps est rigide. Les clients qui appellent lèvent un bras-capsule.
- **Gratuit dans le moteur** : variantes de silhouette (taille, carrure, coiffure, pagne/boubou) par données ; balancement du buste et des bras à la marche ; ombre de contact sous les pieds ; respiration à l'arrêt ; geste d'appel mieux modelé.
- **Demande des modèles externes** : vrais personnages modelés et animés (visages, mains, vêtements, morphologies variées) avec squelette partagé. C'est le saut qui change le plus l'impression « jeu commercial ». Génération image→3D ou achat de pack : décision et budget de Kevin.

## 2. Objets du marché et mobilier — blocs et couleurs plates
**Ce que je vois** : les marchandises sont des pavés bleus ou orange unis, les tables des planches droites, les caisses des cubes. Ça se lit « maquette ».
- **Gratuit** : plus de variété de formes (tas de fruits, bassines, sacs, tissus pliés) en primitives groupées ; texture de détail et teinte par objet ; usure et poussière en couleur de sommet.
- **Externe** : modèles d'objets réels (étals, marchandises, mobilier) ou textures photo ; sinon rester stylisé de façon assumée.

## 3. Textures et matériaux
**Ce que je vois** : murs et sol corrects de loin (crépi, tôle, terre rouge craquelée), mais répétition visible de près (façades, asphalte) ; la voiture est lisse, sans reflets ni détails (phares, chrome).
- **Gratuit** : décalques de salissure/ruissellement à grande échelle (déjà amorcé), variation de teinte par bâtiment, normal maps générées par script, plaque et saleté sur la voiture, peinture à reflet simple.
- **Externe** : jeux de textures photo-réalistes (PBR) pour murs, sols, tôles ; modèle de voiture détaillé (intérieur compris).

## 4. Lumière et ciel
**Ce que je vois** : ombres nettes et correctes, ciel agréable ; mais lumière d'après-midi uniforme, peu de contre-jour, pas de rayons ni de brume de distance marquée, ombres douces absentes du sol à l'ombre des arbres.
- **Gratuit** : heures dorées et soir étalonnés, brume de distance colorée, rayons de lumière à travers les feuillages, éclairage des lampadaires et vitrines la nuit, orage sombre (pluie maintenant visible).
- **Externe** : rien d'obligatoire ; des cartes d'environnement HDR gratuites existent mais le ciel actuel suffit.

## 5. Post-traitement
**Ce que je vois** : image « brute » : pas de bloom, étalonnage ni vignette, saturation inégale, pas de profondeur de champ. C'est le levier le moins cher.
- **Gratuit** (URP Volume) : étalonnage de couleur par heure, bloom léger, vignette, occlusion ambiante, flou de mouvement très léger, grain ; chacun coupé au niveau Bas pour tenir sur téléphone courant (à mesurer sur le Galaxy A17 avant de promettre).
- **Externe** : aucun.

## 6. Animation et vie
Fumée, bâches, oiseaux, linge, pluie, poussière : en place et peu coûteux. Manque : animaux (poules, chèvres), enfants qui courent, motos qui klaxonnent avec conducteur animé, panneaux ou enseignes qui bougent.
- **Gratuit** : animaux simples en primitives animées, plus de gestes.
- **Externe** : animaux et conducteurs modelés.

## Ordre que je recommande
1. Post-traitement et étalonnage (gratuit, gros effet, à mesurer sur téléphone).
2. Silhouettes et animation des personnages par données (gratuit, effet moyen).
3. Variété des objets du marché (gratuit).
4. **Décision de Kevin** : personnages réellement modelés (et éventuellement voiture et objets) par génération ou achat ; c'est là que se situe l'écart « commercial », et c'est la seule étape qui coûte de l'argent.

## Ce que je n'ai pas pu vérifier
Performance sur téléphone (le Galaxy A17 n'était pas branché), rendu sous le niveau Bas, et le coût réel du post-traitement : tout chiffre de budget ci-dessus est à confirmer par une mesure.
