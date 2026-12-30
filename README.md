# Shader Aquarelle

Un rendu **peint** pour Unity 6 (URP), pensé pour un jeu en vue isométrique : le décor est à l'**aquarelle**, les personnages et les ennemis à la **gouache**, pour rester lisibles en plein combat.

![Aperçu](docs/apercu.gif)

[Voir la vidéo avant / après](docs/avant-apres.mp4) (86 s)

## Ce qu'il y a dedans

| Effet | Composant ou shader |
| --- | --- |
| Décor en lavis, papier, contours tremblés | `Aquarelle/Objet`, `Aquarelle/Papier` |
| Personnages opaques et cernés, hachures quand le décor les cache | `Aquarelle/Gouache` |
| Rivière : courant, berges, reflets, ronds | `Aquarelle/Eau`, `OndesEau`, `ReflexionEau`, `RiviereMesh` |
| Pigment qui coule, tourbillonne, se mélange et sèche | `TachesFluides` |
| Éclaboussures et fumée peintes | `EffetsAquarelle` |
| Coup reçu, ennemi qui fond en encre | `PeintureVivante` |
| Sorts, torches et fenêtres en taches de lumière | `LumierePigment` |
| Déchirure dans la feuille (portail) | `Aquarelle/Dechirure`, `Dechirure` |
| Automne, hiver, nuit, donjon | `PaletteAquarelle` |
| Vent, pluie, monde qui se peint autour du personnage | `AquarelleScene` |
| Monde qui se peint salle par salle | `ZoneAquarelle` |
| Trois niveaux de qualité pour mobile | `QualiteAquarelle` |

## Essayer

1. Ouvrir le projet avec **Unity 6000.3.24f1**.
2. Ouvrir une scène de `Assets/Aquarelle/Scenes` :
   - `Aquarelle-Ferme` : la démonstration complète, jouable ;
   - `Aquarelle-Eau` : la rivière du tutoriel ;
   - `Aquarelle-Prairie` : la scène la plus simple.
3. **Play**, puis cliquer dans la vue Game.

| Touche | Action | Scènes |
| --- | --- | --- |
| ZQSD ou flèches | Marcher | Toutes |
| C | Comparer avec / sans aquarelle | Toutes |
| R | Repeindre le monde | Toutes |
| Espace | Sort de pigment | Ferme |
| E | Explosion de couleurs | Ferme |
| F | Ouvrir ou fermer la déchirure | Ferme |
| P | Pluie | Ferme |
| 1 à 5 | Palettes : aucune, automne, hiver, nuit, donjon | Ferme |
| K | Niveau de qualité suivant | Ferme |

## Installer dans un autre projet

Projet Unity 6 avec URP. Dans **Window > Package Manager > + > Install package from git URL** :

```
https://github.com/AjuranJpto123/Shader-Aquarelle.git?path=Assets/Aquarelle
```

Puis menu **Aquarelle > Installer le rendu dans ce projet**, et choisir le Renderer indiqué dans la Console sur votre caméra. Les scènes d'exemple se regardent en ouvrant ce dépôt : un paquet installé par lien Git est en lecture seule.

- [Mode d'emploi, réglages et limites](Assets/Aquarelle/LISEZ-MOI.md)
- [Tutoriel : coder l'eau aquarelle pas à pas](docs/TUTORIEL-EAU-AQUARELLE.md)

## Coût mesuré

Temps pour calculer une image, sur un PC portable avec une puce graphique AMD Radeon intégrée, dans l'éditeur, scène Ferme :

| Niveau | Rendu | Temps |
| --- | --- | --- |
| Haute | 1920 × 1080, reflets 270 px | 5,9 ms |
| Moyenne | 85 %, reflets 144 px | 5,1 ms |
| Basse | 70 %, sans reflets, papier simplifié | 2,7 ms |

Le pigment fluide ajoute 0,1 à 0,2 ms par pas, et rien quand le sol est sec. **Aucune mesure n'a été faite sur téléphone** ; les shaders compilent pour OpenGL ES 3, Vulkan et Metal.

## Source

Le pigment fluide suit la méthode de Jos Stam, *Real-Time Fluid Dynamics for Games* (GDC 2003).
