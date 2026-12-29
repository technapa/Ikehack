# Ikehack pour Mac Apple Silicon

La version Mac utilise AppKit et WebKit pour afficher le même studio 3D et le même atelier que sous Windows. Elle fonctionne hors ligne avec le catalogue embarqué. Le moteur .NET de l’application contient les sources communes des exports CAO et de l’atelier. Aucun serveur local n’est nécessaire.

## Utilisation

Ouvrir Ikehack dans Applications. Le dossier des exports rapides est `~/Ikehack/Exports`. En cas de doublon, un numéro est ajouté au nom du fichier. Garder les fichiers OBJ et MTL ensemble. Si un MTL différent existe déjà, choisir un autre nom.

Dans l’atelier, ⌘O ouvre un projet, ⌘S affiche le dialogue d’enregistrement, ⌘Z annule et ⇧⌘Z rétablit. Le brouillon local est distinct du fichier de projet. Pour passer de Windows au Mac, enregistrer le fichier `.ikehack` puis l’ouvrir dans l’atelier sur le Mac. Les deux versions utilisent le format de projet 1.

La notice utilise les voix installées sur le Mac. Le moteur siwis et la fenêtre de recette guidée de Windows ne sont pas inclus. Le [guide de l’atelier](ATELIER.md) précise les limites des exports. Avant de fabriquer, vérifier les cotes, les fixations et les perçages sur les pièces réelles. Projet indépendant et non officiel, sans affiliation avec IKEA.

## Compilation locale

Prévoir un Mac Apple Silicon, Xcode avec Swift 6 et le SDK .NET 10 arm64. La cible minimale déclarée est macOS 14. La compilation initiale peut télécharger les composants .NET. Les scripts se lancent à la racine du dépôt.

```sh
macOS/build.sh Release
open bin/macOS/Release/Ikehack.app
```

La signature locale permet l’usage sur la machine de compilation. Cette procédure ne prépare pas une distribution notariée. Le runtime .NET est inclus dans le paquet. Les ressources web sont servies par WebKit sous l’origine privée de l’application. Seul le document principal est autorisé à envoyer des commandes. AppKit choisit les chemins, contrôle les extensions et ne révèle dans le Finder que le dernier export.

## Vérification

Sur une session graphique ouverte avec Python 3 et Node.js, lancer les quatre commandes suivantes.

```sh
macOS/build.sh Debug
macOS/test.sh Debug
macOS/build.sh Release
macOS/test.sh Release
```

Chaque essai écrit dans un nouveau sous-dossier de `artifacts` et utilise un stockage WebKit réservé aux essais. Les contrôles couvrent la notice française, les commandes d’export, les raccourcis d’annulation et de rétablissement, la sauvegarde, la réouverture et le brouillon après relance. La bibliothèque de contrôle comporte 34 pièces et 215 perçages. Ouvrir les captures et vérifier dans le PDF les six plans de découpe et la lisibilité des tableaux. Les tests ne couvrent pas l’écoute des voix, les dialogues système ni l’import dans Fusion 360.

Voir aussi la [validation Windows](VALIDATION.md).
