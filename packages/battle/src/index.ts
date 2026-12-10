/**
 * @ranksurge/battle public API. Anything not exported here is internal.
 * See API.md for the contract and versioning rules.
 */
export const API_VERSION = '0.1.1';

export { createRng, type Rng } from './rng.js';
export { Battle, createBattle, runBattle, replayBattle, RULES, type BattleResult } from './battle.js';
export { OATHS, oathAttackBonus, type OathData } from './oaths.js';
export {
  HUNTERS, MONSTERS, DISTRICTS, RANK_BASE, BREACHES_PER_DISTRICT, STAT_POINTS_PER_LEVEL,
  hunterStats, monsterStats, rankOf, xpToNext, breachLevel,
  type HunterData, type MonsterData, type DistrictData, type StatPoints,
} from './data.js';
export {
  breachEnemies, breachRewards, gainXp, rollEchoBind, DAILY_QUEST, HUNTER_LEVEL_CAP, ECHO_BIND_CHANCE,
  type BreachRewards, type Leveling,
} from './breach.js';
export {
  recruit, rollRank, recruitsUntilGuarantee, RECRUIT_ODDS, RECRUIT_POOL, RECRUIT_COST, S_RANK_GUARANTEE, MAX_STARS, DUPLICATE_REFUND,
  type RecruitResult, type RecruitOutcome,
} from './recruit.js';
export {
  rollItem, rollLoot, itemStats, gearBonus, itemScore, enhanceCost, salvageValue, bestGear,
  RARITY_NAMES, MAX_ENHANCE, DROP_CHANCE, BOSS_DROPS,
  type GearItem, type GearSlot, type Rarity, type SubStat,
} from './gear.js';
export { estimateBattleSeconds, PACING } from './pacing.js';
export type * from './types.js';
export {
  newSave, parseSave, serializeSave, SaveError, SAVE_VERSION, TEAM_SIZE, MAX_SKILL_LEVEL, SKILL_LEVEL_REQ, SLICE_HUNTERS,
  ownsUnit, unitName, rosterKeys, gearOf, unitDef, teamPower, isBreachOpen,
  teamSetup, finishBreach, bindEcho,
  setTeam, spendStatPoints, trainCost, train, skillUpgradeCost, upgradeSkill, equip, autoEquip, enhance, salvage,
  licenseCard,
  type PlayerSave, type HunterProgress, type EchoProgress, type OwnedGear, type UnitKey, type BreachOutcome, type LicenseCard, type SkillSlotName,
} from './save.js';
