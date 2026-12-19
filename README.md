![Colisage Express](docs/images/banniere.png)

# Colisage Express : add-in SolidWorks

> Anciennement « Calage de meubles ». Depuis la version 1.19.0, seul le nom affiché change. Les profils, les paramètres et le dossier d'installation gardent leur emplacement (`CalageMeubles`) : une nouvelle installation reprend tout. L'ancien `Installer-CalageMeubles.exe` copié dans le dossier d'installation est supprimé.

Cet add-in ajoute un onglet **Colisage Express** dans le volet des tâches de SolidWorks. Il calcule le colisage de meubles sur palettes.

Les contraintes vérifiées sont la surface, la hauteur, le gerbage, la charge, le centre de gravité et le **nombre maximum de meubles par palette**.

## Aperçu

Ces images viennent de la version 1.48. Les données sont un exemple, avec des adresses fictives.

<table>
<tr>
<td width="62%"><img src="docs/images/resultats-palette.png" alt="Onglet Résultats du colisage palette"></td>
<td width="38%"><img src="docs/images/colisage-carton.png" alt="Onglet Carton du colisage carton"></td>
</tr>
<tr>
<td><b>Colisage palette</b> : nombre de palettes par modèle, contrainte limitante et rapport détaillé.</td>
<td><b>Colisage carton</b> : meuble en kit, carton FEFCO, mousse, sachet de quincaillerie.</td>
</tr>
</table>

**Mise en plan générée dans SolidWorks** : vue d'ensemble de la palette pleine avec ses cotes, puis une feuille par colis avec une vue éclatée et une nomenclature.

<table>
<tr>
<td width="50%"><img src="docs/images/mise-en-plan-palette.png" alt="Mise en plan de la palette"></td>
<td width="50%"><img src="docs/images/mise-en-plan-colis.png" alt="Mise en plan d'un colis en kit"></td>
</tr>
</table>

<table>
<tr>
<td width="30%"><img src="docs/images/etiquette-expedition.png" alt="Étiquette d'expédition"></td>
<td width="70%"><img src="docs/images/excel-colis.png" alt="Export Excel d'un colis"></td>
</tr>
<tr>
<td><b>Étiquettes</b> d'expédition et de manutention, sur la 3D et la mise en plan.</td>
<td><b>Export Excel</b> : une feuille par colis, au style de SolidWorks.</td>
</tr>
</table>

Le mode d'emploi complet, avec des captures annotées, est le PDF [Tutoriel Colisage Express](Tutoriel%20Colisage%20Express.pdf).

## Installer (un seul fichier)

Lancez `dist\Installer-ColisageExpress.exe`. C'est le seul fichier à copier ou à transmettre ; il contient tout l'add-in.

1. Windows demande les droits administrateur : acceptez.
2. Fermez SolidWorks s'il est ouvert, puis cliquez sur **Installer**.
3. Démarrez SolidWorks : l'onglet **Colisage Express** apparaît dans le volet des tâches. Pour l'activer ou le désactiver : **Outils > Compléments > Colisage Express**.

La fenêtre reprend l'esprit de l'interface de SolidWorks, sans son logo ni sa marque :

- un bandeau sombre à liseré rouge ;
- les étapes à gauche, avec une coche verte quand elles sont faites ;
- des groupes repliables comme dans le PropertyManager ;
- des boutons à coche verte et croix rouge.

