// Light haptics on big moments (phones only; a no-op in the browser and during the benchmark,
// so benchmark runs stay comparable with earlier ones).
import { Capacitor } from '@capacitor/core';
import { Haptics, ImpactStyle } from '@capacitor/haptics';
import { perf } from '../perf';

export function buzz(kind: 'hit' | 'ultimate' | 'win') {
  if (!Capacitor.isNativePlatform() || perf.benching) return;
  const style = kind === 'hit' ? ImpactStyle.Light : kind === 'ultimate' ? ImpactStyle.Heavy : ImpactStyle.Medium;
  Haptics.impact({ style }).catch(() => { /* device without a vibrator */ });
}
