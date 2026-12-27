'use strict';

/* ============================================================
   components/giveaway.js — Roue de giveaway
   Expose : window.Giveaway  (étend BaseComponent)
   Zone   : #zone-giveaway  Données : data/giveaway.json
   Test   : touche W

   JSON attendu :
     {
       "participants": ["NomA", "NomB", "NomC"],
       "spinning":     false,
       "winner":       "",
       "timestamp":    1710000000000
     }

   Quand spinning === true :
     - Les participants défilent rapidement (100 ms × 20 cycles)
     - Le gagnant final est sélectionné aléatoirement
     - Le gagnant est affiché en grand

   Quand winner est défini (spinning === false) :
     - Affiche directement le gagnant
   ============================================================ */

class GiveawayComponent extends BaseComponent {
  constructor() {
    super({
      name:         'giveaway',
      zoneId:       'zone-giveaway',
      dataFile:     'giveaway.json',
      pollInterval: 1000,
      testKey:      'w',
    });
    this._spinTimer    = null;
    this._spinCount    = 0;
    this._participants = [];
  }

  test() {
    this.onData({
      participants: ['StreamFan42', 'TwitchViewer', 'LuckySub', 'ChatWarrior', 'AlwaysHere'],
      spinning:     true,
      winner:       '',
      timestamp:    Date.now(),
    });
  }

  onData(data) {
    if (!data || !Array.isArray(data.participants) || data.participants.length === 0) {
      this.clear();
      return;
    }

    // Filtrer les entrées non-string
    var list = [];
    for (var i = 0; i < data.participants.length; i++) {
      if (typeof data.participants[i] === 'string' && data.participants[i].length > 0) {
        list.push(data.participants[i]);
      }
    }
    if (list.length === 0) { this.clear(); return; }
    this._participants = list;

    // Gagnant déjà défini
    if (typeof data.winner === 'string' && data.winner.length > 0 && !data.spinning) {
      this._showWinner(data.winner);
      return;
    }

    // Animation de sélection
    if (data.spinning) {
      this._startSpin();
      return;
    }

    // Liste statique
    this._showList(list);
  }

  /* ── Affichage de la liste ───────────────────────────────── */

  _showList(list) {
    this._clearSpin();
    var MAX = 8;
    var html = '<div class="giveaway-card">' +
      '<div class="giveaway-title">GIVEAWAY</div>' +
      '<ul class="giveaway-list">';
    var shown = list.length > MAX ? list.slice(0, MAX) : list;
    for (var i = 0; i < shown.length; i++) {
      var li = document.createElement('li');
      li.className = 'giveaway-entry';
      li.textContent = shown[i];
      html += '<li class="giveaway-entry">' + esc(shown[i]) + '</li>';
    }
    if (list.length > MAX) {
      html += '<li class="giveaway-more">+ ' + (list.length - MAX) + ' autres</li>';
    }
    html += '</ul></div>';
    this.zone.innerHTML = html;
  }

  /* ── Animation de tirage ─────────────────────────────────── */

  _startSpin() {
    this._clearSpin();
    var self      = this;
    var list      = this._participants;
    var totalCycles = 20;
    var delay       = 100;
    this._spinCount = 0;

    this._renderSpinFrame(list[0]);

    this._spinTimer = setInterval(function() {
      self._spinCount++;
      var idx = self._spinCount % list.length;
      self._renderSpinFrame(list[idx]);

      if (self._spinCount >= totalCycles) {
        clearInterval(self._spinTimer);
        self._spinTimer = null;
        var winnerIdx = Math.floor(Math.random() * list.length);
        self._showWinner(list[winnerIdx]);
      }
    }, delay);
  }

  _renderSpinFrame(name) {
    this.zone.innerHTML =
      '<div class="giveaway-card giveaway-card--spin">' +
        '<div class="giveaway-title">GIVEAWAY</div>' +
        '<div class="giveaway-spinning">' + esc(name) + '</div>' +
      '</div>';
  }

  /* ── Affichage du gagnant ────────────────────────────────── */

  _showWinner(name) {
    this._clearSpin();
    this.zone.innerHTML =
      '<div class="giveaway-card giveaway-card--winner">' +
        '<div class="giveaway-title">GAGNANT !</div>' +
        '<div class="giveaway-winner">' + esc(name) + '</div>' +
      '</div>';
  }

  /* ── Nettoyage ───────────────────────────────────────────── */

  _clearSpin() {
    if (this._spinTimer) {
      clearInterval(this._spinTimer);
      this._spinTimer = null;
    }
  }

  clear() {
    this._clearSpin();
    this._participants = [];
    if (this.zone) this.zone.innerHTML = '';
  }
}

window.Giveaway = new GiveawayComponent();
