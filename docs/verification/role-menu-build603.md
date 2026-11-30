# Roles list controls and scroll retention — build 603

- Version: RoleShuffle 5.0.1, branch `version/5.0.1`.
- R.E.P.O. 0.5.4; MenuLib 2.6.3; REPOConfig 1.3.0.
- Guide starts with one List options disclosure showing the active display mode.
- Settings keeps Presets and List options; filters, eligibility and team controls
  are expanded on demand. Active filter criteria remain visible when collapsed.
- Guide and Settings expansion state are independent, reset when Roles closes.
  No settings or feature permissions were changed.
- Content offsets are captured before rebuilding rows and restored after final
  layout. Restore updates visible content, scrollbar handle, target and animation
  state together. Shorter results clamp the offset. Roles pages remember their
  positions until the menu closes; new testing sublists explicitly start at top.
- Reflection uses the five fields verified in the installed game. No global
  scroll reset patch is installed and native wheel/keyboard input stays intact.

## Validation

- Main Release build 603: zero warnings/errors; auto profile copying disabled.
- ScrollChecks: 396 scroll retention/native contract checks; 243 installed-game
  wheel-expression and production-transpiler checks. Includes repeat refresh,
  growing/shrinking lists, pending animation, nonzero origins and invalid offsets.
- RoleSettingsChecks: 845 role settings, 135 Base Upgrade settings, 248 save
  adjustments, 63 preset persistence, 237 quality-of-life/disclosure and 23 testing
  authority checks; configuration and migration checks also passed.
- All 21 localization catalogs: 7,660 phrases and bundled glyph coverage passed.
- Test-GameFieldAccess: 731 compiled references passed against original game DLL.
- README: 50,322 characters; CHANGELOG heading spacing preserved.
- Tests use simulated Unity geometry and native assembly inspection. Rendering,
  mouse/controller operation and transitions in the running game were not tested.

## Deployment

- RSO_TEST: 7 files verified against package; existing plugin/config backed up.
- DLL SHA-256: `dd380ec3d3cbc83ab7328c93fc89efcce1c79c656720c312ff201bf040027ddc`.
- Backup: `D:/Documents/R.E.P.O. MOD/RoleShuffle/tmp/deployments/before-build603-20261130-141300`.
- Configuration unchanged; dependencies unchanged from build 601.
- Published v5.0.0 ZIP unchanged: `8922f890529184dd953bc488f767d4b41a9256201f6a042bc168f93260211a32`.
