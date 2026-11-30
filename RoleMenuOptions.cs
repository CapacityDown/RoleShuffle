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
            var active = new List<string>();
            if (_roleQuery.Length > 0) active.Add(RoleText.Format("Search: {0}", _guideLanguage, _roleQuery));
            if (_roleCategory != RoleCategory.All) active.Add(Localized(_roleCategory.ToString()));
            if (_roleScope != RoleListScope.All) active.Add(Localized(scope));
            string summary = string.Join(" / ", active);
            foreach (string line in WrapGuideText(MeasurementText(page), summary, ContentWidth(page), _guideLanguage))
                entries.Add(new RoleMenuEntry(line, 18, FontStyles.Normal, GuideLineHeight, false, UseLanguageFont));
        }
        return expanded;
    }
}
