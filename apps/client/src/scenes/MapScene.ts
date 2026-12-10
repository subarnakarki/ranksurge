import Phaser from 'phaser';
import { DISTRICTS, BREACHES_PER_DISTRICT, OATHS, isBreachOpen, rankOf, teamPower, unitName, breachLevel, type OathId } from '@ranksurge/battle';
import { loadSave, logEvent, resetSave } from '../game/store';
import { systemHint, tutorial } from '../game/tutorial';
import { exportLog } from '../game/exportLog';
import { perf } from '../perf';

const W = 1080;
const H = 1920;
const GOLD = 0xf2b134;

/** Old Market district map: four breaches opened in order, the last one is the boss. */
export class MapScene extends Phaser.Scene {
  /** Oaths chosen for the next breach; kept for the session. */
  private oaths = new Set<OathId>();

  constructor() { super('map'); }

  preload() {
    if (!this.textures.exists('old-market-map')) this.load.image('old-market-map', 'art/old-market-map.webp');
  }

  create() {
    const save = loadSave();
    const d = DISTRICTS[0]!;
    // Illustrated Old Market map (Gemini placeholder art), dimmed under the UI.
    if (this.textures.exists('old-market-map')) this.add.image(W / 2, H / 2, 'old-market-map').setDisplaySize(W, H);
    const g = this.add.graphics();
    g.fillStyle(0x0b0b12, 0.5).fillRect(0, 0, W, H);
    g.fillGradientStyle(0x0b0b12, 0x0b0b12, 0x0b0b12, 0x0b0b12, 0.9, 0.9, 0, 0).fillRect(0, 0, W, 620);
    g.fillGradientStyle(0x0b0b12, 0x0b0b12, 0x0b0b12, 0x0b0b12, 0, 0, 0.9, 0.9).fillRect(0, 1500, W, 420);

    // Header: district, Kai's rank and level, team power, currencies.
    this.add.text(W / 2, 150, d.name.toUpperCase(), { fontFamily: 'sans-serif', fontSize: '84px', fontStyle: 'bold', color: '#ffe7b0' }).setOrigin(0.5);
    this.add.text(W / 2, 240, `District rank ${d.rank}`, { fontFamily: 'sans-serif', fontSize: '36px', color: '#b9a8d8' }).setOrigin(0.5);
    this.add.text(60, 330, `Kai · ${rankOf(save.kai.level)}-Rank · Lv ${save.kai.level}`, { fontFamily: 'sans-serif', fontSize: '40px', color: '#ffffff', fontStyle: 'bold' });
    this.add.text(60, 390, `Team power ${teamPower(save)}`, { fontFamily: 'sans-serif', fontSize: '34px', color: '#c8c8d8' });
    this.add.text(W - 60, 330, `${save.crystals} crystals`, { fontFamily: 'sans-serif', fontSize: '34px', color: '#9be7ff' }).setOrigin(1, 0);
    this.add.text(W - 60, 390, `${save.gold} gold`, { fontFamily: 'sans-serif', fontSize: '34px', color: '#ffd86b' }).setOrigin(1, 0);
    const team = save.team.filter((k): k is string => !!k).map(unitName).join(', ');
    this.add.text(W / 2, 470, `Strike team: ${team}`, { fontFamily: 'sans-serif', fontSize: '30px', color: '#c8c8d8', align: 'center', wordWrap: { width: W - 120 } }).setOrigin(0.5, 0);

    // Breach nodes along a winding path, bottom to top.
    const nodes = [{ x: 300, y: 1360 }, { x: 760, y: 1130 }, { x: 320, y: 900 }, { x: 640, y: 680 }];
    g.lineStyle(8, GOLD, 0.45);
    for (let i = 1; i < nodes.length; i++) g.lineBetween(nodes[i - 1]!.x, nodes[i - 1]!.y, nodes[i]!.x, nodes[i]!.y);

    for (let b = 0; b < BREACHES_PER_DISTRICT; b++) {
      const { x, y } = nodes[b]!;
      const boss = b === BREACHES_PER_DISTRICT - 1;
      const cleared = save.cleared > b;
      const open = isBreachOpen(save, 0, b);
      const color = cleared ? 0x4cd964 : open ? GOLD : 0x444455;
      const r = boss ? 110 : 80;
      if (open && !cleared) {
        const glow = this.add.circle(x, y, r + 30, GOLD, 0.25);
        this.tweens.add({ targets: glow, scale: 1.2, alpha: 0.05, duration: 900, yoyo: true, repeat: -1 });
      }
      const node = this.add.circle(x, y, r, 0x150f22).setStrokeStyle(8, color);
      this.add.text(x, y, boss ? '☠' : String(b + 1), { fontFamily: 'sans-serif', fontSize: boss ? '90px' : '64px', fontStyle: 'bold', color: open ? '#ffffff' : '#666677' }).setOrigin(0.5);
      const label = boss ? d.boss.name : `Breach ${b + 1}`;
      const status = cleared ? 'Cleared' : open ? `Lv ${breachLevel(0, b)} · Tap to enter` : 'Locked';
      this.add.text(x, y + r + 20, `${label}\n${status}`, { fontFamily: 'sans-serif', fontSize: '32px', color: open ? '#ffffff' : '#777788', align: 'center' }).setOrigin(0.5, 0);
      if (open) {
        node.setInteractive({ useHandCursor: true }).on('pointerdown', (p: Phaser.Input.Pointer) => {
          perf.tap(p.event.timeStamp);
          node.setScale(0.94);
          const oaths = [...this.oaths];
          logEvent('breach_start', { district: 0, breach: b, kaiLevel: save.kai.level, power: teamPower(save), oaths });
          this.scene.start('battle', { breach: b, oaths });
        });
      }
    }

    // Oaths: optional handicaps for bonus attack (rules live in @ranksurge/battle).
    this.add.text(W / 2, 1610, 'Oaths for the next breach', { fontFamily: 'sans-serif', fontSize: '30px', color: '#b9a8d8' }).setOrigin(0.5);
    (Object.keys(OATHS) as OathId[]).forEach((id, i) => {
      const o = OATHS[id];
      const x = 200 + i * 340;
      const on = this.oaths.has(id);
      const bg = this.add.rectangle(x, 1700, 310, 100, on ? 0x3a1020 : 0x15121c).setStrokeStyle(3, on ? 0xff5a7a : 0x444455).setInteractive();
      this.add.text(x, 1700, `${o.name.replace('Oath of ', '')}\n+${Math.round(o.attackBonus * 100)}% atk`, { fontFamily: 'sans-serif', fontSize: '28px', color: on ? '#ffd0d8' : '#aaaabb', align: 'center' }).setOrigin(0.5);
      bg.on('pointerdown', () => { tutorial.done('oaths'); if (on) this.oaths.delete(id); else this.oaths.add(id); this.scene.restart(); });
    });

    // Utility row: roster, benchmark and (playtest builds) save reset.
    const small = (x: number, text: string, fn: () => void) =>
      this.add.text(x, 1820, text, { fontFamily: 'sans-serif', fontSize: '28px', color: '#aaaabb', backgroundColor: '#00000088', padding: { x: 20, y: 12 } })
        .setOrigin(0.5).setInteractive().on('pointerdown', fn);
    small(135, 'Hunters', () => { tutorial.done('hunters'); this.scene.start('hunters'); });
    small(395, 'Run 60s test', () => { perf.startBench(); this.scene.start('battle', { auto: true, speed: 2 }); });

    // First-session hints, one at a time, after the first and second clears.
    if (save.cleared >= 1 && !tutorial.seen('hunters')) {
      systemHint(this, 1480, 'Breach cleared! Spend your gold in Hunters to train your team and upgrade skills.', { x: 135, y: 1748 });
    } else if (save.cleared >= 2 && !tutorial.seen('oaths')) {
      systemHint(this, 1460, 'Oaths: swear a handicap for the next breach (like no healing) and your team hits harder.', { x: 540, y: 1590 });
    }

    let armed = false;
    const exp = small(660, 'Export log', () => {
      exp.setText('Exporting…');
      exportLog().then((how) => exp.setText(`${how} ✓`)).catch((e) => { exp.setText('Export failed'); console.error(e); });
    });
    const reset = small(925, 'Reset save', () => {
      if (!armed) { armed = true; reset.setText('Tap again to reset'); return; }
      resetSave();
      tutorial.reset();
      this.scene.restart();
    });
  }
}
