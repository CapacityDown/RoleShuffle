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
        // Keep active filters visible even when their controls are folded away.
        if (!expanded && (_roleQuery.Length > 0 || _roleCategory != RoleCategory.All || _roleScope != RoleListScope.All))
        {
            string scope = _roleScope == RoleListScope.Enabled ? "Enabled roles" : _roleScope == RoleListScope.Eligible ? "Eligible or conditional" : "All";
            string summary = RoleText.Format("Search: {0}", _guideLanguage, _roleQuery.Length == 0 ? Localized("All") : _roleQuery) + " / " +
                RoleText.Format("Category: {0}", _guideLanguage, Localized(_roleCategory.ToString())) + " / " +
                RoleText.Format("Show: {0}", _guideLanguage, Localized(scope));
            foreach (string line in WrapGuideText(MeasurementText(page), summary, ContentWidth(page), _guideLanguage))
                entries.Add(new RoleMenuEntry(line, 18, FontStyles.Normal, GuideLineHeight, false, UseLanguageFont));
        }
        return expanded;
    }
}
