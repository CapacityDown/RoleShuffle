# Current stable compatibility — RoleShuffle v5.0.1

Verified 2026-11-30. Final UI build: 601. Branch: `version/5.0.1`.

## Versions and official sources

- [R.E.P.O. v0.5.4](https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1850460852980616),
  confirmed through the official Steam news API. Installed PlayerSettings version
  string: `0.5.4`; Unity `6000.3.28f1`. Steam public build `26893562`, depot 3241661
  manifest `5967301047733798532`. The user updated the game during this task;
  final native checks and build use the updated files.
- [MenuLib 2.6.3](https://thunderstore.io/c/repo/p/REPOModding/MenuLib/),
  [REPOConfig 1.3.0](https://thunderstore.io/c/repo/p/REPOModding/REPOConfig/), and
  [BepInExPack 5.4.2305](https://thunderstore.io/c/repo/p/BepInEx/BepInExPack/)
  confirmed as current active releases by the official Thunderstore experimental
  package API. BepInExPack remains unchanged; deployed BepInEx core is 5.4.23.5.
- Metadata snapshots and official dependency ZIPs: `tmp/compat-20261130`.

## Result

Rebuilt against v0.5.4, updated the tracked MenuLib reference, BepInEx dependency
minimums, package manifest and current documentation. MOD version remains 5.0.1.
No additional gameplay patch was required by the reviewed native changes.
The existing Lifter modifications still target PhysGrabObject Strength inputs;
vanilla PhysGrabber's new FPS-independent rotation input/sampling remains intact.
MenuLib's popup interaction/escape fixes and REPOConfig's refactored setting
handling are used directly. Existing role balancing and config values are retained.

## Validation

- Final build 601: zero warnings/errors. Automatic profile copy disabled.
- RoleShuffle native contracts: 670 method/Harmony/reflection checks; 723 field
  references; 15 localization/roulette refresh contracts.
- v0.5.4 IL-sensitive suites: Lifter 253,050; Scroll 243; Engineer 359; Rigger 157.
- Porter native contract 39; DualWielder 118; Courier 20.
- MenuLib: 150 game-call/shared-reflection checks and 66 direct game fields.
  All 226 old public API entries retained; 32 named native reflection bindings
  checked, including MenuPage interaction priority and interactability.
- REPOConfig: 123 game-call/shared-reflection checks; one direct native field;
  110 references into the updated MenuLib all resolve.
- Compiled dependency attributes match MenuLib 2.6.3 / REPOConfig 1.3.0;
  compiled MenuLib reference is 2.6.3.0.
- Twelve lifecycle suites passed; logs are in `tmp/compat-20261130/lifecycle`.
  Gameplay is simulated by those harnesses; native-sensitive checks listed above
  were repeated after the game update.
- Settings: 396 bindings / 2,483 audit checks; Lifter migration 19; ability
  configuration 386; combat migration 23; Hunter migration 72; Courier migration
  491; role settings 845; Base settings 135; save adjustment 248; presets 63;
  duplicate/filter/breakdown 229; test menu authority 23. All passed.
- Game UI 787; Hunter battery 85; expression handling 111 passed.
- Documentation: 1,590 bilingual checks; README 49,801 characters;
  CHANGELOG 24,106 characters; UTF-8 without BOM and valid version-heading spacing.
- `git diff --check` passed. Prior v5.0.0 release ZIPs were hash-verified unchanged.

## Artifacts

- Installed Assembly-CSharp.dll, 5,993,984 bytes:
  `fd720445ea0f5912062e71c9cabc90cdb17d95576112e48a4758baa29b5e878a`.
- RoleShuffle DLL:
  `9b86fe9067b73227c332250fb8bee3ebad3ae1d45801810a319bf060ac0a962e`.
- MenuLib DLL:
  `4ca986d8d341949cf7c56d3e1cdce5c8ee387690ac4d59afa5ba14424f8a1f39`.
- MenuLib ZIP:
  `6f6d9ab5f83bd1e0e2d68928c31086b110f2418f9a0d5d88e97a7af1dceb3fe0`.
- REPOConfig DLL:
  `575fbfcc9fc146b9ab57e0922e11b134868b56e0e049272549017629317bb1af`.
- REPOConfig ZIP:
  `3ccf4c99bd561b07db03372bb3f6ca729c791790f5c4c7eb97578d1815019758`.

## Deployment and limits

RSO_TEST deployed at `2026-11-30T13:56:29.6461227Z` with the game closed. All 17 files across
RoleShuffle, MenuLib and REPOConfig matched their source hashes. Profile metadata
now reflects the updated versions and dependencies. Gameplay config was not edited.
Backup: `tmp/deployments/before-build601-20261130-135628`, including old plugin
folders, build reference, config, manager metadata and previous release artifacts.
No new release ZIP was generated. Live game startup, rendered menu interaction,
physical handling and host-only multiplayer remain untested in this task.
Game assemblies and decompiled sources remain local and untracked.
