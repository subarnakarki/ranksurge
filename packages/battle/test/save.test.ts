import { describe, expect, it } from 'vitest';
import {
  autoEquip, bindEcho, createRng, enhance, equip, finishBreach, isBreachOpen, licenseCard, newSave, parseSave, runBattle, salvage,
  serializeSave, setTeam, skillUpgradeCost, spendStatPoints, teamPower, teamSetup, train, trainCost, unitDef, upgradeSkill, xpToNext,
  SaveError, type PlayerSave,
} from '../src/index.js';

const win = (save: PlayerSave, d: number, g: number, seed = 1, today?: string) => finishBreach(save, { district: d, breach: g, winner: 'ally', today }, createRng(seed));
/** Clears breaches in order with forced wins, for setting up states. */
const clearTo = (save: PlayerSave, n: number) => { let s = save; while (s.cleared < n) s = win(s, Math.floor(s.cleared / 4), s.cleared % 4, s.cleared).save; return s; };

describe('newSave', () => {
  it('starts the slice: Kai plus Sera, Narae and Gunho on the team, nothing cleared', () => {
    const s = newSave();
    expect(s.team).toEqual(['kai', 'sera', 'mina', 'doha']);
    expect(s.cleared).toBe(0);
    expect(s.inventory.find((g) => g.equippedBy === 'kai')?.name).toBe('Worn Chain Blade');
  });
  it('can start with the prototype roster instead', () => {
    expect(newSave({ hunters: ['toma', 'lio'] }).team).toEqual(['kai', 'toma', 'lio', null]);
    expect(() => newSave({ hunters: ['nobody'] })).toThrow(SaveError);
  });
});

describe('breach flow', () => {
  it('only the next breach in order is open', () => {
    const s = newSave();
    expect(isBreachOpen(s, 0, 0)).toBe(true);
    expect(isBreachOpen(s, 0, 1)).toBe(false);
    expect(() => teamSetup(s, 0, 1, 1)).toThrow(/locked/);
    expect(isBreachOpen(win(s, 0, 0).save, 0, 1)).toBe(true);
  });
  it('teamSetup builds the battle from the saved team with gear', () => {
    const setup = teamSetup(newSave(), 0, 0, 42, ['no-ultimate']);
    expect(setup.allies).toHaveLength(4);
    expect(setup.allies[0]).toMatchObject({ kind: 'hunter', hunterId: 'kai' });
    expect((setup.allies[0] as { bonus: { atk: number } }).bonus.atk).toBeGreaterThan(0);
    expect(setup.oaths).toEqual(['no-ultimate']);
  });
  it('a win pays rewards, levels the team, rolls loot and never mutates the input', () => {
    const s = newSave();
    const before = serializeSave(s);
    const out = win(s, 0, 0);
    expect(serializeSave(s)).toBe(before);
    expect(out).toMatchObject({ won: true, firstClear: true, crystals: 186, gold: 85, xp: 44 });
    expect(out.save.cleared).toBe(1);
    expect(out.save.crystals).toBe(1186);
    expect(out.save.kai.xp).toBe(44);
    expect(out.save.inventory.length).toBe(1 + out.loot.length);
  });
  it('replaying a cleared breach pays 1x crystals and does not advance progress', () => {
    const s = win(newSave(), 0, 0).save;
    const out = win(s, 0, 0, 2);
    expect(out.firstClear).toBe(false);
    expect(out.crystals).toBe(62);
    expect(out.save.cleared).toBe(1);
  });
  it('a loss changes only the battle counters', () => {
    const s = newSave();
    const out = finishBreach(s, { district: 0, breach: 0, winner: 'enemy' }, createRng(1));
    expect(out.won).toBe(false);
    expect({ ...out.save, stats: s.stats }).toEqual(s);
    expect(out.save.stats).toMatchObject({ battles: 1, losses: 1, wins: 0 });
  });
  it('level-ups grant 5 stat points each and report rank changes', () => {
    let s = newSave();
    s = { ...s, kai: { ...s.kai, level: 9, xp: xpToNext(9) - 1 } };
    const out = win(s, 0, 0);
    expect(out.kaiLevelsGained).toBe(1);
    expect(out.statPointsGained).toBe(5);
    expect(out.save.kai.unspentPoints).toBe(5);
    expect([out.rankBefore, out.rankAfter]).toEqual(['E', 'D']);
  });
  it('clearing the boss reports the district and offers its echo', () => {
    const s = clearTo(newSave(), 3);
    const out = win(s, 0, 3);
    expect(out.districtCleared).toBe(0);
    expect(out.echoOffer).toBe('goblin');
    expect(out.loot.length).toBeGreaterThanOrEqual(2);
    expect(isBreachOpen(out.save, 1, 0)).toBe(true);
  });
  it('the daily quest pays once after 3 clears on the same day and resets the next day', () => {
    let s = newSave(), paid = 0;
    for (let i = 0; i < 5; i++) { const o = win(s, 0, 0, i, '2026-12-14'); paid += o.dailyQuestCrystals; s = o.save; }
    expect(paid).toBe(300);
    expect(win(s, 0, 0, 9, '2026-12-15').save.daily).toEqual({ day: '2026-12-15', clears: 1, claimed: false });
  });
});

