import Phaser from 'phaser';
import {
  autoEquip, gearOf, rankOf, rosterKeys, SaveError, setTeam, skillUpgradeCost, spendStatPoints, teamPower, train, trainCost,
  unitName, upgradeSkill, type PlayerSave,
} from '@ranksurge/battle';
import { loadSave, logEvent, writeSave } from '../game/store';
import { shareLicense } from '../game/share';

const W = 1080;
const GOLD = 0xf2b134;
const SLOTS = ['basic', 'skill', 'ultimate'] as const;
const SLOT_LABEL = { basic: 'Basic', skill: 'Skill', ultimate: 'Ult' } as const;

/** Roster: level up (train), skill upgrades, Kai's stat points, auto-equip gear and strike-team picks. */
export class HunterScene extends Phaser.Scene {
  private save!: PlayerSave;
  private toast!: Phaser.GameObjects.Text;
  private maxScroll = 0;
  private dragFrom: { y: number; scroll: number } | null = null;
  private dragged = false;

  constructor() { super('hunters'); }

  create() {
    this.save = loadSave();
    this.draw();
    // Drag to scroll the roster once echoes push it past one screen. Taps still work: buttons fire on release unless dragged.
    this.input.on('pointerdown', (p: Phaser.Input.Pointer) => { this.dragFrom = { y: p.y, scroll: this.cameras.main.scrollY }; this.dragged = false; });
    this.input.on('pointermove', (p: Phaser.Input.Pointer) => {
      if (!this.dragFrom || !p.isDown) return;
      const dy = p.y - this.dragFrom.y;
      if (Math.abs(dy) > 24) this.dragged = true;
      if (this.dragged) this.cameras.main.scrollY = Phaser.Math.Clamp(this.dragFrom.scroll - dy, 0, this.maxScroll);
    });
    this.input.on('pointerup', () => { this.dragFrom = null; });
  }

  /** Runs a save action; shows SaveError messages instead of throwing. */
  private apply(label: string, fn: (s: PlayerSave) => PlayerSave) {
    try {
      this.save = fn(this.save);
      writeSave(this.save);
      logEvent('progress', { action: label, gold: this.save.gold });
      this.draw(label);
    } catch (e) {
      if (!(e instanceof SaveError)) throw e;
      this.toast.setText(e.message).setColor('#ff9a9a');
      this.tweens.add({ targets: this.toast, alpha: { from: 1, to: 0 }, delay: 1400, duration: 400 });
    }
  }

