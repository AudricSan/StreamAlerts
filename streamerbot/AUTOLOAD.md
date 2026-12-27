# Auto-reload des scripts Streamer.bot (expérimental)

## Le problème que ça résout

Par défaut, chaque script `.cs` de ce dossier doit être **copié-collé manuellement**
dans une action Streamer.bot ("Execute C# Code"). Streamer.bot stocke ce code dans
sa propre base de données — il ne relit jamais les fichiers du dépôt. Résultat :
toute modification d'un script ici nécessite de retourner dans Streamer.bot et de
recoller le code à la main.

Le mécanisme d'auto-reload contourne ça : un petit "chargeur" (`_autoload-stub.cs`)
est collé une seule fois dans Streamer.bot, puis relit et recompile le vrai script
depuis le disque **à chaque exécution**, via le moteur Roslyn (compilateur C#) déjà
utilisé en interne par Streamer.bot pour "Execute C# Code".

## ⚠️ Risques — à lire avant d'activer sur une action utilisée en direct

- **Technique non officielle.** Elle s'appuie sur le fait que Streamer.bot compile
  son code C# via Roslyn et expose `args`/`CPH` par héritage. Ce comportement
  interne n'est pas documenté officiellement et peut changer sans préavis lors
  d'une mise à jour de Streamer.bot.
- **Échec silencieux possible.** Si la compilation dynamique échoue (mauvais accès
  à `args`/`CPH`, assembly Roslyn absente, etc.), l'action peut simplement ne rien
  faire au lieu d'afficher une erreur claire dans l'éditeur Streamer.bot (contrairement
  au collage classique, où les erreurs de syntaxe sont visibles immédiatement dans
  l'IDE intégré).
- **Recompilation** : mise en cache par contenu de fichier pour éviter de recompiler
  à chaque déclenchement (important pour le chat, qui se déclenche à chaque message),
  mais le premier déclenchement après une modif prend un peu plus de temps.

**Recommandation** : teste d'abord sur UNE seule action non critique, vérifie le
log Streamer.bot, et seulement ensuite décide de généraliser aux autres scripts.
Le copier-coller classique (fichiers `.cs` à la racine de `streamerbot/`) reste la
méthode par défaut recommandée pour tout ce qui est indispensable en direct.

## Mise en place (test pilote : WriteChat.cs)

1. Dans Streamer.bot, ouvre l'action existante liée au déclencheur **Chat Message**.
2. Remplace le contenu du sous-action "Execute C# Code" par le contenu de
   `streamerbot/_autoload-stub.cs`.
3. Vérifie que `SCRIPT_FILE` pointe bien vers
   `streamerbot/autoload/WriteChat.cs` (adapter le chemin si StreamOverlay est
   installé ailleurs que `D:\audri\Xamp\htdocs\StreamOverlay\`).
4. Sauvegarde, déclenche un message de test, puis regarde l'onglet **Logs** de
   Streamer.bot :
   - Aucune erreur `[StreamOverlay autoload]` → ça fonctionne.
   - Une erreur apparaît → reviens au script classique (`streamerbot/WriteChat.cs`,
     copier-coller direct) et signale l'erreur pour investigation.
5. Une fois validé : modifie `streamerbot/autoload/WriteChat.cs`, redéclenche un
   message, et vérifie que le changement est bien pris en compte sans retoucher
   Streamer.bot.

## Convertir un autre script

Chaque script à charger dynamiquement doit être réécrit en **script "top-level"**
(instructions directes, sans `public class CPHInline { ... }` autour) — voir
`streamerbot/autoload/WriteChat.cs` comme référence. Les variables `args` et `CPH`
restent utilisables exactement comme avant.

Pour ajouter un nouveau script au mécanisme :
1. Copie le fichier `.cs` classique dans `streamerbot/autoload/`.
2. Retire l'enrobage `public class CPHInline { public bool Execute() { ... } }`
   pour ne garder que le corps de `Execute()`, à plat.
3. Duplique `_autoload-stub.cs` dans l'action Streamer.bot correspondante, en
   changeant `SCRIPT_FILE` vers le nouveau fichier.
4. Teste comme à l'étape 4 ci-dessus avant de considérer que c'est en place.
