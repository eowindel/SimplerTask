# SimplerTasks

## Versions et notes de version (à faire systématiquement, sans attendre qu'on le demande)

Toute livraison qui change le comportement ou l'apparence de l'application met à jour, ensemble :

1. `CHANGELOG.md` : un bloc `## [x.y.z] — AAAA-MM-JJ` en tête, rubriques `### Nouveautés`, `### Améliorations`,
   `### Corrections`, `### Performances` (seulement celles qui servent), puces rédigées pour l'utilisateur.
2. Les attributs de version de `Program.cs` : le même numéro (`build.sh` échoue sinon).
3. L'exécutable de `dist/`, régénéré par `build.sh`.

Numérotation 0.x : nouveauté ou changement visible → version mineure ; correction → correctif.

## Pied de page

Projet personnel (skill `footer-casarou`) : « © 2026 casarou · Licence MIT · casarou.com · contact@casarou.com ».
