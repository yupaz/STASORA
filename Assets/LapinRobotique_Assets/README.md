# Lapin robotique – Pack d'assets Unity

Pack complet : personnage riggé et animé, plateformes, portes, mécanismes, ponts, reliefs, décors, végétation, éclairage, signalisation, mobilier, architecture et kit de niveau.
Tous les modèles ont été créés dans Blender et exportés en FBX.

## Organisation

```
LapinRobotique_Assets/
  Unity/Models/<catégorie>/*.fbx     -> à copier dans le dossier Assets de votre projet Unity
  Blender/<catégorie>/*.blend        -> sources modifiables
  Apercus/*.png                      -> rendus d'aperçu (avec le lapin pour l'échelle)
  README.md
```

## Réglages généraux

- **Échelle** : 1 unité = 1 mètre. Le lapin mesure 0,40 m de haut. Tous les assets sont à cette échelle.
- **Axes** : export FBX standard Blender vers Unity (Y haut). Un objet qui « regarde » vers l'arrière dans Unity se corrige par une rotation de 180° autour de Y.
- **Import FBX** : Scale Factor 1, Convert Units activé. Pour le lapin : onglet Rig = **Generic**.
- **Pivots** : sauf mention contraire, le pivot est au centre de la base, au sol (z = 0). Pour les dalles, plateformes et ponts, il est au niveau de la surface de marche. Pour les pièces mobiles, il est sur l'axe de rotation ou de translation.
- **Collisions** : aucune collision n'est incluse dans les FBX. Ajoutez des Box, Capsule ou Mesh Collider selon l'objet.
- **Animations** : 30 images par seconde.

## Matériaux partagés

Les noms sont identiques d'un FBX à l'autre : créez-les une seule fois dans Unity et remappez-les.

| Matériau | Usage | Couleur approx. |
|---|---|---|
| `Coque_principale` | coque claire | gris clair |
| `Coque_secondaire` | pièces secondaires | gris moyen |
| `Joints_Articulations` | joints, pièces sombres | gris très foncé, métallique |
| `Emission_LED` | LED | cyan (0, 217, 255) |
| `Roche_sombre` | rochers et reliefs | gris foncé mat |
| `Feuillage_sombre` | plantes | vert-bleu foncé |

**Important** : l'émission des LED ne passe pas par le FBX. Sur `Emission_LED`, activez Emission et réglez une couleur cyan en HDR (intensité d'environ 2 à 4). Pour éclairer réellement la scène, ajoutez des lumières (Point Light cyan) aux lampes, balises et lanternes.

## Catalogue

