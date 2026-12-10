import Phaser from 'phaser';
import { createBattle, teamSetup, type OathId } from '@ranksurge/battle';
import type { Action, BattleEvent, BattleLike, SkillSlot, UnitState } from '../battle/types';
import { createBenchBattle } from '../battle/benchBattle';
import { unitColor } from '../battle/setup';
import { loadSave, logEvent } from '../game/store';
import { buzz } from '../game/haptics';
import { cutinKey, preloadArt, roundKey, spriteKey } from '../game/art';
import { systemHint, tutorial, type HintId } from '../game/tutorial';
import { perf, type BenchResult } from '../perf';

const W = 1080;
const H = 1920;
const GOLD = 0xf2b134;

interface UnitView {
  id: string;
  container: Phaser.GameObjects.Container;
  body: Phaser.GameObjects.Image;
  hpFill: Phaser.GameObjects.Rectangle;
  shieldFill: Phaser.GameObjects.Rectangle;
  ultFill: Phaser.GameObjects.Rectangle;
  home: { x: number; y: number };
  ring: Phaser.GameObjects.Image;
}

export class BattleScene extends Phaser.Scene {
  private battle!: BattleLike;
  private views = new Map<string, UnitView>();
  private colors = new Map<string, number>();
  private sparks!: Phaser.GameObjects.Particles.ParticleEmitter;
  private gold!: Phaser.GameObjects.Particles.ParticleEmitter;
  private dmgPool: Phaser.GameObjects.Text[] = [];
  private orderIcons: Phaser.GameObjects.Image[] = [];
  private auto = false;
  private speed = 1;
  private awaitingPlayer: ((a: Action) => void) | null = null;
  private currentActor: string | null = null;
  private selectedTarget: string | null = null;
  private skillButtons: { id: SkillSlot; bg: Phaser.GameObjects.Rectangle; label: Phaser.GameObjects.Text }[] = [];
  private autoBtn!: Phaser.GameObjects.Text;
  private speedBtn!: Phaser.GameObjects.Text;
  private benchBtn!: Phaser.GameObjects.Text;
  private nextForcedUlt = 0;
  private running = true;
  private breach = 3;
  private oaths: OathId[] = [];
  private turns = 0;
  private playerTurns = 0;
  private startedAt = 0;
  private cut!: {
    layer: Phaser.GameObjects.Container; dim: Phaser.GameObjects.Rectangle; band: Phaser.GameObjects.Rectangle;
    bandEdge: Phaser.GameObjects.Rectangle; portrait: Phaser.GameObjects.Image; portraitGlow: Phaser.GameObjects.Image;
    lines: Phaser.GameObjects.Particles.ParticleEmitter;
    texts: Map<string, { who: Phaser.GameObjects.Text; name: Phaser.GameObjects.Text }>;
  };

  constructor() { super('battle'); }

  init(data: { auto?: boolean; speed?: number; breach?: number; oaths?: OathId[] }) {
    this.breach = data.breach ?? this.breach;
    this.oaths = data.oaths ?? this.oaths;
    this.turns = 0;
    this.playerTurns = 0;
    this.auto = data.auto ?? (perf.benching || new URLSearchParams(location.search).has('auto'));
    this.speed = data.speed ?? (perf.benching ? 2 : 1);
    this.views.clear();
    this.dmgPool = [];
    this.orderIcons = [];
    this.skillButtons = [];
    this.awaitingPlayer = null;
    this.running = true;
  }

  preload() {
    // Approved Gemini placeholder art from Drive (see src/game/art.ts).
    preloadArt(this.load, this.textures);
  }

  create() {
    perf.tag('battle start', 1500);
    this.makeTextures();
    this.drawBackground();

    // Shared particle emitters (pooled by Phaser).
    this.sparks = this.add.particles(0, 0, 'spark', {
      speed: { min: 200, max: 700 }, lifespan: 450, scale: { start: 1.2, end: 0 },
      blendMode: 'ADD', emitting: false, angle: { min: 0, max: 360 },
    }).setDepth(50);
    this.gold = this.add.particles(0, 0, 'spark', {
      speed: { min: 80, max: 400 }, lifespan: 700, scale: { start: 1.6, end: 0 }, tint: GOLD,
      blendMode: 'ADD', emitting: false, angle: { min: 0, max: 360 },
    }).setDepth(51);

    // Benchmark: fixed 4 v 4 stress battle. Play: the real rules, Old Market boss breach.
    this.battle = perf.benching ? createBenchBattle() : createBattle(teamSetup(loadSave(), 0, this.breach, Date.now() % 1_000_000, this.oaths));
    this.startedAt = performance.now();
    const units = this.battle.getState().units;
    for (const u of units) this.colors.set(u.id, unitColor(u));

    const allyPos = [{ x: 540, y: 1390 }, { x: 200, y: 1270 }, { x: 880, y: 1270 }, { x: 540, y: 1170 }];
    const enemyPos: Record<number, { x: number; y: number }[]> = {
      1: [{ x: 540, y: 640 }],
      2: [{ x: 320, y: 720 }, { x: 760, y: 720 }],
      3: [{ x: 220, y: 780 }, { x: 540, y: 600 }, { x: 860, y: 780 }],
      4: [{ x: 220, y: 760 }, { x: 540, y: 560 }, { x: 860, y: 760 }, { x: 540, y: 880 }],
    };
    const allies = units.filter((u) => u.side === 'ally');
    const enemies = units.filter((u) => u.side === 'enemy');
    allies.forEach((u, i) => this.makeUnit(u, allyPos[i]!));
    enemies.forEach((u, i) => this.makeUnit(u, enemyPos[enemies.length]![i]!, u.boss ? 1.6 : 1));

    this.buildCutIn();
    this.makeHud();
    this.refreshBars();
    this.loop();
  }