describe('echo binding', () => {
  it('needs the boss defeated and binds only once', () => {
    expect(() => bindEcho(newSave(), 0, createRng(1))).toThrow(/not been defeated/);
    let s = clearTo(newSave(), 4);
    let bound = false;
    for (let seed = 1; !bound; seed++) ({ save: s, bound } = bindEcho(s, 0, createRng(seed)));
    expect(s.echoes.goblin).toMatchObject({ level: 4, rank: 'E' });
    expect(() => bindEcho(s, 0, createRng(1))).toThrow(/already bound/);
    expect(win(s, 0, 3).echoOffer).toBeNull();
    expect(unitDef(s, 'echo:goblin')).toMatchObject({ kind: 'echo', monsterId: 'goblin', level: 4 });
  });
});

describe('progression actions', () => {
  const rich = (s: PlayerSave) => ({ ...s, gold: 1e6 });
  it('spends stat points and refuses to overspend', () => {
    const s = { ...newSave(), kai: { ...newSave().kai, unspentPoints: 5 } };
    const t = spendStatPoints(s, 'str', 3);
    expect(t.kai).toMatchObject({ unspentPoints: 2, statPoints: { str: 3, vit: 0, agi: 0 } });
    expect(() => spendStatPoints(t, 'vit', 3)).toThrow(/Not enough/);
    expect(() => spendStatPoints(t, 'vit', 0)).toThrow();
  });
  it('trains hunters with gold, not Kai', () => {
    const s = rich(newSave());
    expect(trainCost(s, 'sera')).toBe(Math.round(xpToNext(1) * 3));
    expect(train(s, 'sera').hunters.sera!.level).toBe(2);
    expect(() => trainCost(s, 'kai')).toThrow();
    expect(() => train(newSave(), 'sera')).toThrow(/gold/);
  });
  it('upgrades skills with the level requirement', () => {
    let s = rich(newSave());
    expect(() => upgradeSkill(s, 'sera', 'skill')).toThrow(/level 5/);
    for (let i = 0; i < 4; i++) s = train(s, 'sera');
    const cost = skillUpgradeCost(s, 'sera', 'ultimate');
    const t = upgradeSkill(s, 'sera', 'ultimate');
    expect(t.hunters.sera!.skillLevels).toEqual([1, 1, 2]);
    expect(s.gold - t.gold).toBe(cost);
    expect(unitDef(t, 'sera')).toMatchObject({ skillLevels: [1, 1, 2] });
  });
  it('equips, swaps, auto-equips, enhances and salvages gear', () => {
    let s = rich(clearTo(newSave(), 4));
    expect(s.inventory.length).toBeGreaterThan(2);
    const weapon = s.inventory.find((g) => g.slot === 'weapon' && g.equippedBy === null)!;
    s = equip(s, weapon.id, 'kai');
    expect(s.inventory.filter((g) => g.equippedBy === 'kai' && g.slot === 'weapon').map((g) => g.id)).toEqual([weapon.id]);
    s = enhance(s, weapon.id);
    expect(s.inventory.find((g) => g.id === weapon.id)!.enhance).toBe(1);
    expect(() => salvage(s, weapon.id)).toThrow(/Unequip/);
    const p0 = teamPower(s);
    s = autoEquip(autoEquip(s, 'sera'), 'doha');
    expect(teamPower(s)).toBeGreaterThanOrEqual(p0);
    const free = s.inventory.find((g) => g.equippedBy === null);
    if (free) { const g0 = s.gold; s = salvage(s, free.id); expect(s.gold).toBeGreaterThan(g0); }
  });
  it('validates team changes', () => {
    const s = newSave();
    expect(() => setTeam(s, ['sera', 'kai', null, null])).toThrow(/Kai/);
    expect(() => setTeam(s, ['kai', 'sera', 'sera', null])).toThrow(/one slot/);
    expect(() => setTeam(s, ['kai', 'yuna', null, null])).toThrow(/Not owned/);
    expect(setTeam(s, ['kai', 'mina', null, 'sera']).team).toEqual(['kai', 'mina', null, 'sera']);
  });
});