### 01 – Personnage (`lapin_robotique.fbx`)
- Objets : `Lapin_Mesh` (1 mesh, 4 matériaux) et `Lapin_Rig` (20 os).
- Clips : **Run** (17 images, boucle, sur place) et **Jump** (60 images, non bouclé, élévation d'environ 8 cm sur le bassin).
- Si votre contrôleur gère déjà la hauteur du saut, réglez « Root Transform Position (Y) » sur Bake Into Pose.
- Noms de clips possibles avec préfixe (`Lapin_Rig|Run`).

### 02 – Plateformes
| Fichier | Objets | Notes |
|---|---|---|
| `plateforme_01` | `Plateforme_01` | 1,20 × 0,80 m, flottante, LED |
| `plateforme_02` | `Plateforme_02` | ø 1,00 m, ronde |
| `plateforme_03` | `Chariot_03`, `Rail_03` | animer le chariot en X (course d'environ ±0,95 m) |

### 03 – Portes
| Fichier | Objets | Animations |
|---|---|---|
| `porte_01` | `Cadre_Porte_01`, `Battant_Gauche_Porte_01`, `Battant_Droit_Porte_01` | décaler chaque battant de ±0,31 m en X pour ouvrir (pas de clip) |
| `porte_02` | `Cadre_Sas_01`, `Trappe_Sas_01` | clips **Open** et **Close** (24 images, rotation de 110°) |

### 04 – Mécanismes
| Fichier | Objets | Clips |
|---|---|---|
| `mecanisme_01` | `Socle_Bouton_01`, `Bouton_01` | **Press** (8 images), **Release** (12) – course de 1,8 cm |
| `mecanisme_02` | `Socle_Levier_02`, `Manche_Levier_02` | **Pull**, **Return** (12 images, 80°) |
| `mecanisme_03` | `Support_Engrenages_03`, `Engrenage_A/B/C_03` | **Spin** (48 images, boucle, cocher Loop Time) |
| `mecanisme_04` | `Base_Piston_04`, `Tige_Piston_04` | **Extend** (15 images), **Retract** (24) – course de 0,24 m |

### 05 – Ponts
| Fichier | Objets | Notes |
|---|---|---|
| `pont_01` | `Culees_Pont_01`, `Tablier_Pont_01` | clips **Raise** (36 images) et **Lower** (30), 85° – vide de 1,00 m |
| `pont_02` | `Structure_Pont_02`, `Tablier_Pont_02` | passerelle suspendue, portée 2,00 m, statique |

### 06 – Reliefs
| Fichier | Objets | Notes |
|---|---|---|
| `roches_01` | `Roche_Petite_01`, `Roche_Moyenne_02`, `Roche_Grande_03` | la grande a des cristaux LED ; dépliés en UV |
| `colonnes_01` | `Colonnes_Basalte_01`, `Pilier_Rocheux_02` | les plus basses colonnes servent de marches |
| `falaise_01` | `Falaise_01`, `Montagne_01` | falaise 3,0 × 1,14 × 1,70 m ; montagne 6,4 × 6,6 × 4,1 m (décor de fond) |

### 07 – Décors
| Fichier | Objets |
|---|---|
| `decor_01` | `Pylone_Haut_01` (1,68 m), `Borne_Lumineuse_02` (0,39 m) |
| `decor_02` | `Tuyau_Droit_01`, `Tuyau_Coude_02`, `Cable_Sol_03` (brides à raccorder) |
| `decor_03` | `Caisse_Petite_01`, `Caisse_Moyenne_02`, `Conteneur_Grand_03` |

### 08 – Végétation
| Fichier | Objets |
|---|---|
| `vegetation_01` | `Champignon_Simple_01`, `Champignons_Groupe_02` (environ 7 000 faces), `Fougere_Cristal_03`, `Herbe_Lumineuse_04` |
| `vegetation_02` | `Arbre_Robotique_01` (1,92 m), `Arbrisseau_Robotique_02` (0,77 m) |

### 09 – Éclairage et signalisation
| Fichier | Objets |
|---|---|
| `eclairage_01` | `Lampadaire_01` (1,60 m), `Potence_04`, `Lanterne_Suspendue_02` (pivot au point d'accroche), `Balise_Sol_03` |
| `signalisation_01` | `Panneau_Fleche_01`, `Panneau_Avertissement_02`, `Terminal_Info_04`, `Enseigne_Holo_Base_03`, `Enseigne_Holo_Panneau_03` (panneau séparé : lui appliquer un matériau transparent ou additif) |

### 10 – Mobilier et architecture
| Fichier | Objets |
|---|---|
| `mobilier_01` | `Banc_01`, `Table_02`, `Console_Controle_03`, `Casier_04` |
| `architecture_01` | `Barriere_01`, `Rambarde_02`, `Escalier_03` (5 marches de 6 cm, monte vers +Y), `Arche_Lumineuse_04` |

### 11 – Kit de niveau (grille de 1 m)
`niveau_01` : `Dalle_Sol_01`, `Dalle_Sol_02`, `Dalle_Bord_03`, `Mur_Droit_04`, `Pilier_Angle_05`.
Dalles : pivot au centre de la face supérieure. Mur et pilier : pivot au centre de la base.

## Rappel : colliders conseillés
Box Collider pour les plateformes, portes, caisses, mobilier et murs ; Capsule pour poteaux, pylônes et troncs ; Mesh Collider pour la porte-sas, les rochers et la falaise ; aucun pour l'herbe, la fougère, les câbles et les enseignes.