  private draw(done?: string) {
    this.children.removeAll(true);
    const s = this.save;
    this.add.rectangle(W / 2, 960, W, 1920, 0x0b0b12).setScrollFactor(0);

    const btn = (x: number, y: number, w: number, text: string, fn: () => void, enabled = true, h = 76) => {
      const bg = this.add.rectangle(x, y, w, h, enabled ? 0x2a2010 : 0x1a1a22).setStrokeStyle(3, enabled ? GOLD : 0x444455);
      const label = this.add.text(x, y, text, { fontFamily: 'sans-serif', fontSize: '26px', color: enabled ? '#ffe7b0' : '#777788', align: 'center' }).setOrigin(0.5);
      if (enabled) bg.setInteractive().on('pointerup', () => { if (!this.dragged) { bg.setScale(0.95); fn(); } });
      return [bg, label] as const;
    };

    let y = 290;
    for (const key of rosterKeys(s)) {
      const isKai = key === 'kai';
      const p = isKai ? s.kai : key.startsWith('echo:') ? s.echoes[key.slice(5)]! : s.hunters[key]!;
      const inTeam = s.team.includes(key);
      const cardH = isKai ? 330 : 250;
      this.add.rectangle(W / 2, y + cardH / 2 - 5, W - 60, cardH, inTeam ? 0x1d1630 : 0x141420).setStrokeStyle(3, inTeam ? GOLD : 0x333344);
      const gear = gearOf(s, key).map((g) => g.name).join(', ') || 'no gear';
      this.add.text(60, y + 14, `${unitName(key)}  Lv ${p.level}${isKai ? ` · ${rankOf(p.level)}-Rank` : ''}`, { fontFamily: 'sans-serif', fontSize: '38px', fontStyle: 'bold', color: '#ffffff' });
      this.add.text(60, y + 62, `${inTeam ? 'In strike team' : 'Bench'} · ${gear}`, { fontFamily: 'sans-serif', fontSize: '24px', color: '#a8a8bb', wordWrap: { width: W - 140 } });

      const skillRow = (ry: number) => SLOTS.forEach((slot, i) => {
        const lv = p.skillLevels[i]!;
        btn(380 + i * 180, ry, 165, `${SLOT_LABEL[slot]} ${lv}\n${lv >= 5 ? 'max' : `${skillUpgradeCost(s, key, slot)}g`}`, () => this.apply(`skill ${key} ${slot}`, (x) => upgradeSkill(x, key, slot)), lv < 5);
      });
      if (isKai) {
        const pts = s.kai.unspentPoints;
        this.add.text(60, y + 100, `Stat points: ${pts}  (STR ${s.kai.statPoints.str} · VIT ${s.kai.statPoints.vit} · AGI ${s.kai.statPoints.agi})`, { fontFamily: 'sans-serif', fontSize: '26px', color: '#ffe7b0' });
        (['str', 'vit', 'agi'] as const).forEach((st, i) => btn(160 + i * 200, y + 175, 180, `+${st.toUpperCase()}`, () => this.apply(`stat ${st}`, (x) => spendStatPoints(x, st)), pts > 0, 64));
        btn(890, y + 175, 220, 'Auto gear', () => this.apply('auto-equip kai', (x) => autoEquip(x, key)), true, 64);
        this.add.text(150, y + 262, 'Levels by\nfighting', { fontFamily: 'sans-serif', fontSize: '22px', color: '#777788', align: 'center' }).setOrigin(0.5);
        skillRow(y + 262);
      } else {
        const cost = trainCost(s, key);
        btn(150, y + 180, 200, `Train\n${cost}g`, () => this.apply(`train ${key}`, (x) => train(x, key)), s.gold >= cost);
        skillRow(y + 180);
        btn(930, y + 130, 160, 'Gear', () => this.apply(`auto-equip ${key}`, (x) => autoEquip(x, key)), true, 60);
        btn(930, y + 202, 160, inTeam ? 'Bench' : 'Team', () => this.apply(`team ${key}`, (x) => setTeam(x, toggleTeam(x, key))), true, 60);
      }
      y += cardH + 20;
    }

    this.maxScroll = Math.max(0, y - 1680);
    this.cameras.main.scrollY = Math.min(this.cameras.main.scrollY, this.maxScroll);

    // Fixed header and footer drawn over the scrolling list.
    const fixed: Phaser.GameObjects.GameObject[] = [
      this.add.rectangle(W / 2, 135, W, 270, 0x0b0b12).setInteractive(), // blocks taps on cards scrolled under it
      this.add.rectangle(W / 2, 1800, W, 240, 0x0b0b12).setInteractive(),
    ];
    fixed.push(this.add.text(W / 2, 140, 'HUNTERS', { fontFamily: 'sans-serif', fontSize: '76px', fontStyle: 'bold', color: '#ffe7b0' }).setOrigin(0.5));
    fixed.push(this.add.text(W / 2, 215, `${s.gold} gold · Team power ${teamPower(s)}`, { fontFamily: 'sans-serif', fontSize: '34px', color: '#ffd86b' }).setOrigin(0.5));
    this.toast = this.add.text(W / 2, 1720, done ? `${done} ✓` : '', { fontFamily: 'sans-serif', fontSize: '32px', color: '#8fe39b' }).setOrigin(0.5);
    fixed.push(this.toast, ...btn(W / 2, 1830, 420, 'Back to map', () => this.scene.start('map')));
    const share = btn(W - 140, 140, 220, 'Share license', () => {
      share[1].setText('Preparing…');
      shareLicense(this.save, 'hunters').then((how) => share[1].setText(`${how} ✓`)).catch((e) => { share[1].setText('Cancelled'); console.warn(e); });
    }, true, 64);
    share[1].setFontSize(24);
    fixed.push(...share);
    if (this.maxScroll > 0) fixed.push(this.add.text(W - 40, 250, 'drag to scroll', { fontFamily: 'sans-serif', fontSize: '22px', color: '#777788' }).setOrigin(1, 0.5));
    for (const o of fixed) (o as unknown as Phaser.GameObjects.Components.ScrollFactor).setScrollFactor(0);
  }
}

/** Adds a unit to the first empty slot (or the last slot), or removes it. Kai stays in slot 1. */
function toggleTeam(s: PlayerSave, key: string): (string | null)[] {
  const team = [...s.team];
  const at = team.indexOf(key);
  if (at > 0) { team[at] = null; return team; }
  const empty = team.indexOf(null);
  team[empty > 0 ? empty : team.length - 1] = key;
  return team;
}
