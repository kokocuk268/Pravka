# Pravka

[English](README.md) | [Русский](README.ru.md) | [Français](README.fr.md) | [Deutsch](README.de.md)

Un correcteur automatique gratuit et hors ligne pour Windows, avec bascule entre les dispositions de clavier russe et anglaise.

![Pravka — interface française](assets/pravka-ui-fr.png)

`првиет` → `привет` · `wrold` → `world` · `xnj ltkftim` → `что делаешь`

## Téléchargement

1. Ouvrez la [version 0.4.3](https://github.com/kokocuk268/Pravka/releases/tag/v0.4.3).
2. Téléchargez [Pravka-0.4.3-win-x64.zip](https://github.com/kokocuk268/Pravka/releases/download/v0.4.3/Pravka-0.4.3-win-x64.zip).
3. Extrayez l’intégralité de l’archive ZIP et lancez `Pravka.exe`.

Les corrections se déclenchent automatiquement après une espace ou un signe de ponctuation. Aucun raccourci spécial n’est nécessaire.

## Raccourcis clavier

- `Espace` ou `.,!?;:…)]}` — vérifier le mot que vous venez de saisir.
- `Retour arrière (Backspace)` immédiatement après une correction, avant le début du mot suivant — rétablir le texte d’origine et le mémoriser comme exception.
- `Alt+Shift`, `Ctrl+Shift` ou `Win+Space` — changer manuellement de disposition de clavier dans Windows.
- Double-cliquez sur l’icône Pravka dans la zone de notification pour ouvrir l’application.

Pravka corrige le texte au fil de la saisie. Vous pouvez le mettre en pause à l’aide de l’interrupteur principal ou du menu de l’icône dans la zone de notification.

## Fonctionnalités

- Corrige les fautes de frappe courantes en russe et en anglais.
- Corrige le texte saisi avec la mauvaise disposition de clavier et change la langue de saisie de Windows.
- Reconnaît 150 000 formes de mots russes pour éviter de modifier des mots rares mais valides.
- Permet d’annuler une correction automatique avec la touche Retour arrière et mémorise l’exception.
- Fonctionne localement : aucun compte, aucune connexion Internet, aucun historique de saisie persistant et aucune télémétrie.
- Ignore les environnements de développement (IDE), les terminaux et les champs de mot de passe.

Pravka fonctionne avec le Bloc-notes, les champs de texte standard des navigateurs et de nombreux éditeurs et applications de messagerie via les fonctions d’accessibilité de Windows. Certains champs de texte personnalisés peuvent ne pas être pris en charge. Si vous rencontrez ce problème, signalez l’application concernée dans un ticket GitHub.

### Nouveautés de la version 0.4.3

Cette version apporte :

- **Pause temporaire :** choisissez 5, 15 ou 30 minutes dans le menu de la zone de notification. Pravka affiche l’heure de reprise et réactive automatiquement les corrections à l’expiration du délai, même après une mise en veille. Vous pouvez reprendre plus tôt ; la pause ne modifie pas les paramètres enregistrés et n’active pas Pravka si l’interrupteur principal est désactivé.
- **Exceptions locales :** ajoutez, recherchez et supprimez les mots à ne pas corriger. Les annulations de correction y sont également enregistrées.
- **Applications exclues :** choisissez les applications où la correction est désactivée. Les protections intégrées des terminaux, des IDE et des gestionnaires de mots de passe restent actives.
- **Plus rapide et plus léger :** un index de préfixes exact, un dictionnaire binaire compact et un cache mémoire limité accélèrent les corrections complexes. Les vérifications en arrière-plan réagissent aux événements. [Mesures reproductibles](docs/PERFORMANCE.md).
- **Langues de l’interface :** anglais par défaut, avec le russe, le français et l’allemand au choix. Le sélecteur modifie uniquement l’interface ; la correction automatique reste disponible en russe et en anglais.

[Exemple : exceptions de mots](assets/pravka-exceptions-en.png) · [Exemple : applications exclues](assets/pravka-excluded-apps-en.png)

### En développement (hors version 0.4.3)

- **Statistiques de session privées :** consultez le nombre de fautes, de mots saisis avec une mauvaise disposition et d’erreurs de casse corrigés, ainsi que les annulations réussies. Accessibles depuis l’accueil ou la zone de notification. Compteurs en mémoire, réinitialisables, sans conservation de texte saisi.

## Compilation et tests

La compilation nécessite Windows x64 et le .NET Framework 4.x du système. Ni Internet ni NuGet ne sont nécessaires.

```powershell
.\build.ps1
.\verify-data.ps1
.\test.ps1
.\quality-test.ps1
.\integration-test.ps1
.\localization-test.ps1
.\performance-test.ps1
.\package.ps1
```

Le test de résistance couvre 6 000 cas de fautes de frappe et de mots corrects. Pour plus de détails, consultez la [documentation des tests](docs/TESTING.md).

## Licence

Le code est sous licence [MIT](LICENSE). Les données des dictionnaires sont sous licence CC BY-SA 4.0 ; les attributions et les détails de préparation des données figurent dans les [mentions relatives aux données tierces](THIRD_PARTY_NOTICES.md).