  update() {
    if (perf.benching && perf.benchElapsed >= perf.benchSeconds) this.finishBench();
  }

  // ---------- art (procedural placeholders) ----------

  private makeTextures() {
    if (this.textures.exists('spark')) return;
    const g = this.make.graphics({}, false);
    g.fillStyle(0xffffff, 1).fillCircle(8, 8, 8).generateTexture('spark', 16, 16).clear();
    // Soft disc used for units, rings and glows.
    for (let r = 64; r > 0; r -= 4) g.fillStyle(0xffffff, (1 - r / 64) * 0.25).fillCircle(64, 64, r);
    g.generateTexture('glow', 128, 128).clear();
    g.fillStyle(0xffffff, 1).fillCircle(70, 70, 60).fillStyle(0x000000, 0.25).fillCircle(70, 90, 42)
      .lineStyle(6, 0xffffff, 1).strokeCircle(70, 70, 64).generateTexture('unit', 140, 140).clear();
    g.lineStyle(6, 0xffffff, 1).strokeEllipse(90, 30, 170, 50).generateTexture('ring', 180, 60).clear();
    g.fillStyle(0xffffff, 1).fillRect(0, 0, 4, 120).generateTexture('streak', 4, 120).clear();
    g.fillStyle(0xffffff, 1).fillCircle(40, 40, 36).generateTexture('icon', 80, 80).destroy();
  }

  private drawBackground() {
    // Old Market street at night with the breach in the sky (Gemini placeholder art).
    // Darken so units, numbers and buttons stay readable; a little more at the bottom for the HUD.
    // Image, overlay and gradient are baked once into one texture, so each frame pays for one
    // full-screen layer instead of three (the GPU fill cost showed up as slow frames on Android).
    if (!this.textures.exists('battle-bg-baked')) {
      const img = this.make.image({ x: W / 2, y: H / 2, key: 'old-market-bg' } as Phaser.Types.GameObjects.Sprite.SpriteConfig, false).setDisplaySize(W, H);
      const g = this.make.graphics({}, false);
      g.fillStyle(0x0b0b12, 0.35).fillRect(0, 0, W, H);
      g.fillGradientStyle(0x0b0b12, 0x0b0b12, 0x0b0b12, 0x0b0b12, 0, 0, 0.8, 0.8).fillRect(0, 1450, W, 470);
      const dt = this.textures.addDynamicTexture('battle-bg-baked', W, H);
      dt?.draw([img, g]).render();
      img.destroy(); g.destroy();
    }
    this.add.image(W / 2, H / 2, 'battle-bg-baked');
    // Ambient embers: always-on particles, part of the load being tested.
    this.add.particles(0, 0, 'spark', {
      x: { min: 0, max: W }, y: H, speedY: { min: -60, max: -160 }, speedX: { min: -20, max: 20 },
      lifespan: 9000, scale: { start: 0.5, end: 0 }, alpha: { start: 0.7, end: 0 },
      tint: [0x9b5cff, GOLD, 0xff7a3a], blendMode: 'ADD', frequency: 60,
    });
  }

