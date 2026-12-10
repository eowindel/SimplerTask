# SimplerTasks

Un petit outil Windows pour noter ses tâches à la volée et préparer sa revue d'activité.

**État : première version (0.2).** Un seul `.exe`, sans installation, à placer dans un dossier où tu peux écrire.

- `Ctrl+Alt+Espace` masque ou affiche la colonne.
- Entrée note un sujet à venir, `Ctrl+Entrée` un sujet déjà fait.
- Un clic sur l'étoile fixe les 3 priorités, un clic sur le titre ouvre la fiche.
- Clic droit sur l'icône près de l'horloge : démarrage avec Windows, changement d'écran, dossier des données.

Les données restent dans `SimplerTasks.xml`, à côté du programme.

Pour Porta[b]l Apps : placer `SimplerTasks.exe` et `portal.json` dans `apps\SimplerTasks\`.

| Dossier ou fichier | Contenu |
|---|---|
| `app/` | L'application. |
| `maquette.html` | Maquette cliquable, avec des données inventées. S'ouvre dans un navigateur, hors ligne. |
| `test-exe/` | Programme qui vérifie qu'un `.exe` non installé fonctionne sur le poste. |

Compiler (Linux, paquet `mono-devel`) :

```bash
./app/build.sh
```

## Licence

[MIT](LICENSE) © 2026 casarou · [casarou.com](https://casarou.com) · contact@casarou.com
