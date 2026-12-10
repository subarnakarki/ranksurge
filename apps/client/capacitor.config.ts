import type { CapacitorConfig } from '@capacitor/cli';
const config: CapacitorConfig = {
  appId: 'com.ranksurge.enginetest',
  appName: 'Ranksurge Test',
  webDir: 'dist',
  android: { webContentsDebuggingEnabled: true },
};
export default config;
