// Local save and playtest event log. Storage is localStorage for now (works in the Capacitor
// WebView); swap for @capacitor/preferences if the OS ever clears WebView storage on testers.
import { newSave, parseSave, serializeSave, SaveError, type PlayerSave } from '@ranksurge/battle';

const SAVE_KEY = 'ranksurge.save';
const LOG_KEY = 'ranksurge.events';
const SESSION = Math.random().toString(36).slice(2, 10);

export function loadSave(): PlayerSave {
  const raw = localStorage.getItem(SAVE_KEY);
  if (!raw) return newSave();
  try {
    return parseSave(JSON.parse(raw));
  } catch (e) {
    // Keep the broken save for bug reports instead of silently overwriting it.
    localStorage.setItem(`${SAVE_KEY}.broken.${Date.now()}`, raw);
    logEvent('save_reset', { reason: e instanceof SaveError ? e.message : String(e) });
    return newSave();
  }
}

export function writeSave(save: PlayerSave) {
  localStorage.setItem(SAVE_KEY, serializeSave(save));
}

export function resetSave() {
  localStorage.removeItem(SAVE_KEY);
  logEvent('save_cleared', {});
}

/** Local calendar day, used for the daily quest. */
export function today(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

export interface LoggedEvent { t: number; session: string; name: string; data: Record<string, unknown> }

/** Appends a playtest event. Capped so the log can't grow without limit on a tester's phone. */
export function logEvent(name: string, data: Record<string, unknown>) {
  try {
    const log: LoggedEvent[] = JSON.parse(localStorage.getItem(LOG_KEY) ?? '[]');
    log.push({ t: Date.now(), session: SESSION, name, data });
    localStorage.setItem(LOG_KEY, JSON.stringify(log.slice(-5000)));
  } catch { /* logging must never break the game */ }
}

export function readEvents(): LoggedEvent[] {
  try { return JSON.parse(localStorage.getItem(LOG_KEY) ?? '[]'); } catch { return []; }
}