Elle indique aussi la version de SolidWorks détectée, si SolidWorks est ouvert (à fermer avant d'installer), la version de l'add-in déjà installée et s'il s'agit d'une mise à jour.

Ce que fait l'installateur :

- il copie l'add-in dans `C:\Program Files\CalageMeubles` ;
- il l'enregistre dans SolidWorks pour qu'il soit chargé au démarrage ;
- il l'ajoute à **Paramètres > Applications** (ou « Programmes et fonctionnalités ») sous le nom « Colisage Express (add-in SolidWorks) ».

Pour désinstaller, passez par cette liste d'applications, ou relancez l'installateur et cliquez sur **Désinstaller**. Les profils enregistrés sont conservés.

Pour mettre à jour l'add-in, relancez simplement un installateur plus récent : il remplace l'ancienne version.

Options pour un déploiement sans fenêtre (le journal est écrit dans `%TEMP%\CalageMeubles-installation.log`) :

```powershell
.\Installer-ColisageExpress.exe /silencieux
.\Installer-ColisageExpress.exe /desinstaller /silencieux
```

`Installer-ColisageExpress.exe /verifier DOSSIER` extrait les fichiers dans DOSSIER et contrôle l'add-in, sans rien installer.

Bon à savoir :

- L'installateur n'est pas signé numériquement. S'il est transmis par e-mail ou par Internet, Windows SmartScreen peut afficher « Windows a protégé votre ordinateur » : cliquez sur **Informations complémentaires**, puis **Exécuter quand même**.
- Si les droits administrateur sont donnés avec un autre compte que le vôtre, le chargement au démarrage est enregistré pour ce compte-là. Dans ce cas, activez l'add-in une fois dans **Outils > Compléments**.

## Compiler

Aucun Visual Studio n'est nécessaire : le script utilise le compilateur C# fourni par Windows (.NET Framework 4.8) et les DLL d'interopérabilité de SolidWorks installé.

```powershell
.\build.ps1
```

Le script compile le moteur, lance les tests automatiques (la compilation s'arrête si l'un échoue), puis compile l'add-in et l'aperçu dans `bin\`. Il produit enfin l'installateur `dist\Installer-ColisageExpress.exe`. Si SolidWorks est installé ailleurs que dans `C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS` :

```powershell
.\build.ps1 -SolidWorks "D:\SOLIDWORKS Corp\SOLIDWORKS"
```

## Installer depuis les sources (développement)

Cette méthode sert à essayer une version en cours de développement sans refaire l'installateur. Sinon, utilisez `Installer-ColisageExpress.exe`.

1. Placez le dossier du projet à un emplacement **définitif** (par exemple `C:\Outils\CalageMeubles`). L'add-in est chargé depuis `bin\` : si le dossier est déplacé ou supprimé, il faut relancer l'installation.
2. Ouvrez PowerShell **en tant qu'administrateur** dans ce dossier, puis lancez :

   ```powershell
   .\installer.ps1
   ```

   L'avertissement `RA0000` (assembly non signée) est normal et sans conséquence ici.
3. Redémarrez SolidWorks. L'onglet apparaît dans le volet des tâches. Pour l'activer ou le désactiver : **Outils > Compléments > Colisage Express**.

Pour le retirer, fermez SolidWorks puis lancez `.\desinstaller.ps1` (en administrateur).

**Essayer sans SolidWorks :** `bin\CalageMeubles.Apercu.exe --demo` ouvre le même panneau dans une fenêtre, rempli avec un exemple. L'import et la génération d'assemblage n'y sont pas disponibles.

## Utilisation

Le panneau reprend le style du PropertyManager de SolidWorks, sans son logo ni sa marque :

- **Menu** : sous le titre, deux onglets :
  - **Colisage palette** regroupe tout le colisage sur palette, c'est-à-dire les boutons, le profil et les fenêtres Palette, Colisage, Cornière, Filmage, Cerclage, Résultats, Mise en plan et Étiquettes ;
  - **Colisage carton** regroupe le colisage des meubles en kit, avec les fenêtres Panneaux, Mousse, Carton, Cerclage, Mise en plan et Étiquettes.
- Le volet s'adapte à sa largeur : quand on l'élargit, les colonnes des tableaux se partagent la place, les aperçus et schémas grandissent en gardant leurs proportions, et les listes déroulantes s'allongent. Le tableau des panneaux prend la hauteur de ses lignes (5 à 14). Dans un volet étroit, tout garde sa taille d'origine et les tableaux défilent horizontalement.
- **En-tête** : un titre avec l'icône de l'add-in, et une barre d'actions avec **Calculer** (coche verte), **Générer** et **Paramètres**.
- **Encadré « Message »** : il indique quoi faire et le résultat de la dernière action. Il est jaune pour une information, vert pour une réussite, rouge pour une erreur.
- **Groupe « Profil »** : une liste et trois petits boutons (charger, enregistrer, supprimer), comme le groupe « Favoris ».
- **Bouton « Effacer l'onglet »** : il est en haut des onglets Cornière, Filmage, Cerclage et Mise en plan, avec une corbeille rouge.
  - Après confirmation, il remet tous les réglages de l'onglet à leurs valeurs par défaut : aucune cornière, aucun film, aucun cercle ; pour la mise en plan, le titre, le dessinateur et le fond de plan sont vidés, et le contenu et le dossier reprennent leurs valeurs de départ.
  - Les autres onglets, le profil enregistré et les fichiers déjà créés ne sont pas touchés.
  - Cliquez ensuite sur « Calculer » pour mettre les résultats à jour.
- **Onglets à icônes** : Palette, Colisage, Cornière, Filmage, Cerclage, Résultats, Mise en plan, dans l'ordre de la pose. Quand tous les noms ne tiennent pas, l'onglet actif garde le sien et les autres n'ont que leur icône ; le nom apparaît au survol.
- **Groupes repliables** : dans chaque onglet, les réglages sont rangés dans des groupes qu'un clic sur l'en-tête (chevron rond) replie ou déplie.

Contenu des onglets :

- **Onglet Palette** : dimensions, hauteur du plateau, poids à vide, hauteur maximale chargée, charge maximale, débord autorisé. On peut aussi fixer une hauteur maximale et un décalage maximal du centre de gravité (0 = non vérifié), et indiquer le fichier SolidWorks de la palette (facultatif).
- **Onglet Colisage** :
  - **Nombre maximum de meubles par palette** : nombre entier, facultatif. Vide = pas de limite, l'add-in cherche le maximum possible.
  - **Tableau des meubles** : modèle, quantité, **Maximum par palette** (facultatif), dimensions du colis, poids, rotation à 90°, **couchage** (le colis peut être posé sur une autre face), gerbage (niveaux max), hauteur du centre de gravité.
  - **Ajouter le modèle actif** lit dans SolidWorks la boîte englobante et la masse du document ouvert. Le jeu d'emballage indiqué est ajouté de chaque côté.
  - **Calculer** (en-tête) lance le calcul.
- **Onglet Résultats** :
  - Un tableau donne, par modèle, le maximum demandé, le maximum possible, le nombre retenu par palette, la contrainte limitante, le nombre de palettes et le sens de pose.
  - Un rapport détaillé suit, par exemple : « Maximum demandé : 8. Possible : 6. Limité par la charge de la palette. »
  - **Générer une palette pleine** (ou **Générer** dans l'en-tête) crée l'assemblage SolidWorks du modèle choisi : palette, meubles, cornières, film et cerclage.
- **Onglet Mise en plan** : la mise en plan SolidWorks qui montre comment préparer une palette pleine (voir plus bas).
- **Profils** : la palette, le nombre maximum global, le jeu d'emballage, tout le tableau (avec les maxima par modèle), les cornières, le filmage, le cerclage et les réglages de la mise en plan sont enregistrés dans `%APPDATA%\CalageMeubles\Profils\<nom>.json`. Les anciens profils se chargent avec des valeurs par défaut.

## Règles du nombre maximum par palette

- C'est un **plafond, pas un objectif** : l'add-in peut en mettre moins si la surface, la hauteur, la charge, le gerbage ou le centre de gravité l'imposent. Le maximum ne permet jamais de dépasser une autre contrainte.
- Si le champ global et la colonne du modèle sont tous deux remplis, **le plus petit s'applique**.
- Si la quantité dépasse le nombre retenu, les palettes sont remplies jusqu'à ce nombre et **le reste part sur une palette de plus**. Par exemple, 20 meubles avec un maximum de 8 donnent 8 + 8 + 4.
- **0, les nombres négatifs, les décimales et le texte sont refusés**, avec un message qui dit quoi saisir. Cela vaut dans le champ global, dans la colonne du tableau et dans un profil modifié à la main.
- La contrainte limitante affichée est l'une de : maximum saisi, surface, hauteur, gerbage, charge, centre de gravité. En cas d'égalité, toutes sont citées (« Limité par le maximum saisi et la charge de la palette. »).

## Comment le calcul fonctionne

- Chaque palette reçoit **un seul modèle** de meuble.
- **Surface** : la surface est découpée récursivement en blocs, en long ou en travers. Chaque bloc reçoit des colis dans le sens qui convient le mieux (normal, ou pivoté si la rotation est autorisée), et la meilleure combinaison est retenue (recherche « guillotine »). Comparée à l'ancienne pose en deux blocs sur 3 528 tailles de colis, elle n'est jamais moins bonne et place plus de colis dans 8 % des cas. Le débord autorisé agrandit la surface utile.
- **Face de pose (couchage)** : si la case « Couchage » est cochée pour un modèle, l'add-in essaie le colis debout, couché sur le dos (largeur verticale) et sur le côté (longueur verticale). Il garde le sens qui en met le plus par palette ; à égalité, le colis reste debout. Le rapport indique ce que donne chaque sens, et la colonne « Sens de pose » le sens retenu. Couché, le centre de gravité est pris à mi-hauteur. La case est décochée par défaut : un meuble monté doit souvent rester debout.
- **Hauteur** : nombre de couches que permet `hauteur max chargée − hauteur du plateau`.
- **Gerbage** : nombre de niveaux maximal du modèle (1 = non gerbable).
- **Charge** : `charge max ÷ poids d'un colis`.
- **Centre de gravité** : il est calculé avec la palette et chaque colis. La couche du haut, si elle est incomplète, est disposée pour rester centrée. Un nombre qui déséquilibrerait la palette est réduit, et un avertissement l'indique.

## Tests

`bin\CalageMeubles.Tests.exe` (lancé par `build.ps1`) exécute 72 tests, dont les cinq demandés :

| Cas | Test |
|---|---|
| Champ vide | `TestsMaximumParPalette.ChampVide` |
| Maximum inférieur à la capacité réelle | `TestsMaximumParPalette.MaximumInferieurALaCapacite` |
| Maximum supérieur à la capacité réelle | `TestsMaximumParPalette.MaximumSuperieurALaCapacite` |
| Quantité supérieure au maximum | `TestsMaximumParPalette.QuantiteSuperieureAuMaximum` |
| Maximum par modèle combiné au maximum global | `TestsMaximumParPalette.MaximumParModeleCombineAuGlobal` |

S'y ajoutent les refus (0, négatifs, décimales, texte), chaque contrainte limitante, la pose mixte, le débord, les profils (enregistrement, relecture, anciens profils, profils invalides), les cornières, le filmage, le cerclage et la mise en plan : étapes, ordre de pose, nomenclature, vue éclatée (couches écartées, aucune pièce n'en traverse une autre, une bulle par ligne de nomenclature), et une mise en page vérifiée en A3 et en A4 (rien hors du cadre, rien sur le cartouche, aucun texte sur un autre).

## Cornières de protection (onglet Cornière)

