# Sécurité et confidentialité / Security and privacy

## Signaler un problème

Utilisez le [signalement privé GitHub](https://github.com/technapa/Ikehack/security/advisories/new). Ne publiez pas de ticket public. Donnez la version, le système, le résultat observé et les étapes pour le reproduire. Remplacez vos données par un petit exemple fictif avant de joindre un fichier ou une capture. Retirez les noms, chemins personnels et données confidentielles. TechNapa vise une première réponse dans les deux semaines.

Seule la dernière version publiée reçoit des correctifs. Le périmètre couvre Windows (WPF et WebView2), macOS (AppKit et WebKit), les passerelles avec le moteur .NET, la voix, l’atelier, les projets .ikehack et tous les exports (STL, STEP, OBJ/MTL, 3MF, DXF, CSV, PDF, ZIP et scripts Python pour Fusion). Les problèmes des composants tiers peuvent nécessiter une coordination avec leurs auteurs.

## Vos données sur cet ordinateur

Ikehack ne demande aucun compte, ne collecte pas de statistiques d’usage et ne transmet pas vos projets à TechNapa. La recherche et les exports fonctionnent hors ligne. Les voix de secours doivent être locales. Le système et ses composants peuvent contacter leurs fournisseurs pour leurs propres contrôles de sécurité, mises à jour ou diagnostics selon vos réglages. Un signalement volontaire passe par GitHub.

L’atelier garde le dernier brouillon dans le profil local de la vue web jusqu’à son remplacement ou son effacement. Toute personne utilisant la même session peut le retrouver. Avant de quitter un ordinateur partagé, enregistrez votre projet dans un emplacement personnel, puis choisissez **Effacer le brouillon…** et confirmez. Cette action efface aussi l’historique d’annulation. Elle ne modifie ni les préférences ni les fichiers enregistrés.

Pour désinstaller, effacez d’abord le brouillon, fermez Ikehack puis retirez le dossier extrait sous Windows ou l’application sous macOS. Supprimer l’application seule peut laisser des données locales. Conservez les fichiers utiles avant de retirer séparément les projets, exports et éventuelles copies de sauvegarde. Sur Windows, vérifiez notamment les sous-dossiers Exports et Recette avant de retirer le dossier. Le profil WebView2 est dans `%LOCALAPPDATA%\Ikehack\WebView2`. Sur Mac, les exports rapides se trouvent dans `~/Ikehack/Exports`.

## Distribution et incidents

Téléchargez les deux versions depuis les [releases officielles](https://github.com/technapa/Ikehack/releases). Comparez le SHA-256 du ZIP au fichier de contrôle. Sous Windows, l’exécutable est actuellement non signé. Sur Mac, vérifiez que le système accepte l’application signée et notarisée. N’exécutez un script Fusion que si vous en connaissez la provenance.

En cas d’anomalie, interrompez l’utilisation du fichier concerné et signalez-la en privé. Le responsable de publication vérifie la provenance et les empreintes, révoque tout accès compromis auprès du fournisseur concerné, publie un correctif sous un nouveau numéro et informe les utilisateurs dans les notes de version. Les obligations de notification sont évaluées selon les données et les personnes concernées.

## Reporting and local data

Use [private reporting](https://github.com/technapa/Ikehack/security/advisories/new) instead of a public issue. Include the OS, version, steps, observed behavior and a small anonymized example. Remove personal details and private paths. TechNapa aims to respond within two weeks. Only the latest release receives fixes. Both desktop apps, their web views, voice, workshop, projects and all exports listed above are in scope.

Ikehack works offline without an account or app telemetry. System components may run their own security checks, updates or diagnostics. The workshop keeps the last draft in the local web view profile until replaced or cleared. Anyone sharing the same login may see it. Save your project first. Select **Effacer le brouillon…** and confirm to clear the draft and undo history. This leaves preferences, saved files and exports intact.

Before uninstalling, clear the draft, quit and back up your files, including exports inside the Windows application folder. Remove the extracted Windows folder or Mac app. Local profiles, exports and backups may remain. Verify SHA-256 against the official release. Windows builds are unsigned. The Mac app is signed and notarized.
