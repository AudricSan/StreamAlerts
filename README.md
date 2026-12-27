# StreamAlerts

Overlay Twitch **100% local**, sans dépendance externe.
Fonctionne avec **Streamer.bot** + **XAMPP** + **OBS Studio**.

---

## Sommaire

- [Architecture](#architecture)
- [Prérequis](#prérequis)
- [Installation](#installation)
- [Configuration OBS](#configuration-obs)
- [Page de configuration (OBS Dock)](#page-de-configuration-obs-dock)
- [Configuration Streamer.bot](#configuration-streamerbot)
- [Composants de l'overlay](#composants-de-loverlay)
- [Visibilité — commandes chat](#visibilité--commandes-chat)
- [Personnalisation via config.json](#personnalisation-via-configjson)
- [Mode test](#mode-test)
- [Mode debug](#mode-debug)
- [Page de diagnostic (Health)](#page-de-diagnostic-health)
- [Profils de configuration](#profils-de-configuration)
- [Structure des fichiers](#structure-des-fichiers)
- [Dépannage](#dépannage)
- [Documentation technique](#documentation-technique)

---

## Architecture

```
Twitch
  │  événements (follow, sub, raid, chat…)
  ▼
Streamer.bot
  ├── Alertes         → WriteAlert.cs        → overlay/data/alert.json
  ├── Last Follow     → WriteAlert.cs        → overlay/data/last_follower.json
  ├── Last Sub        → WriteAlert.cs        → overlay/data/last_subscriber.json
  ├── Last Raid       → WriteLastRaid.cs     → overlay/data/last_raid.json
  ├── Infos chaîne    → WriteChannelInfo.cs  → overlay/data/channel_info.json
  ├── Goal            → WriteGoal.cs         → overlay/data/goal.json
  ├── Multi-Goals     → WriteGoalMulti.cs    → overlay/data/goals_multi.json
  ├── Sub Train       → WriteSubTrain.cs     → overlay/data/subtrain.json
  ├── Musique         → WriteNowPlaying.cs   → overlay/data/nowplaying.json
  ├── Queue           → WriteQueue.cs        → overlay/data/queue.json
  ├── Spectateurs     → WriteViewers.cs      → overlay/data/viewers.json
  ├── Uptime          → WriteUptime.cs       → overlay/data/uptime.json
  ├── Stats session   → WriteSession.cs      → overlay/data/session.json
  ├── Countdown       → WriteCountdown.cs    → overlay/data/countdown.json
  ├── Leaderboard     → WriteLeaderboard.cs  → overlay/data/leaderboard.json
  ├── Sondage         → WritePoll.cs         → overlay/data/poll.json
  ├── Prédiction      → WritePrediction.cs   → overlay/data/prediction.json
  ├── Hype Train      → WriteHypeTrain.cs    → overlay/data/hypetrain.json
  ├── Heartbeat       → WriteHeartbeat.cs    → overlay/data/heartbeat.json
  ├── Visibilité      → WriteVisibility.cs   → overlay/data/visibility.json
  │
  └── Chat ──── WebSocket API (temps réel, push) ──────► overlay/components/chat.js
              + WriteChat.cs → chat.json (fallback polling si WS indisponible)

  Widgets manuels (pas de script C# — remplis via config UI ou fichier JSON direct) :
  ├── Quote       → overlay/data/quote.json
  ├── StreamLabel → overlay/data/stream_label.json
  ├── Sticker     → overlay/data/sticker.json
  ├── Ticker      → overlay/data/ticker.json
  └── Giveaway    → overlay/data/giveaway.json

                          overlay/index.html  ←  OBS Browser Source unique
                      ┌──────────────────────────────────────────┐
                      │  core/     logger, bus, config, store     │
                      │  services/ polling, websocket, visibility │
                      │  utils/    esc(), labelFor(), formatters  │
                      │  components/ 23 widgets indépendants      │
                      │  data/     JSON écrits par Streamer.bot   │
                      └──────────────────────────────────────────┘
                                    │
                                    ▼
                        OBS — 1 seul Browser Source
                        1920×1080, fond transparent

  config/index.html  ←  OBS Browser Dock (gestion sans toucher au code)
  health/index.php   ←  Page de diagnostic (état des fichiers JSON)
```

---

## Prérequis

| Outil                                   | Version      | Rôle                            |
| --------------------------------------- | ------------ | ------------------------------- |
| [XAMPP](https://www.apachefriends.org/) | 8.x          | Serveur HTTP + PHP local        |
| [OBS Studio](https://obsproject.com/)   | 27+          | Browser Source + Dock           |
| [Streamer.bot](https://streamer.bot/)   | 0.2+         | Réception des événements Twitch |
| Navigateur moderne                      | Chromium 90+ | Tests                           |

---

## Installation

1. Copie ce dépôt dans `D:\audri\Xamp\htdocs\StreamAlerts\`
   _(adapte le chemin si ton XAMPP est ailleurs — pense à mettre à jour les chemins absolus dans les scripts C#)_

2. Démarre **Apache** dans le panneau XAMPP.

3. Ouvre `http://localhost/StreamAlerts/` dans ton navigateur.
   Tu arrives sur le tableau de bord principal.

4. Clique sur **Overlay OBS** puis appuie sur **T** pour tester une alerte.

---

## Configuration OBS

### Browser Source (overlay)

Ajoute une **Source Navigateur** avec ces paramètres :

| Paramètre                                | Valeur                                   |
| ---------------------------------------- | ---------------------------------------- |
| URL                                      | `http://localhost/StreamAlerts/overlay/` |
| Largeur                                  | `1920`                                   |
| Hauteur                                  | `1080`                                   |
| Arrière-plan transparent                 | ✅ coché                                 |
| Actualiser quand la scène devient active | ❌ décoché                               |

> **Important :** l'option "Actualiser" efface l'historique du chat à chaque changement de scène.

Place cette source **au-dessus** de toutes les autres dans ta scène.

---

## Page de configuration (OBS Dock)

Une interface web de gestion est disponible à `http://localhost/StreamAlerts/config/`.
Elle permet de tout régler **sans toucher au code**.

### Ajouter le Dock dans OBS

1. OBS → menu **Vue** → **Docks** → **Dock de navigateur personnalisé**
2. URL : `http://localhost/StreamAlerts/config/`
3. Dimensions suggérées : 400 × 750

### Fonctionnalités du dock

| Fonctionnalité | Description |
|---|---|
| Onglet **Env** | URL et mot de passe WebSocket, test de connexion WS, export/import config.json |
| Onglet **Layout** | Glisser-déposer visuel des composants sur un canvas 1920×1080 réduit |
| Onglet **Scènes** | Connexion OBS WebSocket, forcer une scène active, configurer le niveau d'animation par scène |
| Onglet **Composants** | Activer/désactiver, positionner, régler les paramètres de chaque widget |
| Onglet **Historique** | Consulter les 60 dernières alertes de la session |
| Barre de recherche | Filtrer les paramètres par nom |
| Bouton **Réinitialiser** | Supprimer la config d'un composant pour revenir aux valeurs par défaut |
| Liens rapides | Overlay, Overlay (debug), Diagnostic — en bas du dock |

---

## Configuration Streamer.bot

### Vue d'ensemble des triggers

| Script | Type de trigger | Commande / Événement |
| --- | --- | --- |
| `WriteAlert.cs` | ⚡ Événement Twitch | Subscribe, Follow, Raid, Bits… |
| `WriteLastRaid.cs` | ⚡ Événement Twitch | Raid |
| `WriteChannelInfo.cs` | ⚡ Événement Twitch | Stream Online, Stream Update |
| `WriteGoal.cs` | ⚡ Événement Twitch | Mêmes actions que WriteAlert |
| `WriteGoalMulti.cs` | ⚡ Événement Twitch ou ⏱ Timer | Mise à jour multi-objectifs |
| `WriteSubTrain.cs` | ⚡ Événement Twitch | Subscribe, Re-Subscribe, Gift Subscription |
| `WriteViewers.cs` | ⏱ Timer (30s) | Lit le nombre de spectateurs |
| `WriteUptime.cs` | ⚡ Événement Twitch | Stream Online / Stream Offline |
| `WriteSession.cs` | ⚡ Événement Twitch | Même triggers que WriteAlert |
| `WriteLeaderboard.cs` | ⚡ Événement Twitch | Cheer, Donation |
| `WritePoll.cs` | ⚡ Événement Twitch | Poll Created / Updated / Completed |
| `WritePrediction.cs` | ⚡ Événement Twitch | Prediction Created / Updated / Resolved |
| `WriteHypeTrain.cs` | ⚡ Événement Twitch | Hype Train Start / Update / End |
| `WriteHeartbeat.cs` | ⏱ Timer (30s) | Confirme que la chaîne Streamer.bot → disque est active |
| `WriteChat.cs` | 💬 Chat Message | Tous les messages (fallback WS) |
| `WriteNowPlaying.cs` | 💬 Chat Command | `!np` (mod) |
| `WriteQueue.cs` | 💬 Chat Command | `!join` `!leave` `!next` `!queue` |
| `WriteCountdown.cs` | 💬 Chat Command | `!countdown <min> [label]` / `!countdown stop` |
| `WriteVisibility.cs` | 💬 Chat Command | `!show` `!hide` `!toggle` _(optionnel)_ |

> Les scripts ⚡ doivent être sur des triggers d'événements Twitch — les placer sur un trigger Chat ne les déclenchera pas automatiquement lors des vrais événements.

---

### Activer le serveur WebSocket

Le chat utilise l'API WebSocket native de Streamer.bot.

1. Streamer.bot → `Servers/Clients` → `WebSocket Server`
2. Coche **Enabled** → **Start**
3. Configure URL et mot de passe dans la page de config (onglet Env)

### Alertes (WriteAlert.cs)

Le script `streamerbot/WriteAlert.cs` gère **tous** les types d'alertes ainsi que les last follower et last subscriber.

#### Créer l'action centrale

1. Clic droit dans la liste des actions → **Add Action** → Nom : `[StreamAlerts] Écrire alerte`
2. Add Sub-Action → **Core → C# → Execute C# Code** → colle `WriteAlert.cs` → **Compile** → **Save & Close**

#### Créer une action par événement

| Action         | Déclencheur                                        | `alertType`     |
| -------------- | -------------------------------------------------- | --------------- |
| Follow         | Twitch → Channel Events → Follow                   | `follow`        |
| Sub            | Twitch → Channel Events → Subscribe                | `sub`           |
| Resub          | Twitch → Channel Events → Re-Subscribe             | `resub`         |
| Gift Sub       | Twitch → Channel Events → Gift Subscription        | `giftsub`       |
| Raid           | Twitch → Channel Events → Raid                     | `raid`          |
| Bits           | Twitch → Channel Events → Cheer                    | `bits`          |
| Donation       | StreamElements → Tip                               | `donation`      |
| Channel Points | Twitch → Channel Events → Channel Point Redemption | `channelpoints` |
| Hype Train     | Twitch → Channel Events → Hype Train Start         | `hype_train`    |

Chaque action appelle l'action centrale avec l'argument `alertType` correspondant.
Les alertes `follow`, `sub`, `resub`, `giftsub` mettent aussi à jour automatiquement `last_follower.json` et `last_subscriber.json`.

### Last Raid (WriteLastRaid.cs)

Ajouter en sous-action dans l'action **Raid**.

Données écrites : nom de la chaîne, nombre de viewers, URL de l'avatar, timestamp.

### Infos chaîne (WriteChannelInfo.cs)

Ajouter en sous-action dans les actions **Stream Online** et **Stream Update** (titre/catégorie modifiés).

Données écrites : titre du stream, nom de la catégorie/jeu, timestamp.

### Heartbeat (WriteHeartbeat.cs)

Créer une action avec un déclencheur **Timer** (intervalle recommandé : 30 secondes).
Sert à confirmer que la chaîne Streamer.bot → disque est opérationnelle.
Surveillance possible via la page de diagnostic `http://localhost/StreamAlerts/health/`.

### Chat — fallback polling (WriteChat.cs)

Le WebSocket gère le chat en temps réel. `WriteChat.cs` sert uniquement de fallback si le WebSocket est indisponible.

1. **Add Action** → `[StreamAlerts] Chat`
2. Trigger : `Twitch → Chat Message`
3. Sub-Action → C# → `WriteChat.cs` → Compile → Save

### Goal (WriteGoal.cs)

> ⚠️ **Trigger d'événement requis — pas un trigger Chat.**

**Où le placer :** ajouter en sous-action dans les actions qui ont déjà un trigger d'événement Twitch.

**Arguments disponibles (Set Argument) :**

| Argument        | Valeur                                              | Description                                       |
| --------------- | --------------------------------------------------- | ------------------------------------------------- |
| `goalIncrement` | `1` (ou autre)                                      | Nombre à ajouter à chaque déclenchement           |
| `goalTarget`    | `100`                                               | Objectif total (conservé si déjà dans le fichier) |
| `goalLabel`     | `"Objectif subs"`                                   | Texte affiché (conservé si déjà dans le fichier)  |
| `goalType`      | `sub` / `follow` / `bits` / `donation` / `custom`   | Couleur de la barre                               |
| `goalReset`     | `true`                                              | Remet le compteur à 0                             |

### Sub Train (WriteSubTrain.cs)

**Où le placer :** ajouter en sous-action dans les actions `Sub`, `Resub` et `Gift Sub`.

**Arguments :**

| Argument        | Valeur      | Description                          |
| --------------- | ----------- | ------------------------------------ |
| `user`          | `%user%`    | Pseudo du viewer                     |
| `trainDuration` | `60`        | Durée en secondes (défaut : 60)      |

### Musique (WriteNowPlaying.cs)

**Arguments :**

| Argument   | Valeur                   | Description                 |
| ---------- | ------------------------ | --------------------------- |
| `npTitle`  | `%input0%` ou texte fixe | Titre de la chanson         |
| `npArtist` | `%input1%` ou texte fixe | Artiste (optionnel)         |
| `npActive` | `true` / `false`         | `false` = masquer l'overlay |

### Queue (WriteQueue.cs)

| Action                       | Trigger                               | `queueCommand` |
| ---------------------------- | ------------------------------------- | -------------- |
| `[StreamAlerts] Queue Join`  | Chat Command : `!join`                | `join`         |
| `[StreamAlerts] Queue Leave` | Chat Command : `!leave`               | `leave`        |
| `[StreamAlerts] Queue Next`  | Chat Command : `!next` _(mod)_        | `next`         |
| `[StreamAlerts] Queue Open`  | Chat Command : `!queue open` _(mod)_  | `open`         |
| `[StreamAlerts] Queue Close` | Chat Command : `!queue close` _(mod)_ | `close`        |
| `[StreamAlerts] Queue Clear` | Chat Command : `!queue clear` _(mod)_ | `clear`        |

### Visibilité (WriteVisibility.cs)

**Optionnel** — les commandes `!show`/`!hide`/`!toggle` sont déjà détectées directement via le WebSocket. Ce script sert de fallback si le WebSocket est indisponible.

---

## Composants de l'overlay

### Widgets liés à Streamer.bot

| Touche test | Composant       | Fichier JSON               | Description                             |
| ----------- | --------------- | -------------------------- | --------------------------------------- |
| **T**       | Alertes         | `alert.json`               | Follow, sub, raid, bits, donation…      |
| **C**       | Chat            | `chat.json`                | Messages Twitch temps réel              |
| **L**       | Dernier follow  | `last_follower.json`       | Dernier viewer à avoir follow           |
| **L**       | Dernier sub     | `last_subscriber.json`     | Dernier viewer à s'être abonné          |
| **R**       | Dernier raid    | `last_raid.json`           | Dernière chaîne à avoir raidé           |
| **G**       | Objectif        | `goal.json`                | Barre de progression vers un objectif   |
| **S**       | Sub Train       | `subtrain.json`            | Compteur de subs avec barre de décompte |
| **N**       | Musique         | `nowplaying.json`          | Titre et artiste en cours               |
| **U**       | File d'attente  | `queue.json`               | File d'attente des viewers              |
| **V**       | Spectateurs     | `viewers.json`             | Nombre de viewers en direct             |
| **I**       | Uptime          | `uptime.json`              | Durée du stream depuis le début         |
| **E**       | Stats session   | `session.json`             | Follows, subs, bits, raids, dons        |
| **D**       | Compte à rebours| `countdown.json`           | Timer vers une heure cible              |
| **B**       | Classement      | `leaderboard.json`         | Top donateurs / bits du stream          |
| **O**       | Sondage         | `poll.json`                | Sondage Twitch actif en temps réel      |
| **P**       | Prédiction      | `prediction.json`          | Paris Twitch (bleu vs rose)             |
| **H**       | Hype Train      | `hypetrain.json`           | Barre de progression du Hype Train      |
| **I**       | Infos chaîne    | `channel_info.json`        | Titre du stream et catégorie/jeu        |

### Widgets manuels (sans script C#)

Ces widgets sont remplis manuellement via la config UI ou en éditant directement le fichier JSON.

| Touche test | Composant       | Fichier JSON               | Description                             |
| ----------- | --------------- | -------------------------- | --------------------------------------- |
| **Q**       | Citation        | `quote.json`               | Citation avec auteur optionnel          |
| **M**       | Texte libre     | `stream_label.json`        | Texte personnalisé (label, annonce…)    |
| **K**       | Image dynamique | `sticker.json`             | Image PNG/GIF depuis `assets/images/`   |
| **X**       | Ticker          | `ticker.json`              | Annonces défilantes horizontalement     |
| **W**       | Giveaway        | `giveaway.json`            | Tirage au sort avec animation           |

> La touche **L** déclenche en une fois les données de test du **dernier follow** et du **dernier sub**.

---

## Visibilité — commandes chat

Les modérateurs et le broadcaster peuvent afficher/masquer n'importe quel composant depuis le chat Twitch. La commande est détectée directement via le WebSocket — **aucune action Streamer.bot requise**.

### Syntaxe

```
!show   <composant>    → afficher
!hide   <composant>    → masquer
!toggle <composant>    → basculer l'état
```

### Alias acceptés

| Composant       | Mots clés acceptés                                               |
| --------------- | ---------------------------------------------------------------- |
| Alertes         | `alerts` `alertes` `alerte` `alert`                              |
| Chat            | `chat`                                                           |
| Dernier follow  | `follower` `follow` `lastfollow` `lastfollower`                  |
| Dernier sub     | `sub` `subscriber` `lastsub` `lastsubscriber` `abonne`           |
| Dernier raid    | `raid` `lastraid` `shoutout`                                     |
| Objectif        | `goal` `objectif`                                                |
| Sub Train       | `train` `subtrain`                                               |
| Musique         | `music` `musique` `nowplaying` `chanson`                         |
| File d'attente  | `queue` `file`                                                   |
| Spectateurs     | `viewers` `spectateurs`                                          |
| Uptime          | `uptime` `duree` `direct`                                        |
| Stats session   | `session` `stats`                                                |
| Compte à rebours| `countdown` `compte` `timer`                                     |
| Classement      | `leaderboard` `top` `classement`                                 |
| Sondage         | `poll` `vote` `sondage`                                          |
| Prédiction      | `prediction` `pari`                                              |
| Hype Train      | `hypetrain` `hype`                                               |
| Infos chaîne    | `channelinfo` `titre` `game` `jeu`                               |
| Citation        | `quote` `citation`                                               |
| Texte libre     | `label` `streamlabel`                                            |
| Image dynamique | `sticker` `image`                                                |
| Ticker          | `ticker` `annonce`                                               |
| Giveaway        | `giveaway` `tirage` `roue`                                       |

### Exemples

```
!toggle goal         → affiche ou masque le goal tracker
!hide   alertes      → masque les alertes
!show   chat         → affiche le chat
!hide   raid         → masque le dernier raid
!toggle ticker       → bascule le ticker d'annonces
```

La commande n'apparaît pas dans le chat overlay. L'état est persisté dans `data/visibility.json`.

---

## Personnalisation via config.json

Tout se configure dans `overlay/data/config.json` — ou via la page de config (sans toucher aux fichiers).

### Propriétés communes à toutes les zones

| Propriété        | Type             | Description                                            |
| ---------------- | ---------------- | ------------------------------------------------------ |
| `top` / `bottom` | `number` (px)    | Ancrage vertical                                       |
| `left` / `right` | `number` (px)    | Ancrage horizontal                                     |
| `width`          | `number` (px)    | Largeur de la zone                                     |
| `maxHeight`      | `number` (px)    | Hauteur maximale (chat, queue…)                        |
| `opacity`        | `number` (0-100) | Opacité globale du composant                           |
| `enabled`        | `boolean`        | `false` = désactivé définitivement (non surchargeable) |
| `pollInterval`   | `number` (ms)    | Fréquence de lecture du JSON (avancé)                  |

### Section `layout` (global)

| Clé | Défaut | Description |
|---|---|---|
| `rootScale` | `1` | Facteur d'échelle global (transform sur body) |
| `safeMargin` | `{top:0, right:0, bottom:0, left:0}` | Marges de sécurité en px |
| `reduceMotion` | `false` | Désactive les animations (`reduce-motion` sur body) |
| `chatFontScale` | `1` | Échelle de la police du chat |
| `globalFontScale` | `1` | Échelle globale de toutes les polices |

### Section `alerts`

| Clé | Défaut | Description |
|---|---|---|
| `displayDuration` | `5500` | Durée d'affichage d'une alerte en ms |
| `sounds.enabled` | `false` | Activer les sons par type d'alerte |
| `sounds.volume` | `0.8` | Volume (0 à 1) |
| `sounds.mute` | `false` | Couper le son globalement |
| `sounds.byType.follow` | `"follow.mp3"` | Fichier son pour les follows |
| `sounds.byType.sub` | `"sub.mp3"` | Fichier son pour les subs |
| `sounds.byType.raid` | `"raid.mp3"` | Fichier son pour les raids |
| `sounds.byType.bits` | `"bits.mp3"` | Fichier son pour les bits |
| `sounds.byType.donation` | `"donation.mp3"` | Fichier son pour les dons |

Les fichiers MP3 sont à placer dans `overlay/assets/sounds/`.

### Section `chat` (avancé)

| Clé | Défaut | Description |
|---|---|---|
| `msgLifetime` | `30000` | Durée de vie d'un message en ms |
| `maxMessages` | `14` | Nombre max de messages affichés simultanément |
| `filterMode` | `"off"` | `off` / `blacklist` / `whitelist` |
| `filterList` | `[]` | Mots-clés du filtre (tableau de chaînes) |
| `filterCaseSensitive` | `false` | Filtre sensible à la casse |
| `dimModCommands` | `false` | Atténuer les commandes envoyées par les mods |
| `hideCommands` | `false` | Masquer complètement les messages commençant par `!` |
| `highlightMentions` | `[]` | Mettre en valeur les messages contenant ces termes |
| `batchSameUser` | `false` | Grouper les messages consécutifs du même utilisateur |
| `batchWindowMs` | `10000` | Fenêtre de groupage en ms |

### Section `staleMonitor` (mode dégradé)

| Clé | Défaut | Description |
|---|---|---|
| `enabled` | `false` | Activer l'indicateur de mode dégradé |
| `wsThreshold` | `30` | Délai (s) avant alerte WebSocket déconnecté |
| `dataThreshold` | `120` | Délai (s) avant alerte données obsolètes |
| `watchFiles` | `['chat', 'viewers']` | Fichiers JSON surveillés pour la fraîcheur |
| `debugOnly` | `true` | Visible uniquement en `?debug=1` |

### Section `scenePresets`

Applique automatiquement un état de visibilité selon la scène OBS active.

```json
"scenePresets": {
  "enabled": true,
  "presets": {
    "Gameplay":      { "chat": true,  "alerts": true,  "goal": true,  "subtrain": true  },
    "Just Chatting": { "chat": true,  "alerts": true,  "goal": false, "subtrain": false },
    "BRB":           { "chat": false, "alerts": false, "goal": false, "countdown": true }
  }
}
```

### Section `labels` (i18n)

Personnalise les libellés affichés dans les widgets.

```json
"labels": {
  "goal":        "Objectif",
  "viewers":     "Spectateurs",
  "uptime":      "En direct depuis",
  "queue":       "File d'attente",
  "session":     "Session",
  "leaderboard": "Classement",
  "nowplaying":  "En écoute",
  "subtrain":    "Sub Train",
  "lastFollow":  "Dernier follow",
  "lastSub":     "Dernier sub",
  "lastRaid":    "Dernier raid",
  "countdown":   "Compte à rebours",
  "ticker":      "",
  "quote":       "",
  "streamLabel": ""
}
```

### Référence config.json complète

```json
{
  "env": {
    "websocket": "ws://127.0.0.1:8080",
    "websocketPassword": ""
  },
  "layout": {
    "rootScale": 1,
    "safeMargin": { "top": 0, "right": 0, "bottom": 0, "left": 0 },
    "reduceMotion": false,
    "chatFontScale": 1,
    "globalFontScale": 1
  },
  "alerts": {
    "bottom": 293, "left": 633, "width": 600,
    "displayDuration": 5500,
    "opacity": 100, "enabled": true,
    "sounds": { "enabled": false, "volume": 0.8 }
  },
  "chat": {
    "bottom": 66, "right": 123, "width": 360, "maxHeight": 1500,
    "msgLifetime": 30000, "maxMessages": 14, "enabled": true
  },
  "lastFollower":   { "bottom": 325, "left": 770, "width": 230, "enabled": true },
  "lastSubscriber": { "bottom": 342, "left": 837, "width": 230, "enabled": true },
  "lastRaid":       { "bottom": 360, "left": 770, "width": 230, "enabled": true },
  "goal":      { "top": 395, "left": 680, "width": 400, "enabled": true },
  "subtrain":  { "top": 411, "right": 877, "width": 260, "duration": 60, "enabled": true },
  "nowplaying":{ "bottom": 380, "left": 642, "width": 380, "enabled": true },
  "queue":     { "top": 369, "left": 753, "width": 230, "maxVisible": 8, "enabled": true },
  "viewers":   { "top": 331, "right": 913, "width": 160, "enabled": true },
  "uptime":    { "top": 396, "right": 938, "width": 160, "enabled": true },
  "session":   { "top": 464, "left": 656, "width": 230, "enabled": true },
  "countdown": { "top": 450, "left": 660, "width": 300, "enabled": true },
  "leaderboard":{ "top": 422, "left": 695, "width": 230, "enabled": true },
  "poll":      { "top": 283, "left": 904, "width": 380, "enabled": true },
  "prediction":{ "top": 415, "right": 650, "width": 320, "enabled": true },
  "hypetrain": { "top": 520, "right": 704, "width": 300, "enabled": true },
  "channelInfo":{ "bottom": 40, "left": 760, "width": 400, "enabled": true },
  "quote":     { "top": 300, "left": 760, "width": 380, "enabled": true },
  "streamLabel":{ "top": 100, "left": 760, "width": 400, "enabled": true },
  "sticker":   { "top": 200, "right": 40,  "width": 200, "enabled": true },
  "ticker":    { "bottom": 100, "left": 0, "width": 1920, "enabled": true, "speed": 60 },
  "giveaway":  { "top": 300, "left": 760, "width": 400, "enabled": false }
}
```

### Centrage horizontal

```
left = (1920 - width) / 2

Exemples :
  width 600  →  left = (1920 - 600) / 2  =  660
  width 400  →  left = (1920 - 400) / 2  =  760
```

---

## Mode test

Ouvre `http://localhost/StreamAlerts/overlay/` dans ton navigateur.

| Touche | Effet |
| ------ | ----- |
| **T**  | Alerte suivante : `follow → sub → resub → giftsub → raid → bits → donation → channelpoints → hype_train → …` |
| **C**  | Message de chat simulé (cycle de 8 messages) |
| **L**  | Simule un last follower + un last subscriber |
| **R**  | Simule un dernier raid (RaidBoss99, 250 viewers) |
| **G**  | Affiche un goal de test (47/100 subs) |
| **S**  | Démarre un sub train de test (×7) |
| **N**  | Affiche une musique de test |
| **U**  | Affiche une file d'attente de test (4 joueurs) |
| **V**  | Affiche 142 spectateurs |
| **I**  | Affiche l'uptime (2h34m simulées) |
| **E**  | Affiche les stats de session (12 follows, 5 subs…) |
| **D**  | Démarre un compte à rebours de 5 minutes |
| **B**  | Affiche un classement de test (5 entrées) |
| **O**  | Affiche un sondage de test (60 secondes) |
| **P**  | Affiche une prédiction de test (90 secondes) |
| **H**  | Affiche un Hype Train niveau 2 (3 minutes) |
| **Q**  | Affiche une citation de test |
| **M**  | Affiche un texte libre de test |
| **K**  | Affiche un sticker de test |
| **X**  | Affiche un ticker d'annonces de test |
| **W**  | Lance l'animation giveaway de test (5 participants) |

---

## Mode debug

Ajoute `?debug=1` à l'URL de l'overlay pour activer le panneau de diagnostic :

```
http://localhost/StreamAlerts/overlay/?debug=1
```

Le panneau affiche en temps réel :
- **État du WebSocket** Streamer.bot (connecté / déconnecté)
- **Liste des polls actifs** avec leur fréquence
- **Logs détaillés** de tous les composants

Utile pour diagnostiquer une alerte qui ne s'affiche pas ou un problème de connexion WebSocket.

---

## Page de diagnostic (Health)

La page `http://localhost/StreamAlerts/health/` vérifie l'état de l'ensemble du système.

Elle contrôle pour chaque fichier JSON :
- **Existence** du fichier sur disque
- **Validité** du JSON
- **Fraîcheur** du timestamp (selon TTL configurée par fichier)

Le résultat est codé couleur :
- Vert — tout est en ordre
- Orange — données potentiellement obsolètes
- Rouge — fichier absent ou JSON invalide

**Format JSON :** ajouter `?format=json` pour une réponse machine :
```
http://localhost/StreamAlerts/health/?format=json
```

Utile pour intégrer la surveillance dans un outil externe ou vérifier rapidement avant un stream.

---

## Profils de configuration

L'overlay supporte plusieurs profils de configuration via le paramètre `?profile=` dans l'URL.

### Utilisation

```
http://localhost/StreamAlerts/overlay/?profile=gaming
http://localhost/StreamAlerts/overlay/?profile=brb
http://localhost/StreamAlerts/overlay/?profile=chatting
```

Chaque profil charge un fichier de configuration distinct :
- `overlay/data/config.json` (profil par défaut)
- `overlay/data/config-gaming.json`
- `overlay/data/config-brb.json`
- etc.

### Cas d'usage

- Layouts différents selon le type de contenu (gaming, just chatting, BRB…)
- Multi-caméras avec des positionnements distincts
- Tests de configuration sans écraser la config principale

Les profils peuvent être sauvegardés via la page de config (le dock détecte automatiquement le profil actif dans son URL).

---

## Structure des fichiers

```
StreamAlerts/
├── README.md
├── CLAUDE.md
├── index.html                     ← tableau de bord principal
│
├── config/                        ← OBS Browser Dock
│   ├── index.html                 ← interface de configuration
│   ├── script.js                  ← logique du dock
│   ├── style.css                  ← styles du dock
│   └── api.php                    ← API PHP lecture/écriture JSON
│
├── health/                        ← page de diagnostic
│   └── index.php                  ← vérifie l'état de tous les fichiers JSON
│
├── docs/                          ← documentation technique
│   ├── json-contracts.md          ← contrats JSON complets
│   ├── testing-checklist.md       ← checklist de tests manuels
│   └── obs-hotkeys-scenes.md      ← SceneManager, profils, raccourcis OBS
│
├── streamerbot/                   ← scripts C# à coller dans Streamer.bot
│   ├── WriteAlert.cs              ← alertes + last follower/sub
│   ├── WriteLastRaid.cs           ← dernier raid (shoutout)
│   ├── WriteChannelInfo.cs        ← titre + catégorie du stream
│   ├── WriteChat.cs               ← chat (fallback polling)
│   ├── WriteGoal.cs               ← goal tracker (objectif unique)
│   ├── WriteGoalMulti.cs          ← multi-objectifs
│   ├── WriteSubTrain.cs           ← sub train
│   ├── WriteNowPlaying.cs         ← musique en cours
│   ├── WriteQueue.cs              ← queue viewers
│   ├── WriteViewers.cs            ← nombre de spectateurs
│   ├── WriteUptime.cs             ← durée du stream
│   ├── WriteSession.cs            ← stats de session
│   ├── WriteCountdown.cs          ← compte à rebours
│   ├── WriteLeaderboard.cs        ← classement donateurs
│   ├── WritePoll.cs               ← sondages Twitch
│   ├── WritePrediction.cs         ← prédictions Twitch
│   ├── WriteHypeTrain.cs          ← hype train
│   ├── WriteHeartbeat.cs          ← heartbeat monitoring
│   └── WriteVisibility.cs         ← show/hide composants (optionnel)
│
└── overlay/                       ← URL OBS Browser Source
    ├── index.html                 ← point d'entrée
    ├── script.js                  ← bootstrap (charge config + init composants)
    ├── styles/                    ← CSS global (main.css) + un fichier par composant
    │
    ├── core/                      ← fondations (chargées en premier)
    │   ├── logger.js              ← logs centralisés (window.Log)
    │   ├── event-bus.js           ← communication entre composants (window.Bus)
    │   ├── config-manager.js      ← chargement config.json + defaults (window.Config)
    │   ├── state-store.js         ← état partagé (window.Store)
    │   └── base-component.js      ← classe parente de tous les widgets
    │
    ├── services/                  ← services partagés
    │   ├── polling-manager.js     ← gestionnaire centralisé des polls JSON (window.Poller)
    │   ├── websocket-manager.js   ← connexion WebSocket Streamer.bot (window.WSManager)
    │   ├── visibility-manager.js  ← show/hide des zones (window.Visibility)
    │   ├── scene-manager.js       ← détection scène OBS active (window.SceneManager)
    │   └── stale-monitor.js       ← indicateur mode dégradé (window.StaleMonitor)
    │
    ├── utils/                     ← fonctions utilitaires
    │   ├── dom.js                 ← esc() (XSS), labelFor() (i18n)
    │   ├── time.js                ← formatCountdown(), formatUptime()
    │   └── color.js               ← gestion couleurs chat
    │
    ├── dev/                       ← outils de développement
    │   ├── keyboard-tester.js     ← raccourcis clavier centralisés (window.Keyboard)
    │   └── debug-panel.js         ← panneau debug (?debug=1)
    │
    ├── components/                ← un fichier = un widget
    │   ├── alerts.js              ← T — alertes Twitch avec sons
    │   ├── chat.js                ← C — chat avec filtres/highlights/batching
    │   ├── last-follower.js       ← L — dernier follow
    │   ├── last-subscriber.js     ← L — dernier sub
    │   ├── last-raid.js           ← R — dernier raid
    │   ├── goals.js               ← G — objectif (simple ou multi)
    │   ├── subtrain.js            ← S — sub train
    │   ├── nowplaying.js          ← N — musique en cours
    │   ├── queue.js               ← U — file d'attente
    │   ├── viewers.js             ← V — spectateurs
    │   ├── uptime.js              ← I — uptime
    │   ├── session.js             ← E — stats session
    │   ├── countdown.js           ← D — compte à rebours
    │   ├── leaderboard.js         ← B — classement
    │   ├── poll.js                ← O — sondage
    │   ├── prediction.js          ← P — prédiction
    │   ├── hypetrain.js           ← H — hype train
    │   ├── channel-info.js        ← I — infos chaîne
    │   ├── quote.js               ← Q — citation
    │   ├── stream-label.js        ← M — texte libre
    │   ├── sticker.js             ← K — image dynamique
    │   ├── ticker.js              ← X — ticker défilant
    │   └── giveaway.js            ← W — giveaway
    │
    ├── assets/
    │   ├── sounds/                ← fichiers .mp3 (follow.mp3, sub.mp3…)
    │   ├── images/                ← images pour le widget Sticker
    │   └── fonts/                 ← polices locales
    │
    └── data/                      ← JSON écrits par Streamer.bot  ← NE PAS ÉDITER
        ├── config.json            ← positions, tailles, durées    ← PEUT ÊTRE ÉDITÉ
        ├── visibility.json        ← état affiché/masqué de chaque composant
        ├── current-scene.json     ← scène OBS active (SceneManager, fallback)
        ├── alert.json
        ├── chat.json
        ├── last_follower.json
        ├── last_subscriber.json
        ├── last_raid.json
        ├── channel_info.json
        ├── goal.json
        ├── goals_multi.json
        ├── subtrain.json
        ├── nowplaying.json
        ├── queue.json
        ├── viewers.json
        ├── uptime.json
        ├── session.json
        ├── countdown.json
        ├── leaderboard.json
        ├── poll.json
        ├── prediction.json
        ├── hypetrain.json
        ├── heartbeat.json
        ├── quote.json
        ├── stream_label.json
        ├── sticker.json
        ├── ticker.json
        └── giveaway.json
```

---

## Dépannage

### L'overlay ne s'affiche pas

1. XAMPP Apache est-il démarré ?
2. Ouvre `http://localhost/StreamAlerts/overlay/` dans le navigateur — la page doit se charger.
3. Vérifie que la source OBS a **Arrière-plan transparent** coché et la résolution `1920 × 1080`.

### Une alerte ne s'affiche pas

1. Ouvre `http://localhost/StreamAlerts/overlay/data/alert.json` — le `timestamp` doit changer à chaque événement.
2. Vérifie dans Streamer.bot (onglet Log) que `WriteAlert.cs` compile et s'exécute sans erreur.
3. Le champ `type` doit correspondre exactement : `follow`, `sub`, `resub`, `giftsub`, `raid`, `bits`, `donation`, `channelpoints`, `hype_train`.

### Le chat ne s'affiche pas

**WebSocket (méthode principale) :**

1. Streamer.bot → `Servers/Clients → WebSocket Server` → serveur démarré ?
2. URL et mot de passe corrects dans la page de config (onglet Env) ?
3. Ouvre l'overlay avec `?debug=1` → le panneau doit afficher "WS connecté".

**Fallback polling :**

1. `http://localhost/StreamAlerts/overlay/data/chat.json` — le contenu change-t-il à chaque message ?
2. L'action `[StreamAlerts] Chat` a-t-elle le déclencheur `Twitch → Chat Message` ?

### Un composant reste masqué

1. Vérifie `http://localhost/StreamAlerts/overlay/data/visibility.json` — la valeur doit être `true`.
2. Dans la page de config, le composant est-il activé ?
3. Si `"enabled": false` est dans `config.json` pour ce composant, il est désactivé définitivement — mets `true`.

### La page de config ne sauvegarde pas

1. XAMPP Apache est-il démarré avec PHP activé ?
2. Ouvre `http://localhost/StreamAlerts/config/api.php?action=read&file=config` — doit retourner du JSON.
3. Vérifie les permissions d'écriture sur `overlay/data/`.

### Diagnostic rapide

La page `http://localhost/StreamAlerts/health/` affiche l'état de tous les fichiers JSON en un coup d'œil. C'est le premier endroit à vérifier avant un stream.

### Les positions ne s'appliquent pas

1. Vérifie `http://localhost/StreamAlerts/overlay/data/config.json` — JSON valide ?
2. Recharge la Browser Source OBS (clic droit → Actualiser).
3. Ouvre l'overlay avec `?debug=1` → chercher une erreur de parsing dans les logs.

---

## Documentation technique

| Document | Description |
|---|---|
| [`docs/json-contracts.md`](docs/json-contracts.md) | Contrats JSON entre Streamer.bot et l'overlay — champs requis, optionnels et exemples pour chaque fichier |
| [`docs/testing-checklist.md`](docs/testing-checklist.md) | Checklist de tests manuels — démarrage, widgets, JSON manquant/malformé, WebSocket, visibilité, reload OBS |
| [`docs/obs-hotkeys-scenes.md`](docs/obs-hotkeys-scenes.md) | SceneManager — scènes reconnues, profils, classes CSS, modes de détection, tests sans OBS |