L'onglet **Cornière** (entre Colisage et Résultats) ajoute des cornières en L autour de la charge entière, ou autour de chaque meuble. On choisit où les poser :

| Case | Arêtes protégées |
|---|---|
| **Angle** | les 4 arêtes verticales, sur toute la hauteur |
| **Côté** | les 4 arêtes du bas : une aile passe dessous, la charge est rehaussée de l'épaisseur |
| **Dessus** | les 4 arêtes du haut |

- **Schéma** : il montre en orange les arêtes choisies.
- **Réglages** : la largeur d'aile et l'épaisseur se règlent dans l'onglet, puis sont enregistrées dans le profil.
- **Comptées dans le calcul** : l'épaisseur des cornières est ajoutée autour de la charge (ou de chaque meuble) et sur la hauteur. Une charge qui remplissait exactement la palette peut donc ne plus tenir. Exemple : 2 × 2 commodes de 600 × 400 sur 1200 × 800. Pour retrouver la place, autorisez un débord au moins égal à l'épaisseur (onglet Palette).
- **Pas de chevauchement** : les cornières horizontales s'arrêtent contre les cornières d'angle. Sans cornières d'angle, celles qui suivent la longueur couvrent les coins.
- **Génération** : « Générer une palette pleine » crée une pièce SolidWorks par longueur, par exemple `Corniere 50x50x5 L1500.SLDPRT`. Les pièces sont enregistrées dans le dossier indiqué (par défaut `Documents\CalageMeubles\Cornieres`), puis placées dans l'assemblage. Une pièce de même nom déjà présente est réutilisée.
- **Résultats** : le rapport donne, pour une palette pleine, le nombre et la longueur des cornières par emplacement, ainsi que le total en mètres.

## Filmage (onglet Filmage)

L'onglet **Filmage** (entre Cornière et Cerclage) enveloppe la charge d'un film plastique transparent qui protège les meubles :

| Case | Film |
|---|---|
| **Côtés** | film étirable enroulé autour de la charge, du dessus de la palette jusqu'en haut de la charge |
| **Dessus** | coiffe posée sur la charge, qui couvre aussi le haut du film des côtés |

- **Réglages** : épaisseur d'une couche en µm (23 par défaut), nombre de couches sur les côtés (3) et sur le dessus (1). Tout est enregistré dans le profil.
- **Ordre de pose** : cornières, puis film, puis cerclage. Le film passe par-dessus les cornières et le cerclage passe par-dessus le film.
- **Hauteur** : l'épaisseur de la coiffe est comptée dans la hauteur de la palette, comme le feuillard. Le film des côtés n'est pas compté dans la surface : il ne fait que quelques centièmes de mm, et il peut dépasser de la palette de son épaisseur.
- **Génération** : « Générer une palette pleine » crée une pièce SolidWorks transparente à la taille de la charge, par exemple `Film 23um cotes3 dessus1 1210x810x1662.SLDPRT`. La pièce a la vraie épaisseur du film et elle est construite en volume. Elle est enregistrée par défaut dans `Documents\CalageMeubles\Filmage`, puis placée sur la charge. Une pièce de même nom déjà présente est réutilisée.
- **Résultats** : le rapport donne la surface de film posée sur une palette pleine (toutes couches comprises) et son poids (polyéthylène, 920 kg/m³).

## Cerclage (onglet Cerclage)

L'onglet **Cerclage** (entre Filmage et Résultats) ajoute des cercles de feuillard autour de la palette chargée. On règle le nombre de cercles sur chaque axe :

| Réglage | Cercles |
|---|---|
| **Sens de la longueur** | suivent la longueur de la palette (passent par les deux bouts), répartis sur la largeur de la charge |
| **Sens de la largeur** | suivent la largeur de la palette (passent par les deux côtés), répartis sur la longueur de la charge |
| **Horizontal (ceinture)** | entourent la charge, répartis sur sa hauteur |

- **Feuillard** : on règle aussi sa largeur (16 mm par défaut) et son épaisseur (1 mm). Le schéma de l'onglet montre les cercles en bleu, et tout est enregistré dans le profil.
- **Cercles verticaux** : ils passent par-dessus la charge et ses cornières. Là où la palette dépasse de la charge, ils descendent au bord de la palette.
- **Passage dans la palette** (par défaut) : le brin du dessous entre dans la palette par les ouvertures et passe juste sous les planches où sont posés les meubles. La profondeur se règle pour chaque sens, mesurée du dessus de la palette au dessus du feuillard :

  | Sens | Défaut (palette Europe) | Pourquoi |
  |---|---|---|
  | Longueur | 44 mm | planches du dessus (22 mm) + traverses (22 mm) : le feuillard passe sous les traverses, par les ouvertures des fourches |
  | Largeur | 22 mm | juste sous les planches du dessus, entre les traverses |

  Si les deux profondeurs sont égales, les cercles du sens de la largeur passent sous ceux de la longueur. Une profondeur plus grande que la hauteur de la palette est refusée.
- **Passage sous toute la palette** : l'autre choix, où le feuillard passe sous les patins, à même le sol.
- **Palette réelle** : si le fichier SolidWorks de la palette n'a pas la hauteur de l'onglet Palette, les cercles suivent son dessus réel, comme les meubles. Avec le passage sous toute la palette, le brin du dessous reste au sol.
- **Croisements** : les cercles des deux sens se croisent sur le dessus, ceux du sens de la largeur passant par-dessus.
- **Ceintures** : elles passent à l'extérieur des brins verticaux.
- **Répartition** : les cercles sont répartis régulièrement. Avec 2 cercles, ils sont au quart et aux trois quarts de la charge.
- **Hauteur** : l'épaisseur du feuillard sur le dessus est comptée dans la hauteur de la palette (une épaisseur par sens de cercles verticaux). Sur les côtés, le feuillard peut dépasser de la palette de son épaisseur.
- **Génération** : « Générer une palette pleine » crée une pièce SolidWorks par taille de cercle, par exemple `Cerclage 16x1 1200x1660.SLDPRT`. Les pièces sont enregistrées par défaut dans `Documents\CalageMeubles\Cerclage`, puis placées dans l'assemblage avec les meubles et les cornières. Une pièce de même nom déjà présente est réutilisée.
- **Résultats** : le rapport donne le nombre de cercles par sens et la longueur totale de feuillard d'une palette pleine.

## Génération de l'assemblage

« Générer une palette pleine » crée un nouvel assemblage avec la palette, si son fichier est renseigné dans l'onglet Palette (champ « Fichier de la palette »). Il y place le **nombre retenu par palette**, quelle que soit la quantité du tableau.

- **Départ de la pose** (onglet Palette) : les meubles sont poussés contre le coin choisi (avant gauche par défaut), ou centrés. Le repère est celui de SolidWorks en vue de face : avant = côté Z+, arrière = côté Z−, gauche = côté X−, droit = côté X+.
- **Débord** : si la charge dépasse de la palette, le surplus passe du côté opposé au coin, sans jamais dépasser le débord autorisé.
- **Centre de gravité** : il est calculé avec la charge décalée dans le coin. Si un décalage maximal est fixé, il peut donc limiter le nombre de meubles.
- **Sens de la palette** : il est détecté. Si le grand côté du fichier palette n'est pas dans la longueur, elle est tournée de 90°.
- **Hauteur réelle** : les meubles sont posés sur le dessus réel de la palette. Si le fichier ne correspond pas aux dimensions de l'onglet Palette, un avertissement le signale.
- **Erreur de fichier** : si le fichier de la palette est celui du meuble, la génération est refusée avec un message.

