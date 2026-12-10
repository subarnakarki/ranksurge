import Phaser from 'phaser';
import { shareLicense } from '../game/share';
import { bindEcho, createRng, finishBreach, MONSTERS, RARITY_NAMES, unitName, type Side } from '@ranksurge/battle';
import { loadSave, logEvent, today, writeSave } from '../game/store';

const W = 1080;
const GOLD = 0xf2b134;

interface ResultData { breach: number; winner: Side; turns: number; seconds: number }

/** Applies a finished breach to the save and shows rewards, level-ups, loot and the echo bind. */
export class ResultScene extends Phaser.Scene {
  constructor() { super('result'); }

  create(data: ResultData) {
    const rng = createRng(Date.now() % 2 ** 31);
    const out = finishBreach(loadSave(), { district: 0, breach: data.breach, winner: data.winner, today: today() }, rng);
    let save = out.save;
    writeSave(save);
    logEvent('breach_end', {
      district: 0, breach: data.breach, won: out.won, firstClear: out.firstClear, turns: data.turns, seconds: data.seconds,
      kaiLevel: save.kai.level, kaiLevelsGained: out.kaiLevelsGained, rankAfter: out.rankAfter, loot: out.loot.length,
    });

    this.add.rectangle(W / 2, 960, W, 1920, 0x0b0b12);
    const title = out.won ? (out.firstClear ? 'FIRST CLEAR' : 'BREACH CLEARED') : 'DEFEATED';
    this.add.text(W / 2, 220, title, { fontFamily: 'sans-serif', fontSize: '100px', fontStyle: 'bold', color: out.won ? '#ffe7b0' : '#ff7a7a', stroke: '#000', strokeThickness: 10 }).setOrigin(0.5);

    const lines: string[] = [];
    if (out.won) {
      lines.push(`+${out.crystals} crystals   +${out.gold} gold   +${out.xp} xp`);
      if (out.dailyQuestCrystals) lines.push(`Daily quest: +${out.dailyQuestCrystals} crystals`);
      if (out.kaiLevelsGained) lines.push(`Kai reached level ${save.kai.level} (+${out.statPointsGained} stat points)`);
      if (out.rankAfter !== out.rankBefore) lines.push(`RANK UP: ${out.rankBefore} → ${out.rankAfter}`);
      if (out.leveledUp.length) lines.push(`Level up: ${out.leveledUp.map(unitName).join(', ')}`);
      for (const item of out.loot) lines.push(`Loot: ${item.name} (${RARITY_NAMES[item.rarity] ?? ''})`);
      if (out.districtCleared !== null) lines.push('Old Market cleared!');
    } else {
      lines.push('Your strike team fell. Train up and try again.');
    }
    lines.push('', `${data.turns} turns · ${data.seconds.toFixed(0)} s`);
    this.add.text(W / 2, 420, lines.join('\n'), { fontFamily: 'sans-serif', fontSize: '40px', color: '#ffffff', align: 'center', lineSpacing: 18, wordWrap: { width: W - 120 } }).setOrigin(0.5, 0);

    const button = (y: number, text: string, fn: () => void, primary = false) => {
      const bg = this.add.rectangle(W / 2, y, 640, 140, primary ? 0x3a2a10 : 0x1a1a24).setStrokeStyle(4, primary ? GOLD : 0x555566).setInteractive();
      const t = this.add.text(W / 2, y, text, { fontFamily: 'sans-serif', fontSize: '44px', fontStyle: 'bold', color: primary ? '#ffe7b0' : '#ffffff' }).setOrigin(0.5);
      bg.on('pointerdown', () => { bg.setScale(0.96); fn(); });
      return { bg, t };
    };

    if (out.echoOffer) {
      const name = MONSTERS[out.echoOffer]?.name ?? out.echoOffer;
      const bind = button(1300, `Bind the ${data.breach === 3 ? 'Goblin Warlord' : name}'s echo`, () => {
        bind.bg.disableInteractive();
        const r = bindEcho(save, 0, rng);
        save = r.save;
        writeSave(save);
        logEvent('echo_bind', { district: 0, monster: out.echoOffer, bound: r.bound, attempts: save.stats.bindAttempts });
        bind.t.setText(r.bound ? 'Echo bound! It fights for you now.' : 'The echo slipped away. Clear again to retry.');
        bind.t.setFontSize(36);
        if (r.bound) this.cameras.main.flash(300, 245, 184, 61);
      }, true);
    }
    if (out.won && (out.firstClear || out.rankAfter !== out.rankBefore)) {
      // Brag moment: share the Hunter License card.
      const bg = this.add.rectangle(W / 2, 1435, 520, 100, 0x1e1a17).setStrokeStyle(3, 0xe39b2e).setInteractive();
      const t = this.add.text(W / 2, 1435, 'Share my license', { fontFamily: 'sans-serif', fontSize: '36px', color: '#ffe7b0' }).setOrigin(0.5);
      bg.on('pointerdown', () => {
        t.setText('Preparing…');
        shareLicense(save, 'result').then((how) => t.setText(`${how} ✓`)).catch((e) => { t.setText('Share cancelled'); console.warn(e); });
      });
    }
    button(1560, out.won ? 'Back to Old Market' : 'Retreat to map', () => this.scene.start('map'));
  }
}