  private makeUnit(u: UnitState, pos: { x: number; y: number }, scale = 1) {
    const c = this.add.container(pos.x, pos.y).setDepth(pos.y);
    const ring = this.add.image(0, 60 * scale, 'ring').setScale(scale).setTint(u.side === 'ally' ? GOLD : 0xff4040).setAlpha(0);
    const aura = this.add.image(0, 0, 'glow').setScale(1.8 * scale).setTint(this.colors.get(u.id)!).setBlendMode('ADD');
    const round = roundKey(u), sprite = spriteKey(u);
    let body: Phaser.GameObjects.Image;
    if (round) {
      body = this.add.image(0, 0, round).setScale((130 / 256) * scale);
      c.add(this.add.circle(0, 0, 68 * scale).setStrokeStyle(5, u.defId === 'kai' ? GOLD : this.colors.get(u.id)!));
    } else if (sprite) {
      // Full-body monster cut-out, feet near the HP bar; ~200 px tall (boss scales up).
      const tex = this.textures.get(sprite).getSourceImage();
      body = this.add.image(0, 70 * scale, sprite).setOrigin(0.5, 1).setScale((200 * scale) / tex.height);
    } else {
      body = this.add.image(0, 0, 'unit').setScale(scale).setTint(this.colors.get(u.id)!);
    }
    if (sprite) aura.setAlpha(0.35);
    const name = this.add.text(0, (sprite ? -150 : -100) * scale, u.name, { fontFamily: 'sans-serif', fontSize: '28px', color: '#ffffff', fontStyle: 'bold' }).setOrigin(0.5);
    const bw = 160 * Math.min(scale, 1.3);
    const hpBg = this.add.rectangle(0, 90 * scale, bw, 14, 0x000000, 0.7);
    const hpFill = this.add.rectangle(-bw / 2, 90 * scale, bw, 14, u.side === 'ally' ? 0x4cd964 : 0xff3b30).setOrigin(0, 0.5);
    const shieldFill = this.add.rectangle(-bw / 2, 82 * scale, bw, 5, 0xbfe3ff).setOrigin(0, 0.5);
    const ultFill = this.add.rectangle(-bw / 2, 102 * scale, bw, 6, GOLD).setOrigin(0, 0.5);
    c.add([ring, aura, body, name, hpBg, hpFill, shieldFill, ultFill]);
    c.setSize(160 * scale, 200 * scale).setInteractive();
    c.on('pointerdown', (p: Phaser.Input.Pointer) => this.onUnitTap(u.id, p));
    // Idle breathing so every unit animates every frame.
    this.tweens.add({ targets: body, scaleY: body.scaleY * 1.05, duration: 900 + Math.random() * 300, yoyo: true, repeat: -1, ease: 'Sine.inOut' });
    this.tweens.add({ targets: aura, alpha: 0.4, duration: 1200, yoyo: true, repeat: -1 });
    this.views.set(u.id, { id: u.id, container: c, body, hpFill, shieldFill, ultFill, home: pos, ring });
  }

  private makeHud() {
    // Turn-order bar.
    this.add.rectangle(W / 2, 130, W - 40, 110, 0x000000, 0.45).setStrokeStyle(2, GOLD, 0.6);
    for (let i = 0; i < 8; i++) this.orderIcons.push(this.add.image(110 + i * 123, 130, 'icon').setScale(0.9));

    const labels: Record<SkillSlot, string> = { basic: 'Strike', skill: 'Skill', ultimate: 'Ultimate' };
    (['basic', 'skill', 'ultimate'] as SkillSlot[]).forEach((id, i) => {
      const x = 220 + i * 320;
      const bg = this.add.rectangle(x, 1640, 280, 150, 0x221a10, 0.9).setStrokeStyle(4, GOLD).setInteractive();
      const label = this.add.text(x, 1640, labels[id], { fontFamily: 'sans-serif', fontSize: '34px', color: '#ffe7b0', fontStyle: 'bold', align: 'center', wordWrap: { width: 250 } }).setOrigin(0.5);
      bg.on('pointerdown', (p: Phaser.Input.Pointer) => this.onSkillTap(id, p));
      this.skillButtons.push({ id, bg, label });
    });

    const btn = (x: number, text: string, fn: (p: Phaser.Input.Pointer) => void) => {
      const t = this.add.text(x, 1820, text, { fontFamily: 'sans-serif', fontSize: '36px', color: '#ffffff', backgroundColor: '#00000099', padding: { x: 24, y: 16 } })
        .setOrigin(0.5).setInteractive();
      t.on('pointerdown', (p: Phaser.Input.Pointer) => { t.setScale(0.92); this.time.delayedCall(80, () => t.setScale(1)); perf.tap(p.event.timeStamp); fn(p); });
      return t;
    };
    this.autoBtn = btn(200, '', () => { this.auto = !this.auto; this.syncButtons(); if (this.auto && this.awaitingPlayer && this.currentActor) this.awaitingPlayer(this.battle.autoAction(this.currentActor)); });
    this.speedBtn = btn(500, '', () => { this.speed = this.speed === 3 ? 1 : this.speed + 1; this.applySpeed(); this.syncButtons(); });
    this.benchBtn = btn(840, '', () => {
      if (perf.benching) return;
      // Leaving mid-breach: no rewards, no loss on the record, but logged for the playtest.
      this.running = false;
      logEvent('breach_quit', { district: 0, breach: this.breach, turns: this.turns });
      this.scene.start('map');
    });
    this.applySpeed();
    this.syncButtons();
  }

