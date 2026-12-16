# Concevoir et fabriquer des caissons

Sélectionnez un meuble dans le catalogue et cliquez sur **Atelier de fabrication**. À la première ouverture, l’atelier reprend son encombrement et, pour les étagères compatibles, ses subdivisions. Il construit un caisson indépendant. Un canapé, par exemple, donne un caisson de dimensions proches, sans reproduire sa forme ou ses assemblages.

Le dernier brouillon local revient à la prochaine ouverture. Pour utiliser un autre modèle, sélectionnez-le dans le catalogue, puis cliquez sur **Nouveau depuis le modèle**. Enregistrez d’abord les projets à conserver dans un fichier `.ikehack`. Les raccourcis Ctrl+S, Ctrl+O, Ctrl+Z et Ctrl+Y permettent d’enregistrer sous un nom, d’ouvrir, d’annuler et de rétablir. L’historique des modifications reste en mémoire pendant la session.

## 1. Conception

- Saisissez les dimensions extérieures en millimètres. Validez en quittant le champ. Les dimensions initiales restent dans les plages admises de 150 à 6 000 mm de largeur, 150 à 4 000 mm de hauteur et 80 à 1 500 mm de profondeur.
- Les côtés occupent toute la hauteur. Dessus et dessous passent entre les côtés. Les cloisons passent entre le dessus et le dessous. Le fond de 3 mm et les façades en applique sont compris dans la profondeur.
- Les colonnes se partagent la largeur disponible au millimètre près. Une façade par colonne laisse 2 mm de retrait sur chaque bord. Masquer les façades ne les retire ni du débit ni de l’export.
- Pour régler trois tablettes, saisissez par exemple `400, 900, 1450` pour leurs faces inférieures depuis la base extérieure. Toutes les colonnes d’un caisson partagent ces hauteurs. Pour des niveaux différents, juxtaposez plusieurs caissons. Une modification du nombre de tablettes rétablit la répartition automatique.
- Vérifiez les ouvertures utiles sous les réglages. Jusqu’à douze caissons peuvent être alignés sur le sol et le même plan arrière.

## 2. Débit

Chaque panneau porte un repère distinct. C2-03 désigne la troisième pièce du deuxième caisson. La longueur désigne le plus grand côté de la face et l’épaisseur correspond à la fonction de la pièce. Ajoutez si nécessaire des pièces libres. Elles figurent dans les documents de coupe, hors de l’assemblage 3D.

## 3. Découpe et achats

Définissez pour chaque couple matériau et épaisseur le format des panneaux, leur prix et la quantité déjà disponible. Ajoutez les chutes une par une. Les prix de départ sont à zéro. Le budget additionne les panneaux à acheter et les frais annexes saisis, par exemple la quincaillerie et les chants.

Le placement compare six répartitions par coupes rectilignes successives. Il réutilise les chutes, puis le stock, puis les panneaux achetés. Le résultat ne garantit pas le minimum absolu. La marge s’applique à chaque bord, y compris sur les chutes. L’option de fil impose le grand côté de chaque pièce dans le sens de la longueur du support. Les chutes affichées en fin de calcul ne modifient pas automatiquement le stock.

Un avertissement de dépassement bloque le PDF et les plans de coupe jusqu’à correction. Vérifiez le format des panneaux, les marges et le fil. Le budget reste partiel tant que des pièces manquent ou que des prix restent à zéro.

## 4. Documents et fichiers

| Sortie | Contenu |
|---|---|
| PDF | Élévation sans façades, dimensions, niveaux, budget, notes, débit et plans cotés par support |
| ZIP | Un DXF par support et un fichier Debit.csv en UTF-8 séparé par des points-virgules |
| DXF | Contours 1:1 en mm, origine en bas à gauche. Le calque PANNEAU sert de référence. Chaque pièce possède son propre calque. |
| CSV | Repère, matière, épaisseur, dimensions et position sur le support, origine en haut à gauche comme dans le PDF |
| STEP, STL, OBJ et 3MF | Caissons assemblés à taille réelle, sans pièces libres. Le 3MF conserve les objets distincts et les unités en millimètres. |

**Avant de fabriquer**, vérifiez les cotes, la résistance des portées, le maintien au mur, les charnières, les jeux et les chants. Les plans portent sur des rectangles finis, sans compensation de chant, perçages, usinages ni parcours d’outil. Les modèles du catalogue restent approximatifs. Consultez la notice du fabricant pour un meuble existant.

## Contrôles locaux

Exécutez `node tests/workshop.cjs` depuis la racine en complément des [tests .NET](VALIDATION.md). Pour créer un exemple avec des prix fictifs, utilisez `Ikehack.exe --test-workshop <nouveau-dossier>`. Le dossier doit être inexistant. Cette commande produit un projet, un PDF, une archive DXF et CSV, un STEP et un 3MF sans remplacer le brouillon.
