# Validation locale d’Ikehack

Sous Windows, ouvrir PowerShell à la racine du projet. Prévoir un SDK compatible avec .NET 10, WebView2, Python et Node.js. La préparation initiale de la voix télécharge les fichiers et vérifie leurs empreintes. L’application fonctionne ensuite hors ligne.

```powershell
python tools/fetch_voice.py
dotnet restore tests/Ikehack.Tests --locked-mode
dotnet test tests/Ikehack.Tests -c Debug --no-restore
dotnet test tests/Ikehack.Tests -c Release --no-restore
node tests/workshop.cjs
node tests/voice.cjs
```

Les deux suites doivent réussir. F12 est disponible en Debug et désactivé en Release. Sans les fichiers de voix, le test de synthèse peut se terminer sans appeler le moteur. Vérifier la présence de Voice avant de conclure que la voix fonctionne.

## Vérifier la copie destinée à l’utilisateur

Depuis son dossier, lancer les exports dans un répertoire temporaire neuf.

```powershell
$sortie = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
& .\Ikehack.exe --test-export $sortie | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Échec de l’export" }
Get-ChildItem -LiteralPath $sortie
```

Pour le modèle KALLAX 2 × 2, vérifier six fichiers non vides (STL, STEP, OBJ, MTL, Python et ZIP). Le fichier MTL doit accompagner l’OBJ. Vérifier aussi la présence des ressources, du moteur vocal, des licences et des mentions tierces.

## Contrôles de distribution

Exécuter `Ikehack.exe --test-workshop <nouveau-dossier>` dans un dossier de test neuf. Ce mode utilise un profil WebView2 de test, vérifie l’annulation et l’effacement du brouillon puis génère les exports de contrôle. Vérifier également la [procédure Mac](MACOS.md). Contrôler que les deux composants .NET de la distribution Windows et le moteur Mac utilisent une version 10 maintenue et à jour.

Préparer la release en brouillon. Vérifier les fichiers suivis, les licences, la signature Mac, la notarisation et les deux SHA-256 avant publication. Contrôler les archives téléchargées et leurs liens dans le README. Les fichiers d’une release verrouillée ne sont plus remplaçables. Un correctif nécessite une nouvelle version.

## Recette visuelle

Lancer `Ikehack.exe --recette` pour parcourir les dix vérifications guidées. Essayer une recherche par dimensions, écouter une étape avec accents et réduire la fenêtre pour contrôler le bouton OBJ. Consigner séparément les étapes ignorées et les échecs.

Le mode `--smoke-test <capture.png>` commande aussi des exports rapides dans le dossier habituel. Sauvegarder les fichiers homonymes avant de l’utiliser. Une capture ne valide ni la prononciation ni l’import du script dans Fusion 360.

Voir aussi [l’architecture](ARCHITECTURE.md) et [les instructions de compilation](../README.md).
