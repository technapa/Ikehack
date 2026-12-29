# Concevoir et fabriquer des caissons

Sélectionnez un meuble dans le catalogue et cliquez sur **Atelier de fabrication**. À la première ouverture, l’atelier reprend son encombrement et, pour les étagères compatibles, ses subdivisions. Il construit un caisson indépendant. Un canapé, par exemple, donne un caisson de dimensions proches, sans reproduire sa forme ou ses assemblages.

Le dernier brouillon local revient à la prochaine ouverture. Pour utiliser un autre modèle, sélectionnez-le dans le catalogue, puis cliquez sur **Nouveau depuis le modèle**. Enregistrez d’abord les projets à conserver dans un fichier `.ikehack`. Les raccourcis Ctrl+S, Ctrl+O, Ctrl+Z et Ctrl+Y permettent d’enregistrer sous un nom, d’ouvrir, d’annuler et de rétablir. L’historique des modifications reste en mémoire pendant la session.

### Effacer le brouillon sur un ordinateur partagé

Enregistrez le projet à conserver, puis cliquez sur **Effacer le brouillon…** en bas de l’atelier. Cliquez sur **Annuler** pour garder le travail en cours ou confirmez avec **Effacer le brouillon**. L’atelier repart du modèle sélectionné et vide l’historique d’annulation. Le prochain changement ou l’ouverture d’un fichier créera un nouveau brouillon. Les projets enregistrés, les exports et les préférences restent intacts. En cas d’erreur, gardez la session ouverte et enregistrez votre travail.

## 1. Conception

- Saisissez les dimensions extérieures en millimètres. Validez en quittant le champ. Les dimensions initiales restent dans les plages admises de 150 à 6 000 mm de largeur, 150 à 4 000 mm de hauteur et 80 à 1 500 mm de profondeur.
- Les côtés occupent toute la hauteur. Dessus et dessous passent entre les côtés. Les cloisons passent entre le dessus et le dessous. Le fond de 3 mm et les façades en applique sont compris dans la profondeur.
- Les colonnes se partagent la largeur disponible au millimètre près. Une façade par colonne laisse 2 mm de retrait sur chaque bord. Masquer les façades ne les retire ni du débit ni de l’export.
- Pour régler trois tablettes, saisissez par exemple `400, 900, 1450` pour leurs faces inférieures depuis la base extérieure. Toutes les colonnes d’un caisson partagent ces hauteurs. Pour des niveaux différents, juxtaposez plusieurs caissons. Une modification du nombre de tablettes rétablit la répartition automatique.
- Vérifiez les ouvertures utiles sous les réglages. Jusqu’à douze caissons peuvent être alignés sur le sol et le même plan arrière.

## 2. Tiroirs, portes et assemblages

Dans **Conception**, réglez le nombre de tiroirs par colonne de 0 à 6. La première ouverture accueille les tiroirs. Une porte éventuelle commence au-dessus. Réglez la première tablette pour modifier la hauteur disponible. Chaque tiroir ajoute une façade encastrée, deux côtés et un dos en contreplaqué de 12 mm et un fond de 6 mm. Les coulisses sont latérales. La longueur choisie doit laisser 5 mm derrière le tiroir.

La commande **Ouvrir portes et tiroirs** présente une position de contrôle à 90° et à 78 % de la course des tiroirs. Les accessoires affichés sont schématiques. Le bouton **Vue technique** masque les finitions procédurales. Le décor ne renseigne pas les propriétés mécaniques.

Dans **Assemblages**, vérifiez chaque face et ses coordonnées. Les deux trous portant le même identifiant J coïncident au contact. La profondeur cumulée est de 32 mm pour un tourillon de 30 mm. Les perçages opposés sur une cloison commune sont décalés. La désactivation des tourillons laisse la fixation structurelle à définir.

- Les portes sont articulées à gauche. Les perçages du boîtier et de la platine sont regroupés par liaison H. La platine utilise un entraxe vertical de 32 mm. Les vis du boîtier dépendent de la charnière et restent à définir.
- L’entraxe des poignées se règle en mm. Zéro donne un bouton unique. Les perçages de poignée traversent la façade.
- Les deux avant-trous de chaque élément de coulisse sont à 30 mm de ses extrémités. Contrôlez les longueurs, le jeu et les fixations avec la fiche réelle du fabricant. Les fonds restent à fixer selon le support.
- Les propositions de perçage sont en projection dans le repère du meuble assemblé, sans inversion. X va vers la droite, Y vers le haut et Z vers l’avant. Pour une face gauche ou droite, U et V sont Z et Y. Pour le dessus ou le dessous, ils sont X et Z. Pour l’avant ou l’arrière, ils sont X et Y. Chaque origine est au minimum des deux axes sur la pièce. Vérifiez le retournement avant report sur la machine.
- Un conflit de perçage bloque le PDF, le ZIP et le script Fusion de l’atelier. L’enregistrement du projet et les volumes bruts restent disponibles.

## 3. Contrôles mécaniques

