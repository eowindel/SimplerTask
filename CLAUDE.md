# SimplerTasks

## Organisation

- `app/` : l'application (C# WinForms, un seul `.exe`). `./app/build.sh` lance les tests puis compile.
  La colonne (`ui/column.html`, qui contient aussi la fiche et les notes) et la revue (`ui/review.html`) sont des
  pages web affichées par WebView2 ; leurs données viennent de `ViewState.cs` et `Review.cs`.
  Les animations 3D sont dans `ui/effects.js` (three.js 0.160, dernière version en script simple).
  Les DLL Microsoft et three.js sont dans `lib/` avec leurs licences. Le rendu se vérifie dans Chromium.
  C# 5, compilé contre les définitions du .NET Framework (pas celles de Mono).
  La logique (`Model.cs`, `Review.cs`) reste sans interface, pour être testée par `tests/Tests.cs`.
  Tout le format de la page Confluence est dans `Review.cs`.
- `test-exe/` : ancien programme de vérification du poste. `maquette.html` : maquette d'origine.
- La version et les notes de l'application sont dans `app/CHANGELOG.md` et `app/src/Program.cs`.

## Versions et notes de version (à faire systématiquement, sans attendre qu'on le demande)

Toute livraison qui change le comportement ou l'apparence de l'application met à jour, ensemble :

1. `CHANGELOG.md` : un bloc `## [x.y.z] — AAAA-MM-JJ` en tête, rubriques `### Nouveautés`, `### Améliorations`,
   `### Corrections`, `### Performances` (seulement celles qui servent), puces rédigées pour l'utilisateur.
2. Les attributs de version de `src/Program.cs` : le même numéro (`build.sh` échoue sinon).
3. L'exécutable de `dist/`, régénéré par `build.sh`.

Numérotation 0.x : nouveauté ou changement visible → version mineure ; correction → correctif.

## Pied de page

Projet personnel (skill `footer-casarou`) : « © 2026 casarou · Licence MIT · casarou.com · contact@casarou.com ».