Depuis la version 1.1 :

- **Aucune fenêtre supplémentaire** : un document déjà ouvert est réutilisé ; sinon il est chargé sans fenêtre.
- **Une seule insertion** : tous les composants sont insérés en un appel. L'affichage et l'arbre de création sont figés pendant l'opération.
- **SolidWorks est prévenu** qu'une commande est en cours, ce qui suspend ses traitements d'arrière-plan.
- **Commande en cours** : si une commande SolidWorks est ouverte (par exemple « Commencer un assemblage »), la génération est refusée avec un message. Fermez-la (Échap) et relancez.
- **Un seul clic pris en compte** : le panneau est verrouillé pendant l'opération, un deuxième clic est ignoré.
- **Grosses palettes** : au-delà de 60 meubles, une confirmation est demandée.

## Mise en plan de préparation (onglet Mise en plan)

L'onglet **Mise en plan** (le dernier) crée dans SolidWorks un document pour l'atelier : comment préparer une palette pleine du modèle choisi. Après **Calculer**, choisissez le modèle puis cliquez sur **Créer la mise en plan**. L'add-in crée l'assemblage de la palette pleine (comme « Générer ») et l'enregistre, puis il crée sa mise en plan (`.SLDDRW`).

| Contenu (cases à cocher) | Ce que montre la mise en plan |
|---|---|
| **Vues d'ensemble cotées** | vues de face, de gauche et de dessus, et une vue 3D, ombrées avec arêtes (le film transparent laisse voir les meubles). Les cotes donnent la longueur, la largeur et la hauteur hors tout, cornières, film et feuillard compris. |
| **Vue éclatée avec repères** | une vue 3D de la palette avec les pièces écartées dans l'ordre de montage : la palette en bas, les couches de meubles séparées, les cornières tirées vers l'extérieur de l'arête qu'elles protègent, puis le film et les cercles au-dessus. Des bulles numérotées renvoient aux lignes de la nomenclature, placée à côté. |
| **Plan de chaque couche** | une feuille par couche (les couches identiques qui se suivent sont regroupées). Vue de dessus cotée (palette, et charge si elle ne couvre pas le plateau) : meubles numérotés dans l'ordre de pose, face avant du meuble en trait épais, coin de départ et avant de la palette. Vue 3D de la pile jusqu'à cette couche, en traits épais pour elle, avec la hauteur atteinte cotée et les numéros de pose. Tableau « Position des meubles » : dimensions posées, distance aux bords gauche et avant de la palette, sens de la face avant. Avec beaucoup de meubles sur un petit format, le tableau passe sur une feuille « … (positions) ». |
| **Étapes de préparation** | dans l'ordre : préparer la palette, cornières du bas, chaque couche (sens des meubles, hauteur atteinte), cornières, filmage, cerclage (où passer chaque cercle), contrôle de la hauteur, du poids et du centre de gravité. Chaque étape est une carte : numéro, case à cocher, consignes et vignette 3D de la palette après l'étape (ce que l'on pose en traits épais, le reste en traits fins, le film transparent). Les cartes sont disposées pour tenir sur le moins de feuilles possible (texte un peu plus petit seulement si cela évite une feuille). |
| **Nomenclature** | palette, meubles, cornières par longueur, film et cercles, une colonne par information : repère, désignation, quantité, dimensions, poids, pose ou emplacement. Les caractéristiques de la palette pleine sont aussi en tableau (libellé, valeur). |

- **Feuilles** : « Ensemble » (vues et caractéristiques), « Éclaté » (vue éclatée, repères et nomenclature), une feuille par couche (« Couche 1 », « Couches 2 à 4 »…), puis « Étapes ». Sans la vue éclatée, la nomenclature est sur la feuille « Ensemble ». Elle passe sur une feuille à part si elle ne tient pas.
- **Vue éclatée** : l'add-in enregistre un second assemblage, `… éclaté.SLDASM`, avec les mêmes pièces écartées (ce n'est pas un éclaté SolidWorks : la position de chaque pièce est calculée, quelle que soit l'orientation du meuble). Les couches sont écartées de 150 à 400 mm selon leur hauteur. Avec les cornières de chaque meuble, les meubles d'une couche s'écartent aussi les uns des autres, chacun avec ses cornières. Chaque bulle vise une pièce visible de sa ligne, loin des autres cibles.
- **Format** : A3 ou A4 paysage, avec le cadre et le cartouche de l'add-in (titre, modèle, palette, dessiné par, date, numéro de feuille). Avec « Fond de plan par défaut », la feuille garde le fond du modèle de mise en plan de SolidWorks, et le titre et le dessinateur sont mis dans les propriétés du document, que son cartouche peut reprendre.
- **Fond de plan importé** : le champ **Fond de plan** (onglet Mise en plan, groupe Feuille) reçoit un fond de plan SolidWorks (`.slddrt`), par exemple celui de votre entreprise. Il remplace le cadre et le cartouche de l'add-in sur chaque feuille, au format A3 ou A4 choisi. Indiquez la taille de son cartouche (**Cartouche**, largeur × hauteur en mm, depuis le coin bas droit de la feuille, de 40 × 20 à 200 × 80 mm) : rien n'est dessiné dans cette zone. Le cartouche peut reprendre les propriétés du document : `$PRP:"Titre"`, `"Modèle"`, `"Palette"`, `"Nombre de meubles"`, `"DessinePar"`. Champ vide : cadre et cartouche de l'add-in.
- **Projection européenne** : la vue de dessus est sous la vue de face, la vue de gauche à sa droite. Les échelles sont normalisées (1:10, 1:15, 1:20…).
- **Aperçu** : l'onglet montre les feuilles avant de les créer, avec des vues simplifiées. Les flèches changent de feuille, un double-clic agrandit.
- **Fichiers** : les assemblages et la mise en plan sont enregistrés dans le dossier choisi (par défaut `Documents\CalageMeubles\Mises en plan`), par exemple `Palette Commode 20 meubles.SLDASM`, `Palette Commode 20 meubles éclaté.SLDASM` et `.SLDDRW`. Si ce nom est déjà pris, un numéro est ajouté (« (2) ») : rien n'est écrasé. Les fichiers du meuble et de la palette ne sont jamais réenregistrés.

## Colisage carton : meubles en kit (menu Colisage carton)

Pour un meuble livré démonté, en panneaux. Le calcul se refait à chaque modification, et le bouton **Calculer le carton** l'affiche aussi dans l'encadré « Message ». Le profil enregistre aussi le kit.

### Fenêtre Panneaux

- **Extraire d'un assemblage SolidWorks** : ouvrez le meuble monté dans SolidWorks, puis cliquez sur **Extraire les panneaux de l'assemblage actif**.
  - Toutes les pièces sont lues, sous-assemblages compris. Une pièce multicorps active fonctionne aussi : chaque corps devient un panneau.
  - Les composants supprimés, cachés, enveloppes ou exclus de la nomenclature sont ignorés. Les composants allégés sont résolus pour lire leur géométrie. Rien n'est modifié ni enregistré.
  - Chaque corps est mesuré dans son propre repère : sa plus grande face plane donne l'épaisseur, et sa plus longue arête la longueur. Un panneau modélisé de biais est donc bien mesuré.
  - Les pièces identiques (même nom, mêmes cotes, même poids) forment une ligne avec une quantité. Le nom vient du composant, sans son numéro d'instance.
  - Le poids vient du matériau de la pièce. Sans matériau, il reste à 0 et un message demande de le saisir.
  - **Tri** :
    - les pièces Toolbox et celles dont la plus grande cote ne dépasse pas le seuil (250 mm par défaut) vont dans le sachet de quincaillerie ; leur poids total peut remplacer celui du sachet ;
    - les pièces plus épaisses que l'épaisseur max (50 mm par défaut), comme un pied massif, sont signalées à part et non mises dans les couches ;
    - tout le reste devient un panneau.
  - Si le tableau contient déjà des panneaux, l'add-in demande s'il faut les remplacer ou ajouter les nouveaux à la suite.
  - Les deux seuils et la case du sachet sont enregistrés dans le profil.
- **Panneaux du meuble** : un tableau, une ligne par panneau (nom, quantité, longueur, largeur, épaisseur, poids).
- **Intercalaires en carton** : un morceau de carton de la taille de la pile entre deux couches de panneaux. On règle son épaisseur et son grammage. En option, on en ajoute aussi au fond du carton et sur le dessus. La case **Mettre des intercalaires en carton** (cochée par défaut, gardée dans le profil) les supprime tous quand elle est décochée : la pile est moins haute et plus légère, l'épaisseur saisie est gardée pour plus tard.
- **Sachet de quincaillerie** : dimensions et poids. Il est logé dans une zone libre d'une couche assez épaisse ; sinon il est posé sur la pile, avec un intercalaire dessous.
  - **Le sachet peut traverser plusieurs couches de panneaux** (coché par défaut) : un sachet plus épais qu'une couche est logé au milieu des panneaux, dans un vide libre de plusieurs couches superposées (le moins de couches possible) plutôt que sur la pile. L'intercalaire et la mousse entre ces couches sont découpés à sa place ; les couches du dessus gardent son passage libre. Le rapport, les étapes, la mise en plan et l'assemblage SolidWorks le montrent.
  - **Cales en polystyrène** (case à cocher) : elles bloquent le sachet pour qu'il ne bouge pas.
    - Dans une couche : le reste de la zone du sachet est rempli de cales de l'épaisseur de la couche, et une cale est posée sur le sachet s'il est plus fin d'au moins 5 mm.
    - Sur la pile : un cadre de cales de l'épaisseur du sachet l'entoure jusqu'aux bords de la pile.
    - Réglages : masse volumique (20 kg/m³ par défaut) et vide minimal à caler (10 mm par défaut : un vide plus étroit ne reçoit pas de cale).
    - Les cales apparaissent dans la pile 3D et dans la vue des couches (marquées PS). Le rapport donne la taille et la place de chacune, et leur poids est compté dans le colis.
- **Empilage optimisé** :
  - les panneaux sont posés à plat, côté le plus long en longueur ;
  - le fond de la pile a la taille du plus grand panneau ;
  - les petits panneaux se rangent côte à côte dans une même couche, tournés d'un quart de tour si besoin ;
  - plusieurs ordres de pose sont essayés et le moteur garde la pile la moins haute, avec les plus grands panneaux en bas ;
  - l'écran montre la pile en 3D et la vue de dessus de chaque couche : panneaux numérotés dans l'ordre de pose, sachet marqué Q, zones à caler hachurées.

### Fenêtre Mousse

- **Mousse entre les couches** : une feuille de mousse de la taille de la pile, posée sur chaque couche, contre les panneaux. L'intercalaire en carton reste au-dessus ; décochez « Mettre des intercalaires en carton » pour ne garder que la mousse.
  - Types courants : polyéthylène 2, 5 ou 10 mm, papier bulle 4 mm, polyuréthane 20 mm, ou épaisseur et masse volumique personnalisées.
  - En option, une feuille aussi au fond du carton et sur le dessus.
  - L'épaisseur de la mousse est comptée dans la hauteur de la pile, et son poids dans le colis.
- **Protection des chants** : une bande de mousse sur les quatre côtés de la pile, contre les bords des panneaux. Le carton est agrandi de 2 × cette épaisseur en longueur et en largeur. 0 = sans.
- **Pile protégée** : la pile en 3D, mousse en vert, avec le nombre de feuilles, leur surface, le volume et le poids de mousse.
- Le rapport (fenêtre Carton) donne les étapes : garnir les côtés, poser la mousse puis l'intercalaire après chaque couche.

### Fenêtre Carton

- **Carton ondulé** : simple cannelure B (3 mm), C (4 mm), double cannelure BC (7 mm), ou épaisseur et grammage personnalisés.
- **Style d'emballage** :
  - FEFCO 0201 (caisse américaine, carton classique) : les rabats se rejoignent au milieu ;
  - FEFCO 0203 : carton classique dont les rabats se recouvrent sur toute la largeur ;
  - boîte à couvercle (FEFCO série 03) : un fond et un couvercle emboîté, s'ouvre comme une boîte. **Hauteur du couvercle** : 0 = couvercle intégral ;
  - portefeuille (FEFCO série 04) : une seule feuille pliée autour des panneaux, s'ouvre comme un livre.
  - Le schéma, le patron à plat (une ou deux feuilles), la surface, le poids, le rapport et les consignes de la mise en plan suivent le style choisi.
- **Poids maximum d'un carton** (fenêtre Carton, groupe Dimensions) : avec la case « Faire un deuxième carton (ou plus) si le poids maximum est dépassé », un kit trop lourd est réparti en plusieurs cartons, chacun sous ce poids.
  - Le poids comparé est celui du colis entier : panneaux, intercalaires, mousse, sachet, cales, carton et cerclage.
  - Les panneaux les plus lourds sont placés d'abord, chacun dans le premier carton où il tient ; le sachet de quincaillerie va dans le carton 1. Un panneau plus lourd que le maximum à lui seul reste seul dans son carton (signalé en rouge).
  - Un bandeau « Carton affiché » apparaît en haut du menu : schémas, rapport, cerclage, mise en plan et **Générer** portent sur le carton choisi. Les étiquettes sont numérotées (colis 1/2, 2/2), l'export Excel contient une feuille « Cartons » (vue d'ensemble) puis une feuille par colis (« Colis 1 », « Colis 2 »…) qui reprend, section par section, le résumé, les panneaux et réglages, le poids, l'empilage, le carton et son cerclage, la nomenclature et les étapes (v1.46), et **Vers la palette** envoie un modèle par carton (« Armoire — carton 1/2 »…).
  - 0 kg = pas de limite. Case décochée : un seul carton, avec un avertissement s'il est trop lourd.
