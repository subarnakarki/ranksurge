# @ranksurge/battle API (v0.1.0)

The contract between the battle rules and every other lane. The client renders the events this
module returns and never computes damage, turn order or odds itself.

**Stability:** everything exported from `src/index.ts` is public. Before 1.0, a breaking change bumps
the minor version (`0.1` to `0.2`) and is announced to the client lane; additions bump the patch.
Balance numbers (stats, multipliers, odds constants) can change in any version: they are data, not API.

## Running a battle

```ts
import { createBattle, breachEnemies } from '@ranksurge/battle';

const battle = createBattle({
  seed: 1234,                                   // same seed + same actions = same battle
  allies: [
    { kind: 'hunter', hunterId: 'kai', level: 5, statPoints: { str: 10, vit: 5, agi: 5 } },
    { kind: 'hunter', hunterId: 'sera', level: 5, stars: 1 },
    { kind: 'echo', monsterId: 'goblin', level: 4 },
  ],
  enemies: breachEnemies(0, 3),                 // Old Market boss breach
  oaths: ['no-ultimate'],                       // optional
});

let id: string | null;
while ((id = battle.nextActor())) {             // null once the battle is over
  const unit = battle.getUnit(id);
  const action = unit.side === 'ally' && !auto
    ? await askPlayer(unit)                     // { actorId: id, skillId: 'skill', targetId: 'e1' }
    : battle.autoAction(id);
  const events = battle.act(action);            // render these in order
}
battle.outcome;                                 // 'ally' | 'enemy'
```

| Call | Returns | Notes |
|---|---|---|
| `createBattle(setup)` | `Battle` | Throws on 0 or more than 4 allies, 0 or more than 3 enemies, or unknown ids. |
| `battle.nextActor()` | `string \| null` | Starts the next turn. Idempotent until `act`. `null` when over. |
| `battle.act(action)` | `BattleEvent[]` | Throws if it isn't that unit's turn or the skill isn't ready. |
| `battle.autoAction(id)` | `Action` | What Auto (and every enemy) would do. |
| `battle.getState()` | `BattleState` | Plain-object snapshot, safe to keep. |
| `battle.getUnit(id)` | `UnitState` | |
| `battle.turnOrder(n = 7)` | `string[]` | Next n actors, active unit first. Doesn't change the battle. |
| `battle.outcome` | `'ally' \| 'enemy' \| null` | A battle that hits 500 turns is a loss. |
| `battle.actions` | `Action[]` | With the setup, enough to rebuild the battle. |
| `runBattle(setup, choose?)` | `BattleResult` | Runs to the end on Auto (skip / auto-resolve, simulations). |
| `replayBattle(setup, actions)` | `Battle` | Saves, bug reports, replays. |

Unit ids are positional and stable: allies `a0` to `a3`, enemies `e0` to `e2`, in setup order.

## State

```ts
interface UnitState {
  id: string; name: string; side: 'ally' | 'enemy';
  kind: 'hunter' | 'monster' | 'echo'; defId: string; boss: boolean; level: number;
  hp: number; maxHp: number; shield: number; atk: number; def: number; spd: number; crit: number;
  turnMeter: number;  // 0-1
  ultCharge: number;  // 0-1, hunters only
  alive: boolean;
  skills: SkillInfo[]; // { id: 'basic' | 'skill' | 'ultimate', name, kind, fx, level, cooldown, cooldownLeft, ready, blockedBy? }
}
```

`blockedBy` is `'cooldown'`, `'charge'` (ultimate not full) or `'oath'`.

## Events

Each `act` returns events in the order they happen. Every list starts with `turn`, then `skill`.

| Event | Fields |
|---|---|
| `turn` | `turn, unitId` |
| `ultimate` | `unitId, skillName` (before `skill`; play the cut-in) |
| `skill` | `unitId, skillId, skillName, kind, fx, targetIds` |
| `damage` | `sourceId, targetId, amount, crit, absorbed, hp, shield` (`hp`/`shield` are after the hit) |
| `heal` | `sourceId, targetId, amount, hp` |
| `shield` | `sourceId, targetId, amount, shield` |
| `turnMeterPush` | `sourceId, targetId, amount, turnMeter` (both 0-1) |
| `death` | `unitId` |
| `end` | `winner` (last event of the battle) |

`fx` is a renderer key (`chain`, `surge-hook`, `tether-storm`, `slash`, `volt`, `heal`, ...). The rules ignore it.

## Content and progression

- `HUNTERS`, `MONSTERS`, `DISTRICTS`: content tables. Show `name`, never the id: names may change after trademark checks, ids won't.
- `breachEnemies(district, breach)`, `breachRewards(level, firstClear)`, `breachLevel(d, b)`.
- `hunterStats`, `monsterStats`, `rankOf(level)`, `xpToNext(level)`, `gainXp(cur, xp, cap?)`.
- `rollEchoBind(rng)` (70%), `OATHS`.
- Gear: `rollItem`, `rollLoot`, `itemStats`, `gearBonus(base, items)` (pass as a unit's `bonus`), `bestGear`, `enhanceCost`, `salvageValue`.
- Recruitment: `recruit(rng, pity, count)`, `RECRUIT_ODDS`, `S_RANK_GUARANTEE`, `recruitsUntilGuarantee(pity)`. Long-run S-Rank rate with the guarantee is about 2.83%.
- `estimateBattleSeconds(events, speed)`, `PACING`: battle length model, to be replaced by measured animation times.
- `createRng(seed)`: use it for anything random outside battles too, so runs can be replayed.
