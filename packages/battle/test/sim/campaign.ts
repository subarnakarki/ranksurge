/**
 * Campaign simulation: an "average" free player clears the six districts with auto battle.
 * Used for the GDD pacing target (about 100-190 battles to clear all six districts).
 *
 * Player model (documented so balance changes are judged against a fixed player):
 * - Starts with Kai, Toma and Lio and 1,000 crystals, like the prototype.
 * - Recruits 10 at a time whenever crystals allow; fields the 3 strongest hunters.
 * - Splits Kai's stat points evenly across Strength, Vitality and Agility.
 * - Auto-equips the best gear on the team after every win; salvages nothing; no paid items.
 * - Attempts the next uncleared breach; after a loss, replays the last cleared breach once.
 * - Daily quest is ignored (a pure battle count, not days).
 */
import {
  breachEnemies, breachLevel, estimateBattleSeconds, breachRewards, bestGear, createRng, gainXp, gearBonus, hunterStats, recruit, rollLoot, runBattle,
  BREACHES_PER_DISTRICT, DISTRICTS, HUNTER_LEVEL_CAP, MAX_STARS, DUPLICATE_REFUND, RECRUIT_COST, STAT_POINTS_PER_LEVEL,
  type GearItem, type UnitDef,
} from '../../src/index.js';

export interface CampaignResult { /** Estimated length of every fight at 2x, Auto. */ fightSeconds: number[]; battles: number; wins: number; losses: number; kaiLevel: number; cleared: number; recruits: number; finished: boolean }

interface Owned { level: number; xp: number; stars: number; gear: GearItem[] }

export function simulateCampaign(seed: number, maxBattles = 2000): CampaignResult {
  const rng = createRng(seed);
  const total = DISTRICTS.length * BREACHES_PER_DISTRICT;
  const fightSeconds: number[] = [];
  let crystals = 1000, pity = 0, recruits = 0, cleared = 0, battles = 0, wins = 0, losses = 0;
  const kai = { level: 1, xp: 0, gear: [] as GearItem[] };
  const roster = new Map<string, Owned>([['toma', { level: 1, xp: 0, stars: 1, gear: [] }], ['lio', { level: 1, xp: 0, stars: 1, gear: [] }]]);
  let bag: GearItem[] = [];

  const kaiPoints = () => { const p = (kai.level - 1) * STAT_POINTS_PER_LEVEL; const t = Math.floor(p / 3); return { str: t + (p % 3 > 0 ? 1 : 0), vit: t + (p % 3 > 1 ? 1 : 0), agi: t }; };
  const power = (id: string, o: Owned) => { const s = hunterStats(id, o.level, o.stars); return s.hp / 10 + s.atk * 2 + s.def; };
  const team = () => [...roster.entries()].sort((a, b) => power(b[0], b[1]) - power(a[0], a[1])).slice(0, 3);
  const defs = (): UnitDef[] => {
    const kb = hunterStats('kai', kai.level, 1, kaiPoints());
    return [
      { kind: 'hunter', hunterId: 'kai', level: kai.level, statPoints: kaiPoints(), bonus: gearBonus(kb, kai.gear) },
      ...team().map(([id, o]): UnitDef => ({ kind: 'hunter', hunterId: id, level: o.level, stars: o.stars, bonus: gearBonus(hunterStats(id, o.level, o.stars), o.gear) })),
    ];
  };
  const equip = () => {
    const units: { gear: GearItem[] }[] = [kai, ...team().map(([, o]) => o)];
    const pool = [...bag, ...units.flatMap((u) => u.gear)];
    for (const u of units) { u.gear = bestGear(pool); for (const g of u.gear) pool.splice(pool.indexOf(g), 1); }
    bag = pool;
  };
  const doRecruits = () => {
    while (crystals >= RECRUIT_COST.ten) {
      crystals -= RECRUIT_COST.ten; recruits += 10;
      const out = recruit(rng, pity, 10); pity = out.pity;
      for (const r of out.results) {
        const o = roster.get(r.hunterId);
        if (!o) roster.set(r.hunterId, { level: 1, xp: 0, stars: 1, gear: [] });
        else if (o.stars < MAX_STARS) o.stars++;
        else crystals += DUPLICATE_REFUND;
      }
    }
  };

  doRecruits();
  let replayNext = false;
  while (cleared < total && battles < maxBattles) {
    const idx = replayNext ? Math.max(0, cleared - 1) : cleared;
    replayNext = false;
    const d = Math.floor(idx / BREACHES_PER_DISTRICT), g = idx % BREACHES_PER_DISTRICT;
    const enemies = breachEnemies(d, g);
    const res = runBattle({ seed: rng.int(2 ** 31), allies: defs(), enemies });
    battles++;
    fightSeconds.push(estimateBattleSeconds(res.events));
    if (res.winner !== 'ally') { losses++; replayNext = true; continue; }
    wins++;
    const L = breachLevel(d, g), first = idx === cleared;
    const rw = breachRewards(L, first);
    crystals += rw.crystals;
    Object.assign(kai, gainXp(kai, rw.xp));
    for (const [, o] of team()) Object.assign(o, gainXp(o, rw.xp, HUNTER_LEVEL_CAP));
    bag.push(...rollLoot(rng, L, enemies.map((e) => ({ boss: e.kind === 'monster' && !!e.boss })), DISTRICTS[d]!.boss.name));
    if (first) cleared++;
    doRecruits();
    equip();
  }
  return { fightSeconds, battles, wins, losses, kaiLevel: kai.level, cleared, recruits, finished: cleared === total };
}
