using System;
using System.Collections.Generic;
using MenuLib.MonoBehaviors;
using TMPro;

namespace REPOJP.StageRoles;
internal sealed partial class RoleMenu
{
    private static void AddTeamCompositionControls(REPOPopupPage page, List<RoleMenuEntry> entries)
    {
        void Save(Action action)
        {
            try { action(); }
            catch (Exception error)
            { _utilityMessage = Localized("Operation failed. Check the RoleShuffle log."); StageRolesPlugin.ModLogger.LogError(error); }
            RefreshRoleSettingsRows(page);
        }
        bool editable = RoleSelectionSettings.CanEdit;
        if (!editable) return;
        entries.Add(new RoleMenuEntry(RoleText.Format("Team composition: {0}", _guideLanguage,
            Localized(_config.TeamCompositionEnabled.Value ? "ON" : "OFF")), 20, FontStyles.Bold, 40, false, UseLanguageFont,
            () => { if (_openPage != page || _activeView != RoleMenuView.Settings) return;
                Save(() => StageRolesPlugin.Instance.RoleSettings.TrySetTeamComposition(!_config.TeamCompositionEnabled.Value)); }, isControl: true));
        if (!_config.TeamCompositionEnabled.Value) return;
        foreach (bool support in new[] { false, true })
        {
            int value = support ? _config.TeamSupportMinimum.Value : _config.TeamDangerMaximum.Value;
            Action? Adjust(int delta) => value + delta < (support ? 0 : 1) || value + delta > 30 ? null : () =>
            {
                if (_openPage != page || _activeView != RoleMenuView.Settings) return;
                Save(() => StageRolesPlugin.Instance.RoleSettings.TryAdjustTeamTarget(support, delta));
            };
            entries.Add(new RoleMenuEntry(Localized(support ? "Minimum support roles" : "Maximum danger roles"),
                18, FontStyles.Normal, 36, false, UseLanguageFont,
                adjustment: new RoleMenuAdjustment(value, Adjust(-1), Adjust(1))));
        }
    }
}
