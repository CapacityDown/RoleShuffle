# Roles filter removal — build 605

RoleShuffle 5.0.1, branch `version/5.0.1`; R.E.P.O. 0.5.4 / MenuLib 2.6.3.

- Removed name search, category/scope filtering, clear controls, stored filter
  state, match predicates and filter-only translation entries from all lists.
- Guide, settings and draw-status pages use the full catalog in role-number order.
  Existing hidden-role placeholders and disclosure rules are retained.
- Overview/details/draw-status display modes, presets, team controls and scroll
  retention remain available. Japanese List options label is now 一覧設定.
- Moved the independent team controls into RoleMenuTeamComposition.cs; removed
  obsolete RoleMenuFilters.cs and RoleListFilter.cs and their project references.
- Updated current-use README and the unpublished 5.0.1 changelog description.

## Validation

- Release build 605: zero warnings/errors.
- RoleSettingsChecks: 845 role, 135 Base Upgrade, 248 save adjustment, 63 preset,
  42 quality-of-life/disclosure and 23 role-testing checks passed; config/migration
  checks also passed. Obsolete filter tests retired; full-list/disclosure checks retained.
- DrawEligibilityChecks: 2,359 passed; production planner/runtime/sync/UI with
  native world and upgrades simulated. Pending-state assertion matches brief copy.
- Localization resources: 7,580 phrases and glyph coverage passed across 21 locales.
- Original-game field access: 731 compiled references passed.
- README: 49,915 characters; no filter instructions remain.
- Actual game UI rendering and operation were not tested.

## Deployment

- RSO_TEST: 7 files verified; plugin and config backed up; config unchanged.
- DLL SHA-256: `a6fb484140df07f136cc87392b83d9b95828f8d443927024e80aef40f26e2728`.
- Backup: `D:/Documents/R.E.P.O. MOD/RoleShuffle/tmp/deployments/before-build605-20261130-142624`.
- Published v5.0.0 ZIP unchanged: `8922f890529184dd953bc488f767d4b41a9256201f6a042bc168f93260211a32`.
