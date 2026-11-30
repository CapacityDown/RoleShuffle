# Roles menu copy cleanup — build 604

RoleShuffle 5.0.1 on `version/5.0.1`, R.E.P.O. 0.5.4, MenuLib 2.6.3.

- Removed recurring introductory notes from role/preset settings, Base Upgrades,
  personal upgrade details, draw eligibility and team/filter controls.
- Removed repeated capability restrictions and duplicated utility captions.
- Kept actual unavailable/empty/off states visible with concise labels, including
  host data pending and zero candidates. Actions retain all authority/save/scene gates.
- Collapsed filter summaries show applied criteria without unused All labels.
- History and report pages use brief headings/instructions. All 21 catalogs updated.
- Preset overwrite/copy confirmations, role descriptions and gameplay are unchanged.

## Validation

- Release build 604: zero warnings and errors.
- RoleSettingsChecks: 845 role, 135 Base Upgrade, 248 save adjustment, 63 preset,
  237 quality-of-life/disclosure and 23 role-testing checks passed; configuration
  and migration checks also passed. Updated existing text expectations; unavailable
  controls remain disabled without repeated restriction notes.
- Localization resource check: 7,760 phrases and bundled glyph coverage passed.
- Original-game field access check: 731 compiled references passed.
- README: 50,322 characters. CHANGELOG heading spacing preserved.
- Live game rendering and operation were not exercised.

## Deployment

- RSO_TEST: 7 files verified; prior plugin and config backed up.
- Configuration unchanged.
- DLL SHA-256: `f0505780f5173d038adcf73f845000a4105979542b8ea84216d8d877b33272e5`.
- Backup: `D:/Documents/R.E.P.O. MOD/RoleShuffle/tmp/deployments/before-build604-20261130-142100`.
- v5.0.0 release ZIP preserved: `8922f890529184dd953bc488f767d4b41a9256201f6a042bc168f93260211a32`.
