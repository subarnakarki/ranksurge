// First-session guidance: one-time hints shown as amber System windows. Which hints have been
// seen lives in localStorage next to the save, so a fresh install (or "Reset save") replays them.
import Phaser from 'phaser';
import { logEvent } from './store';

export type HintId = 'intro' | 'strike' | 'skill' | 'ultimate' | 'auto' | 'hunters' | 'oaths';
const KEY = 'ranksurge.tutorial';
const GOLD = 0xe39b2e;

function read(): Set<string> {
  try { return new Set(JSON.parse(localStorage.getItem(KEY) ?? '[]') as string[]); } catch { return new Set(); }
}

export const tutorial = {
  seen(id: HintId): boolean { return read().has(id); },
  /** Marks a hint as done and logs it, so the playtest funnel shows where new players stop. */
  done(id: HintId) {
    const s = read();
    if (s.has(id)) return;
    s.add(id);
    localStorage.setItem(KEY, JSON.stringify([...s]));
    logEvent('tutorial', { step: id, n: s.size });
  },
  reset() { localStorage.removeItem(KEY); },
};

/**
 * An amber "System" window (license-style, never blue/holographic) with an optional bouncing
 * arrow pointing at a control. Not interactive, so taps pass through to the game.
 */
export function systemHint(scene: Phaser.Scene, y: number, text: string, arrow?: { x: number; y: number }): Phaser.GameObjects.Container {
  const W = 1080;
  const c = scene.add.container(0, 0).setDepth(1500);
  const body = scene.add.text(W / 2, y + 22, text, {
    fontFamily: 'sans-serif', fontSize: '36px', color: '#fff1c2', align: 'center', lineSpacing: 8, wordWrap: { width: 860 },
  }).setOrigin(0.5);
  const h = Math.max(150, body.height + 90);
  const bg = scene.add.rectangle(W / 2, y, 940, h, 0x1e1a17, 0.94).setStrokeStyle(4, GOLD);
  const tab = scene.add.rectangle(W / 2, y - h / 2, 200, 44, GOLD);
  const label = scene.add.text(W / 2, y - h / 2, 'SYSTEM', { fontFamily: 'sans-serif', fontSize: '26px', fontStyle: 'bold', color: '#1e1a17' }).setOrigin(0.5);
  c.add([bg, tab, label, body]);
  if (arrow) {
    const a = scene.add.triangle(arrow.x, arrow.y, 0, 0, 60, 0, 30, 44, GOLD);
    c.add(a);
    scene.tweens.add({ targets: a, y: arrow.y + 24, duration: 420, yoyo: true, repeat: -1, ease: 'Sine.inOut' });
  }
  c.setAlpha(0);
  scene.tweens.add({ targets: c, alpha: 1, duration: 200 });
  return c;
}
