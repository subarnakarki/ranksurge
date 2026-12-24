# Ranksurge release readiness

**Version 1.2** · history:

- 1.2 (2026-12-12): After "App not installed" on the API 36 APK, checks showed the build method ignored the workflow's target input, so Unity chose API 36 for every APK, including ones that installed fine. The target is not the install cause. PR #60 applies the input: the test APK targets API 35 and the Play app bundle API 36.
- 1.1 (2026-12-12): Store build and privacy policy draft started on Subarna's go-ahead. The store build is merged (PR #58): a manual "store" run of the Unity workflow builds a Google Play app bundle (AAB) signed with an upload key from the PLAY_UPLOAD_* secrets, skips itself when those secrets are missing, and keeps the bundle as a private 30-day workflow artifact, never a public release. The bundle targets Android API 36. The privacy policy is a private draft for Subarna, not in this repository and not published.
- 1.0 (2026-12-12): first version. Subarna asked whether we have everything needed to release, with player data storage and payments ready. Nothing here is built or signed up for yet.

## Short answer

Not yet. The game itself is in good shape, but nothing that a store release needs is switched on: player data lives only on the phone, there are no payments, and the build is a dev-signed APK. The gaps below are known and doable. The longest wait is Google's: a new personal developer account has to run a closed test with at least 12 testers opted in for 14 days in a row before it can publish to everyone.

## What we already have

- **The game:** 28 breaches across 7 districts, summons with odds shown on the Recruit screen, gear, Echoes, arena against AI, missions, login rewards, story with voices, tutorials and 17 hunters in 3D.
- **Cloud save code:** save revisions, merge rules with tests, a sync service and a Settings row ([backend plan](2026-12-11-backend.md), phase 1). It runs in local-only mode, because the Unity Gaming Services packages and a Unity Cloud project aren't set up yet.
- **Android build basics:** IL2CPP, ARM64, minimum Android 7.1, a dev signing key kept in repository secrets.

## Gaps

| Area | What's missing | Who |
|---|---|---|
| **Player accounts and cloud save** | A Unity Cloud project with Authentication and Cloud Save on, the packages added, and the existing sync connected. Google Play Games sign-in so progress moves to a new phone. An in-game way to delete the account and its data, which Google asks for when an app has accounts. | Subarna creates the project; I connect it |
| **Server-side currencies (anti-cheat)** | Summons, Shard Shop, rewards and login run on the server in Cloud Code using the same Core rules, so crystals and pulls can't be edited on the phone. | Me |
| **Payments** | Unity IAP with Google Play Billing, crystal packs first. Every purchase is checked on the server before crystals are granted. A paid section in the shop, purchase history and restore. | Subarna sets products and prices in Play Console; I build the rest |
| **Analytics and crash reports** | None today. Unity Analytics for the funnel and retention, and a crash and error reporter, so problems from testers show up without a bug report. | Me, after the Unity Cloud project exists |
| **Release build** | An Android App Bundle (AAB) instead of an APK, a separate upload key in secrets (the dev key never signs a release), Play App Signing, and a version code that goes up with every build. | Me, plus Subarna adding the upload key to secrets |
| **Size** | The APK is 135 MB. Play's base download limit for an app bundle is about 200 MB, so this fits, but it should be trimmed before more models arrive (see the [improvement plan](2026-12-12-improvement-plan.md)). | Me |
| **Privacy policy** | A public page stating what is collected (account id, save data, purchases, analytics, crash reports) and how to delete it. It can be hosted free on GitHub Pages from this repo. | I draft it; Subarna approves and publishes |
| **Play Console** | Developer account, payments profile, store listing (icon, screenshots, feature graphic, descriptions; [declare the AI-made ones](art/sources.md#store-listing-declaring-ai-made-pictures)), Data safety form, content rating questionnaire (it will show "In-game purchases (includes random items)" because of summons), target audience (not for children). | Subarna does the account, payments and forms; I prepare the text and images |
| **Closed test** | At least 12 testers opted in for 14 days in a row, then apply for production access. | Subarna recruits testers |

## Backend choice

**Recommendation: stay with Unity Gaming Services**, as already chosen in the [backend plan](2026-12-11-backend.md). The cloud save code is written for it, it's Unity's own backend, and Cloud Code runs C# so the existing Core rules can run on the server unchanged.

**Free tier, from Unity's pricing page (read 2026-12-11):** Authentication free; Cloud Save 5 GiB stored with 1,000,000 reads and 1,000,000 writes a month; Cloud Code 1,000,000 calls and 20 compute hours a month; Analytics up to 50,000 monthly active users. That covers testing and an early launch at no cost. Charges only start above those limits.

**Other costs:** a Google Play developer account has a one-time registration fee, and Google keeps a share of each purchase (15% on a developer's first $1M a year). Nothing else in this plan needs paying for.

## Order of work

1. **Subarna's setup:** create the free Unity Cloud project, and the Google Play developer account with its payments profile. Both need Subarna's own sign-up and, for Play, the registration fee.
2. **Accounts and cloud save live:** connect the sync, add Google Play Games sign-in and account deletion.
3. **Analytics, crash reports and the privacy policy.**
4. **Release build and closed test:** AAB, upload key, version codes, store listing draft, Data safety and rating forms. Start the 14-day closed test here, so the wait runs while the rest is built.
5. **Server-side currencies:** move summons, the Shard Shop and rewards into Cloud Code.
6. **Payments:** Unity IAP, server receipt checks, the paid shop, restore. Tested with Play's test cards inside the closed test.
7. **Apply for production access** once the 14 days are done and payments work in the test.

**Status (1.1):** the AAB build and version codes are done; the privacy policy draft is written and waits on Subarna's contact details and decisions. Steps 2, 3 and the code parts of 4 can start as soon as step 1 is done. Without step 1, I can still prepare the AAB build, the version codes, the privacy policy draft and the store listing text.

## Sources

- [Unity Gaming Services pricing](https://unity.com/products/gaming-services/pricing)
- [Google Play testing requirements for new personal developer accounts](https://support.google.com/googleplay/android-developer/answer/14151465)
