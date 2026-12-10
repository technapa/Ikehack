# Security policy / Politique de sécurité

## Reporting a vulnerability / Signaler une faille

Please do not open a public issue for a security problem. Use GitHub's private
reporting instead: **Security** tab → **Report a vulnerability** on this repository.

Merci de ne pas ouvrir de ticket public pour un problème de sécurité. Utilisez le
signalement privé de GitHub : onglet **Security** → **Report a vulnerability**.

Please include the Ikehack version, the steps to reproduce and, if possible, the
file or furniture model involved. You should get a first answer within two weeks.

## Supported versions / Versions suivies

Only the latest release receives fixes. / Seule la dernière version publiée est corrigée.

## Scope / Périmètre

- The Windows app (C#/WPF) and its WebView2 bridge.
- The CAD files it writes (STL, STEP, OBJ, Fusion 360 Python script).
- `Assets/bygga-*.js` are third-party bundles (see `THIRD-PARTY-NOTICES.md`):
  problems in them may need to be reported upstream at https://github.com/Nutlope/bygga.
