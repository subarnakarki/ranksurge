# Skins and shop plan

**Version 1.1** · history:

- 1.1 (2026-12-12): step 1 built (PR #67): skin rules, the Wardrobe with a 3D preview stage, a Looks picker on every hunter including Kai, and one test skin, Kai "Lantern Festival" (Palette, 300 crystals). Real-money purchases are still not built.
- 1.0 (2026-12-12): first version. Subarna asked where skins and other purchases stand, then said yes to a plan for the catalog, prices, preview and equip, and how it ties into looks and server purchase checks. Nothing here is built or set up yet.

## Where things stand

- **Built:** the Shard Shop (hunter shards for hunters and Echo shards), crystal summons, and a per-hunter `look` setting. Today a look is either the base look or the awakened look at 6 stars, picked on the hunter's Ascension panel. Painted art already follows the look (`Art.ArtName` picks `haru-awakened` when that art exists).
- **Built in 1.1 (PR #67):** `Core/Skins.cs` (catalog, buy once with crystals, wear, save migration that drops unknown skins and looks that can't be worn), `PlayerSave.skins`, a `look` for Kai, the Wardrobe and its preview stage (the hunter turns on the Old Market arena; Attack, Ultimate and Show base buttons), and a Looks picker on each hunter's screen. The test skin is a Palette tint plus a glow colour on the existing model, so it needed no Meshy credits. Painted card and cut-in art falls back to the base art until skin art exists. Rival hunters always show the base look.
- **Not built:** Outfit and Signature skins, the rest of the Season 1 catalog, a paid shop, the payments package, purchase history and restore, and the server check of each purchase.
- **Blocked on setup:** real-money purchases need Subarna's Google Play developer account (products and prices live in Play Console) and the Unity Cloud project (server checks run in Cloud Code). See the [release readiness plan](2026-12-12-release-readiness.md) and the [backend plan](2026-12-11-backend.md).

## Principles

1. **Cosmetic only.** Skins change looks, effects and voice lines, never stats. Paying never makes a team stronger through a skin.
2. **Every skin is a direct buy.** No random paid boxes for skins, so a player always knows what they get.
3. **Crystals are the one shop currency.** Skins cost crystals. Crystals come from play and from crystal packs bought with real money. This keeps one price list, lets free players earn skins slowly, and means only crystal packs need Play Console products at first.
4. **The server owns the ledger.** Once Cloud Code is live, buying a skin and granting crystals both run on the server, and a skin is owned only when the server says so.

## Catalog: Season 1

Three tiers, so most hunters can get something cheap and the favourites can get something special.

| Tier | What changes | Suggested price | Example |
|---|---|---|---|
| **Palette** | New colours and materials on the existing model, a tinted skill glow, a recoloured card | 300 crystals | Kai "Lantern Festival": red and gold coat, warm chain glow |
| **Outfit** | New outfit pieces on the model's sockets (coat, armour, helm or hood), a new weapon mesh, new card and cut-in art | 800 crystals | Sera "Stormwatch Captain": long coat, new sword |
| **Signature** | Everything in Outfit, plus a new ultimate effect, a short entrance on the battle intro and one new voice line | 1,600 crystals | Haru "Ashen Oath": burning armour, new ultimate trail |

Season 1 suggestion, 8 skins: Kai, Sera, Haru and Aya get Outfit or Signature skins (the starter lead plus the S and A ranks players chase); Mina, Doha, Lio and Yuna get Palette skins. A themed set (for example "Lantern Festival") gets one shared backdrop on the shop card, so the season reads as one release.

Prices are a starting point for the economy simulator in the [improvement plan](2026-12-12-improvement-plan.md) to check against how many crystals free play earns a week. Recruit costs 100 crystals for one pull and 900 for ten, so a Palette skin is three pulls and a Signature skin is under two ten-pulls.

## Real money: crystal packs

Consumable products in Play Console. Subarna creates them and sets the prices; Play shows each player their local price. A suggested ladder to start from:

| Product id | Crystals | Suggested US price |
|---|---|---|
| `crystals_small` | 120 | $0.99 |
| `crystals_medium` | 650 | $4.99 |
| `crystals_large` | 1,400 | $9.99 |
| `crystals_xl` | 3,000 | $19.99 |
| `crystals_xxl` | 8,000 | $49.99 |
| `starter_pack` | 600 + one Palette skin, once per account | $2.99 |

Later, after the first skins ship: a season pass (free and paid tracks, skins on the paid track) and direct skin bundles (a skin plus crystals) as their own Play products.

## How it ties into looks

- **Save:** `PlayerSave.skins`, a list of owned skin ids such as `kai.lantern`. A hunter's existing `look` field holds the worn skin id, the same way it holds `awakened` today.
- **Rules (Core):** `Skins` catalog (id, hunter, tier, crystal price, season, name); `Skins.Buy(save, id)` checks ownership of the hunter, the price and duplicates; `Ascension.SetLook` accepts any owned skin of that hunter. Tests cover buying, refusing without crystals, and equipping.
- **Art:** painted art follows the look already (`kai-lantern-cutin`, `kai-lantern-round`). For 3D, `Hunter3D` gets a per-look variant: a material set for Palette skins, extra socket meshes and a weapon swap for Outfit skins, and effect colours for skill glows. This uses the socket system in the [hunter 3D models plan](2026-12-11-hunter-3d-models.md), so skins never need a whole new rig. Signature skins add a skill effect override and a voice clip.
- **Making the art:** outfit pieces and weapons can be made in Meshy from approved sheets, as the hunters were. That uses Subarna's Meshy credits, so each batch waits for Subarna's go.

## Preview and equip

- **Wardrobe:** a new tab on the shop screen, which becomes **Shop** with Shards, Wardrobe and (later) Crystals tabs. Each skin card shows the hunter, tier, price and an Owned or Worn tag.
- **Preview:** tapping a card opens a stage with the 3D model turning slowly, buttons to play its attack and ultimate animation with the skin's effects, and the new cut-in art. Nothing is spent until Buy.
- **Buy:** one confirm dialog with the price and the crystals left after. When crystals are short, the dialog offers the crystal packs (once payments are live) or says how to earn more.
- **Equip:** the looks row on the hunter's Ascension panel becomes a picker: Base, Awakened (6 stars) and every owned skin, each with a small preview. Buying a skin offers "Wear it now".
- **Not owned yet:** the picker shows the hunter's skins with a lock and price, and tapping one opens its preview in the Wardrobe.

## Purchases and the server

1. **Crystal packs (Unity IAP with Google Play Billing).** The game starts the purchase; Play returns a receipt; the game sends it to a Cloud Code function, which checks it with Google before adding crystals to the server save. The game only shows the new balance the server returns. The purchase is acknowledged after the server grants it, so an interrupted purchase is retried, not lost.
2. **Skins bought with crystals.** A Cloud Code `BuySkin` function spends crystals and adds the skin in one step, so neither can be edited on the phone.
3. **Refunds.** A refunded crystal pack is taken back through Play's voided purchases list, checked by the server, as the backend plan's anti-cheat section expects.
4. **History and restore.** The shop shows a purchase history read from the server. Skins and crystals live in the server save, so a new phone gets them on sign-in. A Restore button asks Play for any purchase that was paid but not yet granted.
5. **Before the server exists:** skins bought with crystals can ship first, on the phone only, so the Wardrobe, previews and art can be tested. They move to the server with the rest of the economy.

## Store and policy notes

- The content rating already lists in-game purchases because of summons; skins add nothing new to that.
- Summon odds stay shown on the Recruit screen. Skins are direct buys, so they need no odds.
- The Data safety form gains purchase history once payments are live; the privacy policy draft already lists purchases.

## Order of work

1. **Skins with crystals, on the phone (M):** the catalog, save field, buy and equip rules with tests, the Wardrobe tab, the preview stage and the looks picker. One Palette skin with real art to prove the pipeline.
2. **Season 1 art (M per batch):** the other seven skins, after Subarna approves each sheet and says go on Meshy credits.
3. **Server economy (L):** from the backend plan, with `BuySkin` added. Needs the Unity Cloud project.
4. **Crystal packs (M):** Unity IAP, the server receipt check, the Crystals tab, history and restore. Needs the Play Console products and the closed test to try real purchases with test cards.
5. **Later:** the season pass and skin bundles.

## Questions for Subarna

1. Which hunters get Season 1 skins, and should the first theme be "Lantern Festival" or something tied to the story's districts?
2. Are the crystal prices for the three tiers about right, before the economy simulator checks them?
3. Should the starter pack be in the first release of payments?
