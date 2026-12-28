# Shader Aquarelle

Un rendu **peint à l'aquarelle** pour Unity 6 (URP) : lavis irréguliers, papier, contours tremblés, monde qui se peint autour du personnage, et une rivière avec courant, berges, ronds dans l'eau et reflets.

![Aperçu](Assets/Aquarelle/apercu-avec.png)

[Voir la vidéo de la scène (20 s)](docs/apercu-scene.mp4)

## Essayer

1. Ouvrir le projet avec **Unity 6000.3.24f1**.
2. Ouvrir une scène de `Assets/Aquarelle/Scenes` :
   - `Aquarelle-Eau` : la scène complète, avec la rivière animée ;
   - `Aquarelle-Prairie` : la même scène avec l'eau simple.
3. **Play**, puis cliquer dans la vue Game.

| Touche | Action |
| --- | --- |
| ZQSD ou flèches | Marcher |
| C | Comparer avec / sans aquarelle |
| R | Repeindre le monde |

## Contenu

| Dossier | Rôle |
| --- | --- |
| `Assets/Aquarelle/Shaders` | Objets, papier (plein écran) et eau |
| `Assets/Aquarelle/Scripts` | Zone peinte, déplacement, ruban de rivière, ronds dans l'eau, caméra miroir |
| `Assets/Aquarelle/Generes` | Modèles, matériaux, texture de bruit et Renderer URP |
| `docs` | Tutoriel de l'eau, pas à pas |

- [Fonctionnement, réglages et installation dans un autre projet](Assets/Aquarelle/LISEZ-MOI.md)
- [Tutoriel : coder l'eau aquarelle](docs/TUTORIEL-EAU-AQUARELLE.md)

L'eau de ce dépôt correspond aux étapes 0 à 5 du tutoriel. L'étape 6, qui la rend facile à réutiliser dans un autre projet (perspective, plusieurs personnages, autre échelle), est à appliquer en suivant le texte. La vidéo a été filmée avec l'étape 6.

## Limites

Pensé pour une caméra orthographique qui ne tourne pas, avec une seule lumière directionnelle. Jamais mesuré sur téléphone.
