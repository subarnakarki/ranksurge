import Phaser from 'phaser';
import { BattleScene } from './scenes/BattleScene';
import { MapScene } from './scenes/MapScene';
import { ResultScene } from './scenes/ResultScene';
import { HunterScene } from './scenes/HunterScene';
import { TitleScene } from './scenes/TitleScene';
import { logEvent } from './game/store';
import { perf } from './perf';

// ?bench=1 starts the benchmark on launch; ?secs=N shortens it (for CI smoke runs).
const q = new URLSearchParams(location.search);
if (q.get('secs')) perf.benchSeconds = +q.get('secs')!;
if (q.get('bench')) perf.startBench();
logEvent('session_start', { ua: navigator.userAgent, w: innerWidth, h: innerHeight });
perf.attachHud(document.getElementById('hud') as HTMLDivElement);
// Independent rAF loop so frame timing is measured outside Phaser's own loop.
const tick = (ts: number) => { perf.frame(ts); requestAnimationFrame(tick); };
requestAnimationFrame(tick);

const game = new Phaser.Game({
  type: Phaser.WEBGL,
  parent: 'game',
  backgroundColor: '#0b0b12',
  width: 1080,
  height: 1920,
  scale: { mode: Phaser.Scale.FIT, autoCenter: Phaser.Scale.CENTER_BOTH },
  render: { antialias: true, powerPreference: 'high-performance' },
  input: { activePointers: 2 },
  // The benchmark (?bench=1) starts straight in battle; everything else starts on the title screen.
  scene: perf.benching ? [BattleScene, MapScene, ResultScene, HunterScene, TitleScene] : [TitleScene, MapScene, BattleScene, ResultScene, HunterScene],
});

// Time each Phaser step (update + render) so slow frames can be split into "our code" vs "the phone".
let stepStart = 0;
game.events.on(Phaser.Core.Events.PRE_STEP, () => { stepStart = performance.now(); });
game.events.on(Phaser.Core.Events.POST_RENDER, () => { perf.recordStep(performance.now() - stepStart); });