  private syncButtons() {
    this.autoBtn.setText(`Auto: ${this.auto ? 'ON' : 'off'}`);
    this.speedBtn.setText(`Speed ${this.speed}×`);
    this.benchBtn.setText(perf.benching ? 'Benchmark…' : 'Retreat');
    const waiting = !!this.awaitingPlayer;
    const actor = this.currentActor ? this.battle.getUnit(this.currentActor) : null;
    for (const b of this.skillButtons) {
      const info = actor?.side === 'ally' ? actor.skills.find((k) => k.id === b.id) : undefined;
      const enabled = waiting && !!info?.ready;
      if (info) {
        const why = info.ready ? '' : info.blockedBy === 'cooldown' ? `\n(${info.cooldownLeft})` : info.blockedBy === 'oath' ? '\n(oath)' : '';
        b.label.setText(info.name + why);
      }
      b.bg.setAlpha(enabled ? 1 : 0.35);
      b.label.setAlpha(enabled ? 1 : 0.35);
    }
  }

  private applySpeed() {
    this.tweens.timeScale = this.speed;
    this.time.timeScale = this.speed;
  }

  // ---------- input ----------

  private onUnitTap(id: string, p: Phaser.Input.Pointer) {
    const u = this.battle.getUnit(id);
    if (u.side !== 'enemy' || !u.alive) return;
    this.selectedTarget = id;
    for (const v of this.views.values()) if (v.id.startsWith('e')) v.ring.setAlpha(v.id === id ? 1 : 0);
    perf.tap(p.event.timeStamp);
  }

  private onSkillTap(id: SkillSlot, p: Phaser.Input.Pointer) {
    const b = this.skillButtons.find((x) => x.id === id)!;
    b.bg.setScale(0.94);
    this.time.delayedCall(90, () => b.bg.setScale(1));
    perf.tap(p.event.timeStamp);
    if (!this.awaitingPlayer || !this.currentActor) return;
    const skill = this.battle.getUnit(this.currentActor).skills.find((k) => k.id === id);
    if (!skill?.ready) return;
    const target = this.selectedTarget && this.battle.getUnit(this.selectedTarget).alive ? this.selectedTarget : undefined;
    this.awaitingPlayer({ actorId: this.currentActor, skillId: id, targetId: target });
  }

  // ---------- first-session hints ----------

  /** Shows the next unseen battle hint for this player turn, if any (never in the benchmark). */
  private tutorialHint(unitId: string): { id: HintId; box: Phaser.GameObjects.Container } | null {
    if (perf.benching) return null;
    const u = this.battle.getUnit(unitId);
    const skill = u.skills.find((k) => k.id === 'skill');
    const ult = u.skills.find((k) => k.id === 'ultimate');
    const at = (i: number) => ({ x: 220 + i * 320, y: 1520 });
    const show = (id: HintId, text: string, arrow: { x: number; y: number }) => ({ id, box: systemHint(this, 1010, text, arrow) });
    if (!tutorial.seen('strike')) return show('strike', `${u.name}'s turn. Tap an enemy to target it, then tap ${u.skills[0]?.name ?? 'Strike'}.`, at(0));
    if (!tutorial.seen('ultimate') && ult?.ready) return show('ultimate', `Ultimate charged! ${ult.name} is ready. Use it.`, at(2));
    if (!tutorial.seen('skill') && skill?.ready) return show('skill', `${skill.name} hits harder, then needs a few turns to recharge.`, at(1));
    if (!tutorial.seen('auto') && tutorial.seen('skill') && this.playerTurns >= 4) return show('auto', 'Tip: Auto fights for you, and Speed makes fights faster. You can take over any time.', { x: 200, y: 1700 });
    return null;
  }

  // ---------- battle loop ----------

  private wait(ms: number) { return new Promise<void>((r) => this.time.delayedCall(ms, r)); }

