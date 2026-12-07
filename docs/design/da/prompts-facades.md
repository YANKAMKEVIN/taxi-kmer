# Prompts ChatGPT : façades de Yaoundé pour Taxi Kmer

**04/12 : série générée par Claude via Codex (dossier `facades/`, atlas du jeu).** Ordre des cases : 01 immeuble R+2 « Alimentation la Grâce », 02 R+3 inachevé, 03 maison en tôle rose, 04 call-box, 05 salon R+1, 06 pharmacie, 07 maquis, 08 R+2 vert d'eau à trois boutiques, 09 mur de clôture et portail, 10 R+3 ocre (boulangerie, papeterie). **07/12 : deuxième série** (11 à 20) : 11 R+1 « Boutique la Providence », 12 R+1 « Cabaret le Terminus », 13 villa R+1 à véranda, 14 R+1 garage mécanique, 15 hôtel R+2, 16 centre de santé R+2 (croix repeinte en vert : l'emblème de la Croix-Rouge est protégé), 17 R+2 dépôt de boissons, 18 vulcanisateur, 19 centre de prière, 20 R+3 « Le Palais du pagne ». Pour en ajouter : même préambule, format 2:1, puis `tools/art/facade_atlas.py` et `facadeLevels` dans `city_style.json`.

Pour chaque image : générer, puis l'envoyer telle quelle (PNG ou JPG). Claude la découpe, corrige la perspective si besoin et la plaque sur les bâtiments le long de la route. Une façade peut servir à plusieurs bâtiments (variantes de couleur ajoutées dans le jeu).

**À coller au début de chaque prompt (format commun) :**

> Élévation de façade, vue strictement de face, orthographique, sans perspective ni point de fuite. Le bâtiment remplit toute l'image d'un bord à l'autre, sans ciel ni sol visible au-delà du trottoir. Lumière de jour douce et uniforme, sans ombres portées marquées. Aucune personne, aucun véhicule, aucun logo de marque réelle. Photo réaliste, style Yaoundé (Cameroun), usure réaliste (poussière rouge en bas des murs, coulures de pluie). Format paysage 2:1, haute résolution.

## Façades

1. **Immeuble R+2 avec boutiques** : rez-de-chaussée avec deux rideaux métalliques ouverts sur des boutiques (marchandises visibles), enseigne peinte à la main au-dessus (nom inventé, par exemple « ALIMENTATION LA GRÂCE »), étages en crépi jaune délavé, fenêtres à cadres verts avec grilles de protection, petit balcon en béton, toit plat.
2. **Immeuble R+3 inachevé** : béton brut gris, poteaux et dalles apparents, fers d'attente qui dépassent du toit, le rez-de-chaussée seul est peint (bleu) avec une boutique, fenêtres sans vitres aux derniers étages.
3. **Maison basse en tôle** : un seul niveau, murs en parpaings crépis rose passé, toit en tôle ondulée rouillée qui déborde, porte métallique bleue, deux petites fenêtres à persiennes en verre (« nacos »), linge qui sèche sur un fil.
4. **Call-box et transfert d'argent** : petite boutique d'un niveau, façade peinte en couleurs vives avec inscriptions à la main « TRANSFERT · CRÉDIT · CALL-BOX », parasol replié, comptoir en bois devant.
5. **Mur de clôture et portail** : long mur crépi beige écaillé, portail métallique peint en vert, inscription peinte « DÉFENSE D'URINER », végétation qui dépasse en haut.
6. **Pharmacie de quartier** : façade blanche et verte, croix verte lumineuse, vitrine avec étagères, enseigne « PHARMACIE DU CARREFOUR ».
7. **Rangée d'échoppes de marché** : cinq échoppes en bois et tôle côte à côte, étals de tissus, de seaux et de fruits, bâches de couleur.
8. **Bar et maquis** : façade d'un niveau, peinte en bleu et jaune, enseigne peinte « MAQUIS CHEZ MAMI », chaises en plastique empilées, affiches de concerts collées (noms inventés).

## Textures (images carrées, raccordables)

9. **Mur crépi peint usé**, couleur ocre, texture carrée raccordable sans couture, vue de face, lumière uniforme.
10. **Tôle ondulée rouillée**, texture carrée raccordable, vue de dessus.
11. **Trottoir en latérite** (terre rouge tassée avec petits cailloux), texture carrée raccordable, vue de dessus.

## Panneaux et affiches (format portrait ou paysage)

12. **Panneau publicitaire au bord de la route** : publicité peinte pour une boisson inventée, couleurs vives, cadre métallique.
13. **Affiches de concerts collées** sur un mur, superposées et déchirées (noms d'artistes inventés).
