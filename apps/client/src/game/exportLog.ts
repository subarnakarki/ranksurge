// Playtest log export: the event log, last benchmark and a save summary as one JSON file.
// On the phone it goes through the native share sheet (email it, drop it in Drive, AirDrop...);
// in a browser it downloads.
import { Capacitor } from '@capacitor/core';
import { Directory, Encoding, Filesystem } from '@capacitor/filesystem';
import { Share } from '@capacitor/share';
import { rankOf, teamPower } from '@ranksurge/battle';
import { loadSave, logEvent, readEvents } from './store';

export function buildLog() {
  const save = loadSave();
  let lastBench: unknown = null;
  try { lastBench = JSON.parse(localStorage.getItem('ranksurge.lastBench') ?? 'null'); } catch { /* ignore */ }
  return {
    exportedAt: new Date().toISOString(),
    platform: Capacitor.getPlatform(),
    ua: navigator.userAgent,
    save: { kaiLevel: save.kai.level, rank: rankOf(save.kai.level), cleared: save.cleared, power: teamPower(save), gold: save.gold, crystals: save.crystals, echoes: Object.keys(save.echoes) },
    lastBench,
    events: readEvents(),
  };
}

/** Returns where the file went, for a short confirmation on screen. */
export async function exportLog(): Promise<string> {
  const log = buildLog();
  logEvent('log_export', { events: log.events.length });
  const json = JSON.stringify(log, null, 1);
  const name = `ranksurge-log-${log.exportedAt.replace(/[:.]/g, '-')}.json`;
  if (Capacitor.isNativePlatform()) {
    const { uri } = await Filesystem.writeFile({ path: name, data: json, directory: Directory.Cache, encoding: Encoding.UTF8 });
    await Share.share({ title: 'Ranksurge playtest log', files: [uri], dialogTitle: 'Send playtest log' });
    return 'Shared';
  }
  const a = document.createElement('a');
  a.href = URL.createObjectURL(new Blob([json], { type: 'application/json' }));
  a.download = name;
  a.click();
  setTimeout(() => URL.revokeObjectURL(a.href), 5000);
  return 'Downloaded';
}
