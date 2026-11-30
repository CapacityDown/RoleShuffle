# Preset duplication removal — build 606

RoleShuffle 5.0.1 on `version/5.0.1`, R.E.P.O. 0.5.4 / MenuLib 2.6.3.

- Removed destination-copy buttons, difference previews, copy confirmation state,
  service copy/store entry points and unused copy translation resources.
- Removed RoleMenuPresetCopy.cs; retained shared label/list-refresh helpers in
  RoleMenuSettings.cs. Rename directly performs the existing atomic slot write.
- Three-slot persistence, schema 3, names, notes, normal save/overwrite confirmation
  and apply behavior remain intact. Existing user preset files were not edited.
- Current README and unpublished 5.0.1 changelog no longer describe duplication.

## Verification

- Release build 606: zero warnings/errors.
- RoleSettingsChecks: 845 role, 135 Base Upgrade, 248 save adjustment, 63 preset,
  39 metadata/migration/disclosure/breakdown and 23 role-testing checks passed;
  configuration/migration checks also passed. Removed obsolete copy tests.
- Localization: 7,460 phrases and glyph coverage across 21 catalogs passed.
- Original-game field access: 731 compiled references passed.
- README: 49,679 characters; CHANGELOG heading spacing preserved.
- Actual game UI operation was not exercised.

## Deployment

- RSO_TEST: 7 files verified; plugin/config backup retained; config unchanged.
- DLL SHA-256: `ce4b9b0d3310778cc26c443f7139fc4c0b133dd0b0a6dc43d58bf39c6cc3238c`.
- Backup: `D:/Documents/R.E.P.O. MOD/RoleShuffle/tmp/deployments/before-build606-20261130-143313`.
- Published v5.0.0 ZIP preserved: `8922f890529184dd953bc488f767d4b41a9256201f6a042bc168f93260211a32`.