Dans **Mécanique**, remplacez les valeurs illustratives par les données des panneaux et les charges prévues. Renseignez la capacité du jeu complet de charnières pour une porte et celle de la paire de coulisses pour un tiroir. Zéro signifie inconnue. Les masses calculées excluent les accessoires. La densité est commune à toutes les pièces du caisson.

Pour chaque tablette de portée L, de profondeur b et d’épaisseur t, le calcul suppose deux appuis simples et une charge uniformément répartie de force totale F, poids propre inclus. Avec I = b t³ / 12, la flèche instantanée vaut 5 F L³ / (384 E I) et la contrainte maximale 3 F L / (4 b t²). Les cotes sont en mm, les forces en N et E en MPa. La flèche est comparée à L/300, critère indicatif choisi pour cet outil.

Le scénario de basculement considère chaque caisson indépendamment, sans ancrage, autour du bord avant de ses côtés. Toutes les portes sont ouvertes à 90°, les tiroirs chargés en extension complète et les tablettes vides. Un effort horizontal agit en tête. Un solde négatif indique un risque dans ce scénario. Un solde positif ne garantit pas la stabilité.

Ces estimations ne couvrent pas les chocs, les charges concentrées, le fluage, la tenue des fixations, le voilement ni la résistance des murs. Faites contrôler la conception et l’ancrage avant utilisation.

## 4. Débit

Chaque panneau porte un repère distinct. C2-03 désigne la troisième pièce du deuxième caisson. La longueur désigne le plus grand côté de la face et l’épaisseur correspond à la fonction de la pièce. Ajoutez si nécessaire des pièces libres. Elles figurent dans les documents de coupe, hors de l’assemblage 3D.

## 5. Découpe et achats

Définissez pour chaque couple matériau et épaisseur le format des panneaux, leur prix et la quantité déjà disponible. Ajoutez les chutes une par une. Les prix de départ sont à zéro. Le budget additionne les panneaux à acheter et les frais annexes saisis, par exemple la quincaillerie et les chants.

Le placement compare six répartitions par coupes rectilignes successives. Il réutilise les chutes, puis le stock, puis les panneaux achetés. Le résultat ne garantit pas le minimum absolu. La marge s’applique à chaque bord, y compris sur les chutes. L’option de fil impose le grand côté de chaque pièce dans le sens de la longueur du support. Les chutes affichées en fin de calcul ne modifient pas automatiquement le stock.

Un avertissement de dépassement bloque le PDF et les plans de coupe jusqu’à correction. Vérifiez le format des panneaux, les marges et le fil. Le budget reste partiel tant que des pièces manquent ou que des prix restent à zéro.

## 6. Documents et fichiers

| Sortie | Contenu |
|---|---|
| PDF | Élévation sans façades, dimensions, niveaux, budget, notes, quincaillerie, montage, perçages, contrôles et plans cotés par support |
| ZIP | Un DXF par support, un DXF par face percée dans Percages/, Debit.csv et Percages.csv en UTF-8 |
| DXF | Contours 1:1 en mm, origine en bas à gauche. Le calque PANNEAU sert de référence. Chaque pièce possède son propre calque. |
| CSV | Repère, matière, épaisseur, dimensions et position sur le support, origine en haut à gauche comme dans le PDF |
| STEP, STL, OBJ et 3MF | Volumes bruts assemblés à taille réelle, sans trous, accessoires ni pièces libres. Le 3MF conserve les objets distincts et les unités en millimètres. |

Dans les DXF de perçage, le rectangle REFERENCE représente la face et chaque calque PROF_ indique une profondeur en mm. Les plans ne sont pas des parcours machine.

**Fusion 360** · Dans Budget et exports, enregistrez le script Python de l’atelier puis lancez-le depuis Scripts et compléments dans Fusion. Le script crée un nouveau document. Les paramètres IK_ définissent les dimensions locales des panneaux, les diamètres, les profondeurs et les positions de perçage par rapport au bord proche. Une cote médiane suit la moitié de la dimension. Les occurrences conservent leur placement initial. Revérifiez les alignements après édition. Pour redimensionner tout le projet, modifiez les caissons dans Ikehack puis réexportez. Le script du catalogue reste distinct et pilote les dimensions Part_ de volumes simplifiés sans perçages.

**Avant de fabriquer**, vérifiez les cotes, la résistance des portées, le maintien au mur, les charnières, les jeux et les chants. Le débit ne compense pas l’épaisseur des chants. Les modèles du catalogue restent approximatifs. Consultez la notice du fabricant pour un meuble existant.

## Contrôles locaux

Exécutez `node tests/workshop.cjs` depuis la racine en complément des [tests .NET](VALIDATION.md). Pour créer un exemple avec des prix fictifs, utilisez `Ikehack.exe --test-workshop <nouveau-dossier>`. Le dossier doit être inexistant. Cette commande produit un projet, un PDF, une archive DXF et CSV, un script Fusion, un STEP et un 3MF sans remplacer le brouillon.