- **Plusieurs cartons dans le même assemblage** (fenêtre Carton, groupe Assemblage SolidWorks) : quand le kit est réparti en plusieurs cartons, **Générer** les met tous dans un seul assemblage, chacun avec son contenu et ses feuillards.
  - **Espacement entre les cartons (mm)** : vide laissé entre deux cartons voisins, feuillards compris (200 mm par défaut, 0 = cartons collés).
  - **Disposition** : côte à côte (chaque carton derrière le précédent), bout à bout (vers la droite) ou empilés. Le carton 1 reste à sa place.
  - Les pièces identiques d'un carton à l'autre ne sont créées qu'une fois. Case décochée : seulement le carton affiché en haut du menu.
- **Export** (dernier onglet des deux menus, Colisage palette et Colisage carton) : toutes les données vers un classeur Excel (.xlsx), une feuille par sujet. Le fichier est écrit par l'add-in, sans Excel : il s'ouvre dans Excel ou LibreOffice. Les longueurs sont en mm, les poids en kg, et les nombres restent des nombres (on peut faire des sommes ou des filtres). Depuis la v1.43, le classeur reprend le thème de SolidWorks : bandeau de titre anthracite liseré de rouge, en-têtes gris foncé, lignes alternées, ligne de total grisée, police Segoe UI, quadrillage d'Excel masqué, en-tête figé quand la feuille n'a qu'un tableau, onglet du résumé en rouge, impression A4 paysage sur une page de large avec un pied de page signé et numéroté.
  - Colisage palette : Résumé (palette, maximum global), Modèles (le tableau saisi), Résultats (par modèle : maximum demandé, maximum possible, nombre retenu, contrainte limitante, nombre de palettes), Palettes (poids, hauteur, centre de gravité de chaque palette), Plan de pose (position de chaque meuble), Protections (cornières, cercles, film), Nomenclature, Étapes.
  - Colisage carton : Résumé, Panneaux et réglages, Poids élément par élément, Empilage (position de chaque pièce, couche par couche), Carton (dimensions, feuilles à plat, cerclage), Nomenclature, Étapes.
  - Chaque sujet se coche ou se décoche ; le calcul est refait avant l'export. Sans calcul valide, seules les données saisies sont exportées. Si le fichier est déjà ouvert dans Excel, l'add-in demande de le fermer.
