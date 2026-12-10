// Hunter License card sharing (card art from @ranksurge/license-card).
import { Capacitor } from '@capacitor/core';
import { Directory, Filesystem } from '@capacitor/filesystem';
import { Share } from '@capacitor/share';
import { licenseCard, type PlayerSave } from '@ranksurge/battle';
import { licenseCardPng } from '@ranksurge/license-card';
import { logEvent, today } from './store';

function toBase64(blob: Blob): Promise<string> {
  return new Promise((resolve, reject) => {
    const r = new FileReader();
    r.onload = () => resolve(String(r.result).split(',')[1] ?? '');
    r.onerror = () => reject(r.error);
    r.readAsDataURL(blob);
  });
}

/** Renders the player's license and opens the share sheet (downloads in a desktop browser). */
export async function shareLicense(save: PlayerSave, from: string): Promise<string> {
  const card = licenseCard(save);
  const blob = await licenseCardPng(card, { portraitUrl: 'art/kai-icon.webp', issued: today() });
  const text = `${card.name}, ${card.rank}-Rank hunter. Level ${card.level} in Ranksurge.`;
  logEvent('license_share', { from, rank: card.rank, level: card.level, platform: Capacitor.getPlatform() });
  if (Capacitor.isNativePlatform()) {
    const { uri } = await Filesystem.writeFile({ path: 'ranksurge-license.png', data: await toBase64(blob), directory: Directory.Cache });
    await Share.share({ title: 'My Hunter License', text, files: [uri], dialogTitle: 'Share your license' });
    return 'Shared';
  }
  const file = new File([blob], 'ranksurge-license.png', { type: 'image/png' });
  if (navigator.canShare?.({ files: [file] })) {
    await navigator.share({ files: [file], title: 'My Hunter License', text });
    return 'Shared';
  }
  const a = document.createElement('a');
  a.href = URL.createObjectURL(blob);
  a.download = 'ranksurge-license.png';
  a.click();
  setTimeout(() => URL.revokeObjectURL(a.href), 5000);
  return 'Downloaded';
}
