using System.Collections.Generic;
using MenuLib.MonoBehaviors;
using TMPro;

namespace REPOJP.StageRoles;

internal sealed partial class RoleMenu
{
    private static bool _guideOptionsExpanded, _settingsOptionsExpanded;

    private static bool AddListOptions(REPOPopupPage page, List<RoleMenuEntry> entries, string? mode = null)
    {
        RoleMenuView view = _activeView;
        bool guide = view == RoleMenuView.Guide;
        bool expanded = guide ? _guideOptionsExpanded : _settingsOptionsExpanded;
        string label = (expanded ? "[-] " : "[+] ") + Localized("List options");
        if (!string.IsNullOrEmpty(mode)) label += " — " + mode;
        entries.Add(new RoleMenuEntry(label, 20, FontStyles.Bold, 40, false, UseLanguageFont, () =>
        {
            if (_openPage != page || _activeView != view) return;
            if (guide) _guideOptionsExpanded = !_guideOptionsExpanded;
            else _settingsOptionsExpanded = !_settingsOptionsExpanded;
            RefreshCurrentRoleList(page);
        }, isControl: true));
        return expanded;
    }
}
