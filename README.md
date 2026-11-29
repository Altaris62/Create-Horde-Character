# Horde Character Creator

Petite appli Windows qui relance la création d'un personnage Horde toutes les quelques secondes jusqu'à ce que le verrou de faction cède. Ensuite elle s'arrête, joue des tambours de guerre et peut prévenir sur Discord.

Elle ne touche pas au jeu : pas d'injection, pas de lecture mémoire, pas d'addon. Elle regarde l'écran et clique dans la fenêtre WoW comme tu le ferais.

> ⚠️ Automatiser des clics peut enfreindre les conditions d'utilisation de Blizzard. Tu l'utilises à tes risques et uniquement sur ton propre compte. Si tu peux, crée ton personnage à la main.

## Télécharger

Récupère `HordeCreator.exe` dans la page [Releases](../../releases) du dépôt, place-le dans un dossier à toi et lance-le. Windows 10/11 suffit (.NET Framework 4 est déjà installé).

> Windows SmartScreen peut avertir au premier lancement car l'exe n'est pas signé : *Informations complémentaires* → *Exécuter quand même*. Tu peux aussi le compiler toi-même à partir des sources (ci-dessous).

## Compiler

Aucun SDK requis : le compilateur C# de .NET Framework 4 est fourni avec Windows 10/11.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

→ `dist\HordeCreator.exe` (copie le dossier `dist` où tu veux).

## Configuration (une seule fois)

WoW doit être en mode **fenêtré** ou **fenêtré plein écran** (pas en plein écran exclusif), sur la liste des personnages.

1. **Fenêtre WoW** : choisis la fenêtre du jeu dans la liste (bouton *Actualiser* si besoin).
2. **Séquence de création** : clique sur *● Enregistrer*, puis crée un personnage Horde dans WoW comme d'habitude (Créer un personnage → race Horde → nom aléatoire → Créer). Chaque clic dans WoW est enregistré, avec le temps d'attente entre les clics. Appuie sur **F11** quand le message « Horde verrouillée » apparaît.
   **Noms** : pendant l'enregistrement, clique dans le champ *nom principal* puis dans le champ *nom secondaire* (tape ce que tu veux, les touches ne sont pas enregistrées). Ensuite, sélectionne la ligne de chaque clic et utilise *Saisir un nom ▾* → *Nom principal* (`{nom}`) ou *Nom secondaire* (`{nom2}`). À chaque essai, l'appli vide le champ et y tape un nouveau nom aléatoire. Tu peux aussi écrire un texte fixe dans la colonne *Texte à saisir*.
3. **Zone « Horde verrouillée »** : laisse le message d'erreur affiché, clique sur *Capturer* et encadre-le à la souris.
4. **Retour après échec** : *● Enregistrer*, clique sur OK / Retour dans WoW pour revenir à la liste des personnages, puis **F11**.
5. *(Optionnel)* **Zone « personnage créé »** : si tu sais à quoi ressemble l'écran de réussite, capture-le. Sinon, l'appli considère que c'est réussi quand le message de verrou n'apparaît pas trois fois de suite.

Le bouton *Tester* indique la ressemblance actuelle avec une zone. Elle doit dépasser le seuil quand le message est affiché, et rester bien en dessous sinon.

Tu peux modifier les étapes dans les tableaux (nom, position, pause). Les positions sont relatives à la fenêtre : elles restent valables si tu changes de résolution ou de taille de fenêtre.

## Utilisation

- **▶ DÉMARRER** : l'appli met WoW au premier plan, joue la séquence, vérifie l'écran, revient en arrière si c'est verrouillé et attend l'intervalle (± une variation aléatoire).
- **F12** arrête le bot (et coupe l'alarme) à tout moment.
- En cas de succès : arrêt, alarme en boucle, fenêtre qui clignote, message Discord si un webhook est renseigné.
- Après 5 écrans inconnus d'affilée (seulement si une zone « succès » est définie), l'appli s'arrête et sonne pour que tu ailles vérifier.
- Pour utiliser ton propre son, place un fichier `alarme.wav` à côté de l'exe.

Les réglages sont dans `config.ini`, `zone_verrou.png` et `zone_succes.png`, à côté de l'exe.

## Licence

[MIT](LICENSE). Projet non affilié à Blizzard Entertainment. World of Warcraft est une marque de Blizzard Entertainment.
