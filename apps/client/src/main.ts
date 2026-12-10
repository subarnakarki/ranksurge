import Phaser from 'phaser';
import { BattleScene } from './scenes/BattleScene';
import { perf } from './perf';

// ?bench=1 starts the benchmark on launch; ?secs=N shortens it (for CI smoke runs).
const q = new URLSearchParams(location.search);
if (q.get('secs')) perf.benchSeconds = +q.get('secs')!;
if (q.get('bench')) perf.startBench();
perf.attachHud(document.getElementById('hud') as HTMLDivElement);
// Independent rAF loop so frame timing is measured outside Phaser's own loop.
const tick = (ts: number) => { perf.frame(ts); requestAnimationFrame(tick); };
requestAnimationFrame(tick);

new Phaser.Game({
  type: Phaser.WEBGL,
  parent: 'game',
  backgroundColor: '#0b0b12',
  width: 1080,
  height: 1920,
  scale: { mode: Phaser.Scale.FIT, autoCenter: Phaser.Scale.CENTER_BOTH },
  render: { antialias: true, powerPreference: 'high-performance' },
  input: { activePointers: 2 },
  scene: [BattleScene],
});