  private async loop() {
    let unitId: string | null;
    while (this.running && (unitId = this.battle.nextActor())) {
      this.currentActor = unitId;
      this.turns++;
      this.updateTurnOrder();
      const actor = this.battle.getUnit(unitId);
      this.tweens.add({ targets: this.views.get(unitId)!.container, scale: 1.08, duration: 120, yoyo: true });

      if (perf.benching && this.battle.forceUltimate && performance.now() > this.nextForcedUlt) {
        // Benchmark: force an ultimate cut-in roughly every 6 s of wall time.
        this.battle.forceUltimate(unitId);
        this.nextForcedUlt = performance.now() + 6000;
      }

      let action: Action;
      if (actor.side === 'enemy' || this.auto) {
        action = this.battle.autoAction(unitId);
        await this.wait(150);
      } else {
        this.views.get(unitId)!.ring.setAlpha(1);
        const hint = this.tutorialHint(unitId);
        action = await new Promise<Action>((resolve) => { this.awaitingPlayer = resolve; this.syncButtons(); });
        this.awaitingPlayer = null;
        this.views.get(unitId)!.ring.setAlpha(0);
        if (hint) { hint.box.destroy(); tutorial.done(hint.id); }
        this.playerTurns++;
      }
      this.syncButtons();
      if (!this.running) return;
      await this.play(this.battle.act(action));
      this.refreshBars();
    }
    if (!this.running) return;
    await this.wait(1200);
    if (!this.running) return;
    if (perf.benching) {
      // The benchmark loops battles until its 60 s are up. Reuse the scene (same unit ids) instead of
      // rebuilding it: a rebuild re-creates every texture and object, which real play hides behind a
      // screen change but the benchmark would count as jank (run 3: 7 slow frames at battle start).
      this.battle = createBenchBattle((this.turns * 7919) % 100000);
      for (const v of this.views.values()) { this.tweens.killTweensOf(v.container); v.container.setAlpha(1).setScale(1); }
      this.refreshBars();
      this.loop();
      return;
    }
    this.scene.start('result', {
      breach: this.breach, winner: this.battle.outcome ?? 'enemy', turns: this.turns,
      seconds: (performance.now() - this.startedAt) / 1000,
    });
  }

  /** Renders one action's events. A 'skill' event and the hits after it play as one move. */
  private async play(events: BattleEvent[]) {
    for (let i = 0; i < events.length; i++) {
      const e = events[i]!;
      if (!this.running) return;
      switch (e.type) {
        case 'turn':
          break;
        case 'ultimate':
          await this.cutIn(e.unitId);
          break;
        case 'skill': {
          const hits: Extract<BattleEvent, { type: 'damage' }>[] = [];
          while (events[i + 1]?.type === 'damage') hits.push(events[++i] as (typeof hits)[number]);
          if (hits.length) await this.attack(e.unitId, e.fx, hits);
          break;
        }
        case 'damage':
          await this.attack(e.sourceId, '', [e]);
          break;
        case 'heal':
          this.floatText(e.targetId, `+${e.amount}`, '#7dffb0', false);
          this.sparks.setParticleTint(0x7dffb0);
          this.sparks.explode(18, this.views.get(e.targetId)!.home.x, this.views.get(e.targetId)!.home.y);
          await this.wait(120);
          break;
        case 'shield':
          this.floatText(e.targetId, `+${e.amount} shield`, '#bfe3ff', false);
          await this.wait(80);
          break;
        case 'turnMeterPush':
          this.floatText(e.targetId, `Turn −${Math.round(e.amount * 100)}%`, '#c9a8ff', false);
          break;
        case 'death': {
          perf.tag('death', 500);
          const v = this.views.get(e.unitId)!;
          this.sparks.setParticleTint(this.colors.get(e.unitId)!);
          this.sparks.explode(60, v.home.x, v.home.y);
          this.tweens.add({ targets: v.container, alpha: 0, scale: 0.6, duration: 400 });
          break;
        }
        case 'end':
          this.banner(e.winner === 'ally' ? 'BREACH CLEARED' : 'DEFEATED');
          if (e.winner === 'ally') buzz('win');
          break;
      }
      this.refreshBars();
    }
  }

  private async attack(sourceId: string, fx: string, hits: Extract<BattleEvent, { type: 'damage' }>[]) {
    const src = this.views.get(sourceId)!;
    const first = this.views.get(hits[0]!.targetId)!;
    const color = this.colors.get(sourceId)!;
    // Kai's fx keys (chain, surge-hook, tether-storm) all draw gold tethers.
    const isKai = fx === 'chain' || fx === 'surge-hook' || fx === 'tether-storm';
    const tethered = isKai || hits.length > 1 || fx === 'volt' || fx === 'arrow';
    // Lunge toward the (first) target.
    const dx = (first.home.x - src.home.x) * 0.35;
    const dy = (first.home.y - src.home.y) * 0.35;
    await new Promise<void>((r) => this.tweens.add({ targets: src.container, x: src.home.x + dx, y: src.home.y + dy, duration: 140, ease: 'Quad.out', onComplete: () => r() }));

    for (const h of hits) {
      const t = this.views.get(h.targetId)!;
      if (tethered) this.tether(src.home, t.home, isKai ? GOLD : color);
      this.sparks.setParticleTint(isKai ? GOLD : color);
      this.sparks.explode(h.crit ? 40 : 22, t.home.x, t.home.y);
      if (isKai) this.gold.explode(20, t.home.x, t.home.y);
      this.tweens.add({ targets: t.container, x: t.home.x + (h.crit ? 24 : 12), duration: 40, yoyo: true, repeat: 2 });
      this.floatText(h.targetId, `${h.amount}${h.crit ? '!' : ''}`, h.crit ? '#ffd23f' : '#ffffff', h.crit);
    }
    if (hits.some((h) => h.crit) || hits.length > 1) { this.cameras.main.shake(160, 0.006); buzz('hit'); }
    this.tweens.add({ targets: src.container, x: src.home.x, y: src.home.y, duration: 200, ease: 'Quad.in' });
    await this.wait(260);
  }

