# Architecture d’Ikehack

## Du catalogue à l’export

1. [La fenêtre WPF](../MainWindow.xaml.cs) charge les fichiers du dossier Assets dans WebView2 sous l’adresse https://ikehack.local/. Elle reçoit les commandes de la page et gère le choix du fichier.
2. [La page](../Assets/app.js) transmet les paramètres du meuble à Bygga. Le plan obtenu décrit les pièces, la quincaillerie, les positions et les étapes. Il sert à la fois au rendu 3D et aux exports.
3. [SecurityGuards.cs](../SecurityGuards.cs) contrôle l’origine des messages et les limites d’export. [CadExporter.cs](../CadExporter.cs) reconstruit la géométrie et écrit les formats 3D. La fenêtre gère la nomenclature CSV.

Les dimensions du catalogue sont en centimètres et celles du plan en millimètres. Une largeur de 80 cm donne 800 mm à pleine échelle. Les rotations suivent l’ordre Z, Y, X. Pour passer de Y vertical à Z vertical, transformer (X, Y, Z) en (X, −Z, Y). Une pièce isolée est posée à plat.

## Notice et voix

La page remplace les nombres de la phrase anglaise par des repères comme `{0}` pour chercher sa traduction dans [le dictionnaire français](../Assets/i18n/steps-fr.json). Une étape absente reste en anglais. [NeuralVoice.cs](../NeuralVoice.cs) prépare les arguments du moteur local et préserve les accents. En cas d’échec, la page demande la synthèse vocale du navigateur.

## Protections à conserver

- Réserver le pont à la page locale, bloquer les navigations externes et conserver la politique de sécurité de [la page](../Assets/index.html). Afficher les saisies comme texte.
- Limiter la sélection dans l’Explorateur au dernier fichier exporté.
- Vérifier l’échelle et la taille du plan côté C#. Échapper séparément les chaînes Python, les commentaires et les noms STEP.

Voir [les contrôles locaux](VALIDATION.md) et [la procédure de signalement](../SECURITY.md).