- **Vers la palette** (bouton en haut du menu Colisage carton) : le carton calculé devient un modèle de colis du tableau de **Colisage palette** (onglet Colisage), pour le palettiser :
  - cotes extérieures du carton, feuillard compris s'il est cerclé (arrondies au dixième de mm supérieur), poids total du colis et hauteur du centre de gravité (pondérée par le poids des panneaux et du sachet) ;
  - posé à plat, il peut tourner d'un quart de tour ; nom = nom du meuble (« Meuble en kit » s'il n'en a pas) ;
  - un modèle de même nom est mis à jour (sa quantité, son maximum par palette et ses options sont gardés), sinon il est ajouté avec une quantité de 1 ;
  - le menu Colisage palette s'ouvre sur la ligne : saisissez la quantité, puis **Calculer**. Ce modèle n'a pas de fichier SolidWorks : le calcul, les cornières, le cerclage, le filmage et les étiquettes fonctionnent, mais **Générer** et la mise en plan SolidWorks de la palette demandent le fichier du colis (colonne Fichier).
- **Assemblage SolidWorks** (bouton **Générer** en haut, ou **Générer l'assemblage** dans la fenêtre Carton), comme pour la palette :
  - chaque pièce du colis devient une pièce SolidWorks en volume : panneaux, intercalaires, mousse, sachet, cales en polystyrène, carton et cercles de feuillard ;
  - une pièce par sorte et par taille (« Panneau Côté 1800x500x18.SLDPRT »), enregistrée dans le dossier choisi (par défaut `Documents\CalageMeubles\Colis en kit`) et réutilisée si elle y est déjà ;
  - chaque composant est placé là où le calcul l'a posé, tourné d'un quart de tour si besoin ; la boîte à couvercle donne deux pièces, le fond et le couvercle emboîté ;
  - le carton est transparent pour voir les panneaux ; l'assemblage n'est pas enregistré.
- **Dimensions** :
  - le jeu par côté s'applique aussi en hauteur ;
  - la patte de collage ferme le tube du carton ;
  - au-delà du poids maximal, le moteur conseille de partager le kit (0 = non vérifié).
- **Résultat** :
  - dimensions intérieures (pile + 2 × jeu) et extérieures (+ 2 × épaisseur) ;
  - patron à plat : 2 × (L + l) + 4 × épaisseur + patte, sur hauteur + 2 × épaisseur + 2 rabats ;
  - surface, poids du carton et poids du colis ;
  - la pile dans le carton en 3D, le patron avec ses plis, et un rapport qui donne les consignes de préparation couche par couche.
- Les cotes du patron sont celles d'un calcul simple : le cartonnier ajuste les plis à son outillage.

### Fenêtre Cerclage

Les feuillards autour du carton, comme le cerclage de la palette.

- **Nombre de cercles sur chaque axe** (0 à 10) :
  - sens de la largeur : le tour par le dessus, les deux côtés et le dessous, réparti sur la longueur du carton (le plus courant) ;
  - sens de la longueur : par les deux bouts, réparti sur la largeur ; il passe par-dessus les précédents ;
  - horizontal : des ceintures réparties sur la hauteur, à l'extérieur des cercles verticaux.
  - Les cercles sont répartis régulièrement : 2 cercles se placent au quart et aux trois quarts.
- **Conseil** : un cercle dans le sens de la largeur tous les 60 cm de longueur environ (1 à 4), plus un dans le sens de la longueur au-delà de 25 kg. Le bouton **Appliquer le conseil** le reprend. L'add-in signale aussi un nombre trop faible, un feuillard polypropylène au-delà de 40 kg, et l'absence de protège-coins.
- **Feuillard** : polypropylène (PP, 910 kg/m³) ou polyester (PET, 1 380 kg/m³), largeur, épaisseur, recouvrement à la soudure, et protège-coins en option (4 par cercle).
- **Résultat** : le carton cerclé en 3D, la position et la longueur de chaque cercle, le feuillard total en mètres, son poids (compté dans le colis) et les dimensions du colis cerclé. Le rapport ajoute l'étape « Cercler le carton ».

### Fenêtre Mise en plan

La même fenêtre que la mise en plan de la palette, pour le colis en kit. Le bouton **Créer la mise en plan** crée et enregistre un .SLDDRW, avec l'aperçu des feuilles juste en dessous.

- **Contenu** (cases à cocher) :
  - **Vues d'ensemble cotées** : face, gauche et dessus du carton cerclé, vue 3D et tableau des caractéristiques (dimensions intérieures et extérieures, colis cerclé, patron, poids).
  - **Vue éclatée avec repères** : couches et séparations écartées dans l'ordre de pose, avec des bulles qui renvoient à la nomenclature.
  - **Plan de chaque couche** : vue de dessus cotée avec les panneaux numérotés, le sachet (Q), les cales (PS) et les zones à caler (hachures) ; vue 3D de la pile jusqu'à cette couche ; position de chaque pièce depuis le coin avant gauche.
  - **Étapes de préparation** : préparer le carton, une étape par couche avec ses séparations, le sachet, fermer, cercler, contrôler, chacune avec une case à cocher et une vignette 3D.
  - **Nomenclature** : panneaux, intercalaires, mousse, bandes des chants, sachet, cales, carton, cercles et protège-coins.
- **Feuille** : A3 ou A4 paysage, ou le fond de plan par défaut. Fond de plan importé (.slddrt), zone du cartouche, titre et « Dessiné par » fonctionnent comme pour la palette. Les propriétés du document sont « Titre », « Meuble », « Nombre de panneaux », « Carton », « Poids » et « DessinePar ».
- **Fichiers** : le dossier d'enregistrement. Le fichier s'appelle par exemple « Kit Armoire 12 panneaux.SLDDRW ». Si ce nom est déjà pris, un numéro est ajouté : rien n'est écrasé.
- Les panneaux d'un kit ne sont pas des pièces SolidWorks. Toutes les feuilles sont donc dessinées (traits et notes, vues 3D aux arêtes cachées ôtées), sans assemblage ni vue de modèle.
- Les réglages sont enregistrés dans le profil. Le bouton **Effacer** de la fenêtre les remet à leurs valeurs par défaut.

## Étiquettes (onglet Étiquettes, dans les deux menus)

Le même onglet existe dans **Colisage palette** et dans **Colisage carton**. Il prépare les étiquettes à coller sur le colis.

- **Pictogrammes de manutention** (symboles ISO 780) : Fragile, Haut (deux flèches), Craint l'humidité, Ne pas gerber, et Limite de gerbage avec la charge maximale en kg. Ils sont réunis sur une étiquette de manutention et répétés en pied de l'étiquette d'expédition.
- **Étiquette d'expédition** : expéditeur, destinataire (en grand) et pays de destination, n° de commande, référence. Le contenu, le poids brut, le poids net, les dimensions et le numéro de colis « 1 / N » viennent du calcul.
  - Palette : une étiquette par palette du modèle choisi, avec la hauteur et le poids de chaque palette.
  - Carton : le colis du kit, aux dimensions du carton cerclé s'il y a des cercles.
- **Exportation** : pays d'origine, code SH (douane), Incoterm, remarque libre et, pour la palette, la mention « Palette traitée NIMP 15 ». L'add-in signale un destinataire ou un expéditeur manquant, et un code SH ou un Incoterm manquant quand le pays de destination diffère du pays d'origine.
- **Impression** :
  - formats 100 × 150 mm (imprimantes d'étiquettes), A6 ou A5 ;
  - nombre d'exemplaires par colis (2 par défaut, pour deux faces opposées) ;
  - libellés en français et en anglais (« HAUT / THIS WAY UP », « Poids brut / Gross weight »).
- **Imprimer** imprime chaque étiquette à la taille réelle, une par page, sur l'imprimante choisie (« Microsoft Print to PDF » donne un PDF). **Images PNG** enregistre chaque étiquette à 300 points par pouce. Un fichier existant n'est jamais écrasé.
- Les réglages sont enregistrés dans le profil, séparément pour la palette et pour le carton. Le bouton **Effacer** les remet à leurs valeurs par défaut.

### Mise en plan des colis d'un kit

La mise en plan du colisage carton couvre tous les colis (tous les cartons d'un kit partagé) :

1. **Ensemble des colis** : les colis en 3D, numérotés et rangés comme dans l'assemblage (disposition et espacement de
   l'onglet Assemblage), avec le tableau des colis (carton extérieur, poids, panneaux) et les caractéristiques de l'envoi.
2. **Nomenclature** de toutes les pièces : les pièces identiques d'un colis à l'autre sont réunies, la dernière colonne
   dit dans quels colis elles sont (« colis 1 : 2 ; colis 2 : 3 »). Elle continue sur une autre feuille si elle est longue.
3. **Une feuille par colis** (« Colis 1 », « Colis 2 »…) : son éclaté avec repères et la nomenclature de ce qu'il contient,
   puis ses couches, ses étapes et ses étiquettes si elles sont cochées.

Optimisations (v1.40) :
- les colis identiques (même carton, mêmes pièces aux mêmes places) n'ont qu'une feuille, « Colis 2 à 4 » ;
- une seule feuille d'étiquettes pour tous les colis, à la fin (modèle : colis 1) ;
- avant l'envoi à SolidWorks, les traits en double ou alignés bout à bout sont réunis (`DessinPlan.Simplifier`) :
  environ 10 % de traits en moins à tracer, même dessin.

Avec un seul colis : vue d'ensemble cotée du carton, puis l'éclaté avec sa nomenclature (la nomenclature n'a sa propre
feuille que si l'éclaté n'est pas coché). Calcul : `PlanColisKit`, `MiseEnPage.FeuillesColisKit` (testés).

### Obscurcissement du code livré (v1.48)

Le moteur (`CalageMeubles.Core.dll`) et l'add-in (`CalageMeubles.AddIn.dll`) embarqués dans l'installateur sont obscurcis
par [Obfuscar](https://www.obfuscar.com/) 2.2.50 (licence MIT) : noms des classes, méthodes et champs remplacés, textes
masqués. Réglages dans `obfuscar.xml` ; `build.ps1` lance l'outil après les tests (`-SansObscurcissement` pour s'en passer).

- L'outil n'est pas dans le dépôt : copier le dossier `tools` du paquet NuGet `Obfuscar` 2.2.50 dans `outils\obfuscar`.
- Restent lisibles, par `[Obfuscation(Exclude = true, ApplyToMembers = true)]` : `CalageAddin` (appelée par SolidWorks
  et COM), les classes `[DataContract]` (noms enregistrés dans les profils et `parametres.json`) et les énumérations.
- Les tests tournent sur le code normal (Obfuscar ne sait pas réécrire leur assemblage). Le code obscurci est contrôlé
  par l'aperçu obscurci, qui dessine tous ses écrans (172, identiques octet pour octet à ceux du code normal).
- `obj\obfusque\Mapping.txt` donne les anciens noms : il sert à relire un journal d'erreur. Ne pas le distribuer.

### Mise à jour par-dessus une version installée (v1.44)

L'installateur dépose une copie de lui-même dans le dossier d'installation pour la désinstallation. Si l'ancienne copie est en lecture seule, cachée ou encore ouverte, elle est déverrouillée ou écartée sous un nom `.old` (supprimé à l'installation suivante) au lieu de bloquer avec « Copie refusée ». Si la copie échoue quand même, l'installation continue avec un avertissement : l'ancienne copie sert toujours à désinstaller. `/verifier` contrôle ces trois cas dans un dossier d'essai.

### Auteur et droits (v1.42)

© 2026 LENDOMER Gabriel. Tous droits réservés. La mention vient d'un seul endroit, `src/Core/Auteur.cs`, et figure :
dans les propriétés Windows des fichiers (Société, Copyright), l'en-tête du panneau et de l'installateur, le bas de la
fenêtre Paramètres, la description de l'add-in dans Outils > Compléments, la ligne « Colisage Express — © … » du
cartouche des mises en plan, les propriétés « Créé avec » et « Copyright » des pièces, assemblages et mises en plan
générés, et les classeurs Excel (ligne « Créé avec » du résumé, auteur dans les propriétés du fichier). Testé par
`TestsAuteur`. Le zip de distribution contient `LICENCE.txt`.

### Performances de la génération (v1.41)

Mesures du journal (palette de 20 meubles, mise en plan de 6 feuilles : 20 s en tout) : configurations 4,3 s,
chaque feuille environ 0,9 s (dont 0,7 s pour créer la feuille et son fond), enregistrement final 2,8 s.
- Après l'insertion des composants et avant l'enregistrement de la mise en plan : reconstruction de ce qui a changé
  (`EditRebuild3`) au lieu d'une reconstruction forcée de tout (`ForceRebuild3`).
- Configurations : retour au colis complet pendant que l'affichage est figé (un seul rafraîchissement).
- Paramètres > Génération dans SolidWorks > Configurations : « Non » génère sans les configurations (plus rapide).
- Noms des vues du modèle lus une fois par mise en plan ; journal détaillé par feuille (feuille et vues, traits, notes).

### Configurations pour voir l'intérieur des colis

Les assemblages générés (palette pleine, colis en kit, un ou plusieurs cartons) reçoivent des configurations, visibles dans
l'onglet ConfigurationManager de SolidWorks. Dans chacune, les composants à cacher sont **supprimés** ; la configuration
d'origine reste le colis complet et redevient active à la fin.

| Palette | Colis en kit |
| --- | --- |
| 01 Sans film | 01 Sans cerclage (feuillards et étiquettes) |
| 02 Charge nue (film, cerclage, cornières, étiquettes retirés) | 02 Carton retiré |
| 03 Couche 1, 04 Couches 1 à 2… (couches du dessus retirées) | 03 Panneaux et sachet (calage retiré) |
| Coupe, avant retiré (rangées avant retirées) | Couche 1, Couches 1 à 2… (carton par carton) |

Une configuration qui ne retirerait rien (par exemple « Sans film » sans film) n'est pas créée ; au-delà de 20 couches,
pas de configuration par couche. L'assemblage éclaté de la mise en plan n'en reçoit pas. La liste est calculée sans
SolidWorks (`ConfigurationsColis`, testée).

### Étiquettes sur le colis : assemblage 3D et mise en plan

Le groupe **Sur le colis** de l'onglet Étiquettes pose les étiquettes sur le colis lui-même.

- **Placer les étiquettes sur le colis** (coché par défaut) : les étiquettes apparaissent dans l'assemblage SolidWorks et sur la mise en plan.
- **Face** : avant (la face de la vue de face), arrière, gauche (côté X−), droite (côté X+) ou dessus. C'est la face du premier exemplaire. Avec 2 exemplaires, le second va sur la face opposée ; avec 3 ou 4, sur les deux autres côtés (depuis le dessus : avant, arrière, puis droite).
- Sur chaque face, l'étiquette de manutention et l'étiquette d'expédition sont côte à côte, centrées, un peu au-dessus du milieu de la hauteur.
  - Palette : sur la charge (meubles et film), au-dessus du plateau.
  - Carton : sur les faces du carton.
- Une face trop basse reçoit les étiquettes couchées. Si elles ne tiennent toujours pas, elles vont sur le dessus, avec une remarque dans l'onglet. La ligne sous la liste résume où elles sont posées.
- **Assemblage 3D** : chaque étiquette est une plaque de 0,5 mm collée contre la face. Elle est orange pour la manutention et blanche pour l'expédition.
  - L'image de l'étiquette (PNG enregistré à côté de la pièce) lui est appliquée en décalque.
  - Palette : pièces dans `Documents\CalageMeubles\Etiquettes` (à côté du dossier des cornières).
  - Carton : pièces dans le dossier des pièces du kit. Quand le kit est en plusieurs cartons, chacun porte sa propre étiquette d'expédition « colis i / n ».
  - Le nom du fichier porte une empreinte du contenu : une étiquette modifiée (adresse, numéro…) donne une nouvelle pièce, et une pièce existante n'est jamais écrasée.
- **Mise en plan** (palette et carton) :
  - le contour des étiquettes est dessiné sur les vues de face, de gauche, de dessus et 3D qui montrent leur face, avec le repère **M** (manutention) ou **E** (expédition) ;
  - une ligne « Étiquettes » s'ajoute aux caractéristiques ;
  - avec « Vues d'ensemble » cochée, une feuille **Étiquettes** termine la mise en plan. Elle montre les étiquettes telles qu'imprimées (taille réelle, ou réduites si la place manque) et chaque face étiquetée vue de face, à l'échelle, avec la place de chaque étiquette.

## Paramètres (bouton en haut du panneau)

Le bouton **Paramètres**, à côté de « Calculer » et « Générer », ouvre une fenêtre :

| Réglage | Choix |
|---|---|
| **Thème** | Clair (gris, comme SolidWorks, par défaut), Sombre, Contraste élevé |
| **Taille du texte** | Normale (9 pt), Grande (10 pt), Très grande (11 pt) |
| **Langue** | Français (par défaut) ou English |
| **Longueurs** | millimètres, centimètres, mètres ou pouces |
| **Masses** | kilogrammes ou livres |

- Le panneau se redessine aussitôt. Tout ce qui est saisi est gardé et converti dans les nouvelles unités, ainsi que le profil choisi, les résultats et l'onglet ouvert.
- Les libellés suivent l'unité choisie, par exemple « Longueur (po) » ou « Charge max (lb »).
- Les choix sont enregistrés dans `%APPDATA%\CalageMeubles\parametres.json` et servent pour tous les profils.
- Seule la saisie change d'unité. Les profils, les calculs, le rapport et la mise en plan restent en mm et en kg, et l'épaisseur du film en µm. Un profil enregistré en pouces se relit donc à l'identique en mm.
- Les valeurs relues sont ramenées au centième de mm (ou de kg). Le calcul donne le même rapport, que la saisie soit en mm, en cm ou en pouces et livres.
- **Langue** : en anglais, tout passe en anglais : le panneau, les bulles d'aide, les messages, le rapport et les feuilles de la mise en plan (titres, cartouche, légendes, étapes, nomenclature). Les nombres suivent la langue (« 1 200,5 » en français, « 1,200.5 » en anglais).
- Ce qui ne change pas de langue :
  - les noms saisis (modèles, palette, profils) ;
  - les noms des fichiers créés (« Corniere 50x50x5 L1644.SLDPRT »…) ;
  - les propriétés du document reprises par un fond de plan (`Titre`, `Modèle`, `Palette`, `Nombre de meubles`, `DessinePar`), pour que le cartouche reste rempli ;
  - le programme d'installation et le journal de diagnostic, qui restent en français.
- Les traductions sont dans `src/Core/Traductions.cs` : le texte français exact, puis l'anglais. Un test vérifie qu'aucune marque `{0}` ne se perd, et qu'une sortie en anglais ne garde pas de texte français.

## Rapidité du panneau

Dans SolidWorks, un add-in ne peut pas choisir le moteur de texte de Windows Forms : sans précaution, chaque libellé, case et bouton est mesuré par GDI+ à chaque mise en page, ce qui rendait l'ouverture du panneau et le passage d'un onglet à l'autre lents. Depuis la version 1.36 :
- le texte est dessiné et mesuré par GDI (comme dans l'aperçu), sur tous les contrôles du panneau et de la fenêtre Paramètres ;
- la taille des libellés, cases, boutons radio et boutons est mémorisée, et recalculée seulement quand leur texte, leur police ou leurs marges changent ;
- la largeur des messages n'est réappliquée que si elle change (chaque changement relançait la mise en page de tout le panneau).

Mesuré hors de SolidWorks, dans les mêmes conditions de texte : ouverture du panneau 9,6 s → 0,6 s, changement d'onglet jusqu'à 5 s → moins de 0,1 s, recalcul du carton à chaque saisie 60–100 ms → 3–10 ms. Les calculs eux-mêmes ne prennent que quelques millisecondes.

## Journal de diagnostic

L'add-in note ses étapes, leur durée et toute erreur dans `%LOCALAPPDATA%\CalageMeubles\journal.log`. En cas de problème, ce fichier, et le journal de SolidWorks `%APPDATA%\SolidWorks\SOLIDWORKS 2026\swxJRNL.swj`, permettent de savoir ce qui s'est passé.

## Limites connues

- Repère supposé du meuble dans SolidWorks : X = longueur, Y = hauteur, Z = largeur. Après import, les dimensions restent modifiables dans le tableau.
- Le poids lu par « Ajouter le modèle actif » est celui du meuble, sans l'emballage.
- Pas de mélange de modèles sur une même palette.

## Structure

```
src/Core      moteur de calcul, validation, profils (sans dépendance à SolidWorks)
src/AddIn     add-in SolidWorks : point d'entrée COM, panneau (logique dans ColisagePanel.cs,
              interface dans ColisagePanel.Interface.cs), accès à l'API
src/Commun    thème façon SolidWorks (couleurs, icônes, contrôles), partagé par l'add-in et l'installateur
src/Apercu    le panneau dans une fenêtre, sans SolidWorks (--capture DOSSIER [largeur] pour des images)
src/Installateur  l'installateur en un seul fichier (dist\Installer-ColisageExpress.exe)
tests         tests automatiques (mini-exécuteur intégré, sans dépendance)
```