  /** Kai's chain-blade "tether": a bright line that snaps from source to target and fades. */
  private tether(a: { x: number; y: number }, b: { x: number; y: number }, color: number) {
    const g = this.add.graphics().setDepth(60).setBlendMode('ADD');
    const draw = (p: number) => {
      g.clear();
      g.lineStyle(10, color, 0.9 * (1 - p)).lineBetween(a.x, a.y, a.x + (b.x - a.x) * Math.min(1, p * 3), a.y + (b.y - a.y) * Math.min(1, p * 3));
      g.lineStyle(3, 0xffffff, 1 - p).lineBetween(a.x, a.y, a.x + (b.x - a.x) * Math.min(1, p * 3), a.y + (b.y - a.y) * Math.min(1, p * 3));
    };
    this.tweens.addCounter({ from: 0, to: 1, duration: 380, onUpdate: (tw) => draw(tw.getValue() ?? 0), onComplete: () => g.destroy() });
  }

  private floatText(targetId: string, text: string, color: string, big: boolean) {
    const v = this.views.get(targetId)!;
    const t = this.dmgPool.pop() ?? this.add.text(0, 0, '', { fontFamily: 'sans-serif', fontStyle: 'bold', stroke: '#000000', strokeThickness: 8 }).setOrigin(0.5).setDepth(100);
    t.setText(text).setColor(color).setFontSize(big ? 72 : 48).setPosition(v.home.x + (Math.random() - 0.5) * 60, v.home.y - 40).setAlpha(1).setScale(big ? 1.4 : 1).setVisible(true);
    this.tweens.add({ targets: t, y: t.y - 140, alpha: 0, scale: 1, duration: 800, ease: 'Cubic.out', onComplete: () => { t.setVisible(false); this.dmgPool.push(t); } });
  }

  /**
   * Builds the ultimate cut-in once per battle and keeps it hidden. Creating text, a glow filter
   * and a particle emitter at the moment of the ultimate uploads textures and compiles shaders
   * mid-animation, which shows up as a dropped frame at every cut-in.
   */
  private buildCutIn() {
    const layer = this.add.container(0, 0).setDepth(1000);
    const dim = this.add.rectangle(W / 2, H / 2, W, H, 0x000000, 1).setAlpha(0);
    const band = this.add.rectangle(-W, H / 2, W * 1.6, 420, 0xffffff, 0.95).setAngle(-12);
    const bandEdge = this.add.rectangle(-W, H / 2 + 220, W * 1.6, 12, 0xffffff, 1).setAngle(-12);
    const portrait = this.add.image(W + 300, H / 2 - 40, 'unit').setScale(3.2);
    const portraitGlow = this.add.image(W + 300, H / 2 - 40, 'glow').setScale(7).setBlendMode('ADD');
    const lines = this.add.particles(0, 0, 'streak', {
      x: { min: 0, max: W }, y: { min: H / 2 - 300, max: H / 2 + 300 }, speedX: { min: -3000, max: -1800 },
      lifespan: 400, alpha: { start: 0.8, end: 0 }, scaleY: { min: 0.5, max: 1.5 }, angle: 0, rotate: 90,
      frequency: 16, quantity: 2, blendMode: 'ADD', emitting: false,
    });
    layer.add([dim, band, bandEdge, portraitGlow, portrait, lines]);
    // One pre-rendered name/skill pair per unit.
    const texts = new Map<string, { who: Phaser.GameObjects.Text; name: Phaser.GameObjects.Text }>();
    for (const u of this.battle.getState().units) {
      const ult = u.skills.find((k) => k.id === 'ultimate');
      if (!ult) continue;
      const name = this.add.text(-600, H / 2 + 40, ult.name.toUpperCase(), { fontFamily: 'sans-serif', fontSize: '96px', fontStyle: 'bold italic', color: '#ffffff', stroke: '#000000', strokeThickness: 10 }).setOrigin(0.5).setAngle(-12);
      const who = this.add.text(-600, H / 2 - 80, u.name, { fontFamily: 'sans-serif', fontSize: '52px', fontStyle: 'bold', color: '#ffe7b0' }).setOrigin(0.5).setAngle(-12);
      // Glow baked into the text texture once (canvas shadow), not a live GPU filter: the live glow
      // filter cost a slow frame on most cut-ins in Android run 3.
      const glow = u.side === 'ally' ? '#f2b134' : '#ff3020';
      name.setPadding(40, 40, 40, 40).setShadow(0, 0, glow, 28, true, true);
      layer.add([who, name]);
      texts.set(u.id, { who, name });
    }
    // Warm-up: draw everything once, nearly invisible, so textures and shaders are ready
    // before the first ultimate. Battle start is already a loading moment.
    for (const { who, name } of texts.values()) { who.setPosition(W / 2, H / 2); name.setPosition(W / 2, H / 2); }
    for (const k of ['kai-cutin', 'sera-cutin', 'mina-cutin', 'doha-cutin', 'warlord-cutin']) portrait.setTexture(k).setPosition(W / 2, H / 2);
    layer.setAlpha(0.01);
    this.time.delayedCall(50, () => {
      layer.setVisible(false).setAlpha(1);
      for (const { who, name } of texts.values()) { who.setX(-600); name.setX(-600); }
    });
    this.cut = { layer, dim, band, bandEdge, portrait, portraitGlow, lines, texts };
  }

