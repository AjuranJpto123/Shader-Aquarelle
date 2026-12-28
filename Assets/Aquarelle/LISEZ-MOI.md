# Shader aquarelle

Scènes : `Scenes/Aquarelle-Prairie.unity` (menu **Aquarelle > Ouvrir la scène Prairie**) et `Scenes/Aquarelle-Eau.unity` (avec la vraie eau).

En Play : ZQSD ou flèches pour marcher, **C** pour comparer avec / sans aquarelle, **R** pour repeindre le monde.

## Comment ça marche

1. **`Aquarelle/Objet`**, sur chaque matériau. Il remplace l'éclairage 3D par des lavis :
   - la lumière est découpée en aplats aux bords irréguliers ;
   - l'ombre change de teinte au lieu de seulement noircir ;
   - la couleur est une *densité de pigment* : moins de pigment laisse voir le papier, plus de pigment fonce et sature ;
   - le monde s'efface dans le blanc du papier au-delà d'un rayon.
2. **`Aquarelle/Papier`**, une passe plein écran : contours qui tremblent, pigment accumulé au bord des taches, trait de crayon léger, grain du papier.

Les motifs sont projetés sur le plan de l'écran mais calculés depuis la position dans le monde. Le papier ne glisse donc pas quand la caméra se déplace. Cela suppose une caméra **orthographique qui ne tourne pas**.

## Réglages à essayer en premier

| Où | Réglage | Effet |
|---|---|---|
| `Generes/Papier.mat` | Pigment accumulé au bord | Contours plus ou moins marqués |
| `Generes/Papier.mat` | Tremblement des contours | Dessin plus ou moins tremblé |
| `Generes/Papier.mat` | Force du trait | Crayon ; décocher « Activer » pour l'enlever |
| Matériaux d'objets | Fondu | Bas = bord sec et net, haut = peinture humide |
| Matériaux d'objets | Teinte des ombres | Ambiance de la scène |
| Matériaux d'objets | Variation des lavis | Taches plus ou moins visibles |
| `Feuillage.mat` | Silhouette effrangée | Découpe du feuillage |
| Objet « Aquarelle (reglages) » | Rayon peint | 0 = tout le monde est peint |

Les réglages de matériaux se voient tout de suite dans la vue Game. La vue Scène montre un aperçu sans papier ni ombres portées, parce que le rendu par défaut de ce projet est en 2D.

## Utiliser vos propres modèles

Créez un matériau `Aquarelle/Objet`, mettez `Generes/Bruit.png` dans « Texture de bruit », votre texture dans « Texture », et laissez « Utiliser les couleurs de sommets » à 0. Pour un personnage qui bouge, cochez « Motif collé à l'objet ».

## Copier dans un autre projet URP

1. Copier le dossier `Aquarelle` (avec les `.meta`). L'Input System doit être installé pour les deux scripts.
2. Dans le Renderer URP du projet, ajouter un **Full Screen Pass Renderer Feature** : matériau `Papier`, Fetch Color Buffer coché, Requirements = Depth, injection avant le post-traitement.
3. Dans l'asset URP, activer les ombres de la lumière principale.

## Limites connues

- Écrit avec le mobile en tête (textures de bruit au lieu de calculs, une seule passe plein écran), mais **jamais mesuré sur un téléphone**.
- Une seule lumière directionnelle : les lumières ponctuelles (sorts, torches) sont ignorées.
- Pas de brouillard, de transparence ni de lightmaps.
- Menu « Reconstruire la scène » : remet les réglages d'origine et écrase les vôtres.
