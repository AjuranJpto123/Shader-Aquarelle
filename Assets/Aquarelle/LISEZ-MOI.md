# Shader aquarelle : mode d'emploi

## L'idée

Deux peintures, deux rôles :

- **l'aquarelle** (`Aquarelle/Objet`) pour le décor : transparente, irrégulière, elle laisse voir le papier ;
- **la gouache** (`Aquarelle/Gouache`) pour ce qui compte dans l'action : opaque, en aplats nets, avec un cerne à l'encre.

La couleur est une *densité de pigment* : moins de pigment laisse voir le papier, plus de pigment fonce et sature. L'ombre change de teinte au lieu de seulement noircir. Une passe plein écran (`Aquarelle/Papier`) ajoute le grain, les contours tremblés et le trait de crayon.

## Peindre vos modèles

| Modèle | Shader | Réglages |
| --- | --- | --- |
| Sol | Objet | « Au bord du monde » : Pâlit |
| Arbre, maison, rocher | Objet | « Au bord du monde » : D'un bloc |
| Herbe, clôture, un seul grand modèle | Objet | « Au bord du monde » : Par pixel |
| Personnage, ennemi, objet à ramasser | Gouache | Couleur et épaisseur du cerne |

Dans tous les cas : `Generes/Bruit.png` dans « Texture de bruit », et votre texture dans « Texture ».

**Vent.** Montez « Souplesse au vent ». « Hauteur de l'objet » convient aux arbres dont le pivot est au pied. Pour l'herbe, choisissez « Alpha des sommets » : 1 au pied, 0 à la pointe.

## Appeler les effets depuis un script

```csharp
// Un seul TachesFluides et un seul EffetsAquarelle par scène.
EffetsAquarelle.Eclabousser(position, couleur, 1f, direction);   // gouttes + tache au sol
EffetsAquarelle.Fumee(position, couleur);
TachesFluides.Tacher(position, couleur, 0.8f);                    // pigment seul

ennemi.GetComponent<PeintureVivante>().Toucher();                 // éclat blanc
ennemi.GetComponent<PeintureVivante>().Fondre();                  // devient une flaque d'encre

dechirure.Ouvrir();                                               // Dechirure, posé sur un Quad
zone.ouverte = true;                                              // ZoneAquarelle : la salle se peint
reglages.palette = automne;                                       // AquarelleScene : fondu automatique
reglages.pluie = 1;
qualite.Choisir(NiveauAquarelle.Basse);
```

`Scripts/DemoFerme.cs` montre tous ces appels dans un petit combat.

## Réglages à essayer en premier

| Où | Réglage | Effet |
| --- | --- | --- |
| `Generes/Papier.mat` | Pigment accumulé au bord | Contours plus ou moins marqués |
| `Generes/Papier.mat` | Tremblement des contours | Dessin plus ou moins tremblé |
| Matériaux Objet | Fondu | Bas = bord sec et net, haut = peinture humide |
| Matériaux Objet | Variation des lavis | Taches plus ou moins visibles |
| Matériaux Gouache | Épaisseur du cerne | Lisibilité |
| `AquarelleScene` | Rayon peint | 0 = tout le monde est peint |
| `AquarelleScene` | Zones seulement | Le monde se peint par salles |
| `TachesFluides` | Durée de la tache | Temps avant que le sol soit propre |
| `LumierePigment` | Vacillement | Flamme |

**Nouvelle palette :** clic droit dans le Project, **Create > Aquarelle > Palette**. L'alpha de chaque couleur est sa force.

## Mobile

Posez `QualiteAquarelle` dans la scène et remplissez ses deux champs. Dans une version compilée, il descend d'un niveau quand la cadence visée n'est pas tenue ; il ne fait rien de lui-même dans l'éditeur.

## Installer dans un projet URP

Par le Package Manager (voir le README), ou en copiant le dossier `Aquarelle` avec ses `.meta`. Dans les deux cas :

1. menu **Aquarelle > Installer le rendu dans ce projet** ;
2. sur la caméra, champ **Renderer** : celui indiqué dans la Console ;
3. un objet avec `AquarelleScene`, et votre personnage dans **Centre**.

Les scripts utilisent l'Input System.

## Limites

- Caméra **qui ne tourne pas** : les motifs sont projetés sur le plan de l'écran. Ils glissent si elle tourne. Pensé pour une caméra orthographique.
- Une lumière directionnelle, 8 `LumierePigment`, 8 zones, 8 objets dans l'eau à la fois. Les composants Light ponctuels sont ignorés.
- Les lumières peintes ne projettent pas d'ombres.
- Les taches fluides sont vues de dessus : un seul étage, dans un carré de 26 m autour du personnage.
- Une seule hauteur d'eau avec reflets par scène.
- Pas de lightmaps, ni de « static batching » pour les objets peints d'un bloc.
- Jamais mesuré sur téléphone.
- Menu « Reconstruire Prairie et Ferme » : remet les réglages d'origine et écrase les vôtres. La scène Eau n'est pas touchée.