  /** Full-screen ultimate cut-in: dim, angled band, portrait slide, name with glow, speed lines, flash. */
  private async cutIn(unitId: string) {
    perf.cutIns++;
    perf.tag('cut-in', 1600 / this.speed);
    const c = this.cut;
    const u = this.battle.getUnit(unitId);
    const color = this.colors.get(unitId)!;
    const pair = c.texts.get(unitId);
    if (!pair) return;
    const { who, name } = pair;
    for (const t of c.texts.values()) { t.who.setVisible(t.who === who); t.name.setVisible(t.name === name); }
    c.dim.setAlpha(0);
    c.band.setFillStyle(color, 0.95).setX(-W);
    c.bandEdge.setX(-W);
    // Units with real art show it; the rest keep the tinted placeholder disc.
    const art = cutinKey(u);
    if (art) c.portrait.setTexture(art).clearTint().setScale(1.3);
    else c.portrait.setTexture('unit').setTint(color).setScale(3.2);
    c.portrait.setPosition(W + 300, H / 2 - 40).setAlpha(1);
    c.portraitGlow.setTint(u.side === 'ally' ? GOLD : 0xff3020).setPosition(W + 300, H / 2 - 40).setAlpha(1).setVisible(!art);
    who.setX(-600);
    name.setX(-600);
    c.layer.setVisible(true);
    c.lines.start();

    const tw = (cfg: Phaser.Types.Tweens.TweenBuilderConfig) => new Promise<void>((r) => this.tweens.add({ ...cfg, onComplete: () => r() }));
    this.tweens.add({ targets: c.dim, alpha: 0.65, duration: 150 });
    await Promise.all([
      tw({ targets: [c.band, c.bandEdge], x: W / 2, duration: 220, ease: 'Cubic.out' }),
      tw({ targets: [c.portrait, c.portraitGlow], x: W * 0.68, duration: 260, ease: 'Cubic.out' }),
      tw({ targets: [name, who], x: W * 0.4, duration: 280, ease: 'Back.out', delay: 60 }),
    ]);
    await tw({ targets: [c.portrait, c.portraitGlow], x: W * 0.62, duration: 600 });
    this.cameras.main.flash(180, 255, 240, 200);
    await Promise.all([
      tw({ targets: [c.band, c.bandEdge, name, who], x: '-=1600', duration: 200, ease: 'Cubic.in' }),
      tw({ targets: [c.portrait, c.portraitGlow], x: '+=900', alpha: 0, duration: 200, ease: 'Cubic.in' }),
      tw({ targets: c.dim, alpha: 0, duration: 220 }),
    ]);
    c.lines.stop();
    c.layer.setVisible(false);
    // Impact burst on the opposing side.
    const foes = this.battle.getState().units.filter((x) => x.side !== u.side);
    for (const f of foes) { const v = this.views.get(f.id)!; this.gold.explode(30, v.home.x, v.home.y); }
    this.cameras.main.shake(300, 0.012);
    buzz('ultimate');
  }