describe('License card data', () => {
  it('shows rank, level, power, team, best echo and progress', () => {
    let s = clearTo(newSave(), 4);
    let bound = false;
    for (let seed = 1; !bound; seed++) ({ save: s, bound } = bindEcho(s, 0, createRng(seed)));
    const card = licenseCard(s);
    expect(card).toMatchObject({ name: 'Kai', rank: 'E', breachesCleared: 4, district: 'Harbor 7', hunters: 3, echoes: 1 });
    expect(card.bestEcho).toMatchObject({ key: 'echo:goblin', name: 'Goblin Echo', rank: 'E' });
    expect(card.team.map((t) => t.name)).toEqual(['Kai', 'Sera Vance', 'Narae Seol', 'Gunho Pyo']);
    expect(card.power).toBe(teamPower(s));
  });
  it('has no best echo before the first bind', () => {
    expect(licenseCard(newSave()).bestEcho).toBeNull();
  });
});

describe('storage', () => {
  it('round-trips through JSON', () => {
    const s = clearTo(newSave(), 3);
    expect(parseSave(serializeSave(s))).toEqual(s);
  });
  it('rejects saves it cannot trust', () => {
    expect(() => parseSave('{oops')).toThrow(SaveError);
    expect(() => parseSave({ ...newSave(), version: 2 })).toThrow(/version/);
    expect(() => parseSave({ ...newSave(), gold: -5 })).toThrow(/gold/);
    expect(() => parseSave({ ...newSave(), team: ['kai', 'yuna', null, null] })).toThrow(/doesn't own/);
    expect(() => parseSave({ ...newSave(), hunters: { ghost: { level: 1, xp: 0, stars: 1, skillLevels: [1, 1, 1] } } })).toThrow(/Unknown hunter/);
  });
});

describe('vertical slice playthrough (auto battle, no forced wins)', () => {
  it('a new player clears Old Market and binds the Goblin Warlord', () => {
    const rng = createRng(2026);
    let s = newSave(), battles = 0;
    while (s.cleared < 4 && battles < 50) {
      const d = 0, g = s.cleared;
      const r = runBattle(teamSetup(s, d, g, rng.int(2 ** 31)));
      s = finishBreach(s, { district: d, breach: g, winner: r.winner }, rng).save;
      battles++;
    }
    expect(s.cleared).toBe(4);
    let bound = false, tries = 0;
    while (!bound && tries < 20) {
      const r = runBattle(teamSetup(s, 0, 3, rng.int(2 ** 31)));
      s = finishBreach(s, { district: 0, breach: 3, winner: r.winner }, rng).save;
      if (r.winner === 'ally') { ({ save: s, bound } = bindEcho(s, 0, rng)); tries++; }
    }
    expect(bound).toBe(true);
    expect(licenseCard(s).bestEcho?.name).toBe('Goblin Echo');
  });
});
