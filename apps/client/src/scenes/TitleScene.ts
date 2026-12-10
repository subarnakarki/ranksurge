import Phaser from 'phaser';
import { loadSave, logEvent } from '../game/store';
import { systemHint, tutorial } from '../game/tutorial';

const W = 1080;
const H = 1920;

/** Title: Kai's key art, then either the first-time intro (straight into breach 1) or the map. */
export class TitleScene extends Phaser.Scene {
  constructor() { super('title'); }

  preload() {
    this.load.image('kai-key', 'art/kai-key.webp');
  }

  create() {
    this.add.image(W / 2, H / 2, 'kai-key').setDisplaySize(W, H);
    // Darken the bottom so the title reads over the art.
    const g = this.add.graphics();
    g.fillGradientStyle(0x0b0b12, 0x0b0b12, 0x0b0b12, 0x0b0b12, 0, 0, 0.95, 0.95).fillRect(0, H * 0.55, W, H * 0.45);
    this.add.text(W / 2, 1480, 'RANKSURGE', {
      fontFamily: 'sans-serif', fontSize: '128px', fontStyle: 'bold italic', color: '#ffe7b0', stroke: '#1e1a17', strokeThickness: 12,
    }).setOrigin(0.5).setShadow(0, 0, '#f5b83d', 30, true, true).setPadding(30, 30, 30, 30);
    this.add.text(W / 2, 1590, 'Old Market · playtest build', { fontFamily: 'sans-serif', fontSize: '34px', color: '#c8c8d8' }).setOrigin(0.5);
    const tap = this.add.text(W / 2, 1760, 'Tap to start', { fontFamily: 'sans-serif', fontSize: '44px', color: '#ffffff' }).setOrigin(0.5);
    this.tweens.add({ targets: tap, alpha: 0.3, duration: 800, yoyo: true, repeat: -1 });

    let step = 0;
    this.input.on('pointerdown', () => {
      if (tutorial.seen('intro')) { this.scene.start('map'); return; }
      if (step++ === 0) {
        tap.setVisible(false);
        systemHint(this, 1000,
          'Hunter license: Kai, E-Rank.\nThe weakest hunter in Kaelport.\n\nA breach has torn open in the Old Market. You are the closest hunter.\n\nTap to enter the breach.');
        return;
      }
      tutorial.done('intro');
      const save = loadSave();
      logEvent('breach_start', { district: 0, breach: 0, kaiLevel: save.kai.level, oaths: [], tutorial: true });
      this.scene.start('battle', { breach: 0, oaths: [], auto: false });
    });
  }
}