  private banner(text: string) {
    const t = this.add.text(W / 2, H / 2, text, { fontFamily: 'sans-serif', fontSize: '110px', fontStyle: 'bold', color: '#ffe7b0', stroke: '#000', strokeThickness: 12 }).setOrigin(0.5).setDepth(900).setScale(0.3);
    this.tweens.add({ targets: t, scale: 1, duration: 300, ease: 'Back.out' });
  }

  private refreshBars() {
    for (const u of this.battle.getState().units) {
      const v = this.views.get(u.id);
      if (!v) continue;
      v.hpFill.scaleX = Math.max(0, u.hp / u.maxHp);
      v.shieldFill.scaleX = Math.min(1, u.shield / u.maxHp);
      v.ultFill.scaleX = u.ultCharge;
    }
  }

  private updateTurnOrder() {
    const order = this.battle.turnOrder(this.orderIcons.length);
    this.orderIcons.forEach((icon, i) => {
      const id = order[i];
      icon.setVisible(!!id);
      if (!id) return;
      const k = i === 0 ? 1.1 : 0.85;
      const r = roundKey(this.battle.getUnit(id));
      if (r) icon.setTexture(r).clearTint().setScale((80 / 256) * k).setAlpha(1);
      else icon.setTexture('icon').setTint(this.colors.get(id)!).setScale(k).setAlpha(id.startsWith('a') ? 1 : 0.85);
    });
  }

  // ---------- benchmark ----------

  private finishBench() {
    this.running = false;
    const r = perf.endBench();
    this.tapCheck(r);
  }

  /** Auto plays the whole run, so tap lag is measured in a short check afterwards: 5 taps on a target. */
  private tapCheck(r: BenchResult) {
    const layer = this.add.container(0, 0).setDepth(2000);
    const bg = this.add.rectangle(W / 2, H / 2, W, H, 0x0b0b12, 0.9).setInteractive();
    const info = this.add.text(W / 2, 520, 'Tap check: tap the circle 5 times', { fontFamily: 'sans-serif', fontSize: '50px', color: '#ffffff', align: 'center' }).setOrigin(0.5);
    const target = this.add.circle(W / 2, H / 2, 150, GOLD).setInteractive();
    layer.add([bg, info, target]);
    let n = 0;
    target.on('pointerdown', (p: Phaser.Input.Pointer) => {
      n++;
      target.setFillStyle(n % 2 ? 0x4cd964 : GOLD).setScale(0.9);
      perf.tap(p.event.timeStamp);
      info.setText(`Tap check: ${5 - n} more`);
      if (n < 5) return;
      target.disableInteractive();
      // Wait one frame so the last tap is measured.
      this.time.delayedCall(100, () => {
        layer.destroy();
        r.tapMedianMs = perf.tapMedianMs;
        perf.saveBench(r);
        this.showResult(r);
      });
    });
    target.on('pointerup', () => target.setScale(1));
    // CI smoke runs have no fingers: skip the check after a few seconds.
    if (new URLSearchParams(location.search).get('secs')) this.time.delayedCall(1500, () => { if (n < 5) { layer.destroy(); perf.saveBench(r); this.showResult(r); } });
  }

  private showResult(r: BenchResult) {
    const layer = this.add.container(0, 0).setDepth(2000);
    const bg = this.add.rectangle(W / 2, H / 2, W - 80, 1260, 0x0b0b12, 0.95).setStrokeStyle(4, !r.valid ? 0xffcc00 : r.pass ? 0x4cd964 : 0xff3b30);
    const lines = [
      !r.valid ? 'RERUN (app was paused)' : r.pass ? 'PASS' : 'MISS',
      `Avg ${r.avgFps} fps  (judged at 60)`,
      `Display: ${r.display}`,
      `1% low ${r.low1Fps} fps`,
      `Frames over 25ms ${r.slowPct}%   >50ms: ${r.hitches}`,
      `Slow frames at: ${r.slowCauses || 'none'}`,
      `Slow frames from: game code ${r.slowCode}, GPU/OS ${r.slowDevice}`,
      `Worst frame ${r.worstMs} ms`,
      `Measured ${r.activeSeconds}s   paused ${r.pausedSeconds}s (${r.pauses}x)`,
      `First battle frame ${r.firstFrameMs} ms`,
      `Tap response ${r.tapMedianMs ?? '–'} ms`,
      `Cut-ins ${r.cutIns}   Frames ${r.frames}`,
      '',
      'Screenshot this, then tap for the map',
    ];
    const txt = this.add.text(W / 2, H / 2, lines.join('\n'), { fontFamily: 'sans-serif', fontSize: '40px', color: '#ffffff', align: 'center', lineSpacing: 16, wordWrap: { width: W - 160 } }).setOrigin(0.5);
    layer.add([bg, txt]);
    bg.setInteractive().on('pointerdown', () => this.scene.start('map'));
  }
}
