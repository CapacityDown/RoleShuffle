using System;
using System.Collections.Generic;
using System.Text;
using MenuLib.MonoBehaviors;
using TMPro;

namespace REPOJP.StageRoles;

internal sealed partial class RoleMenu
{
    private static int _presetOverwriteSlot = -1;

    private static string RoleSettingsSignature()
    {
        bool editable = RoleSelectionSettings.CanEdit;
        StringBuilder signature = new(editable ? "host:" : "guest:");
        signature.Append(RoleGuideSync.VisibilitySignature(_config));
        if (editable)
        {
            signature.Append('|').Append(_config.Enabled.Value).Append(':').Append(StageRolesPlugin.Instance.RoleSettings.CustomPresets.Revision);
            foreach (StageRole role in RoleCatalog.AllRoles)
                signature.Append('|').Append(_config.RoleIsEnabled(role)).Append(':').Append(_config.RoleWeightValue(role));
        }
        return signature + RoleFilterSignature + _config.TeamCompositionEnabled.Value + ":" + _config.TeamDangerMaximum.Value + ":" + _config.TeamSupportMinimum.Value;
    }

    private static void RefreshRoleSettingsRows(REPOPopupPage page)
    {
        bool editable = RoleSelectionSettings.CanEdit;
        bool available = editable || RoleGuideSync.VisibilitySignature(_config) != "*";
        RoleMenuView view = _activeView;
        List<RoleMenuEntry> entries = new();
        void Text(string value, bool separatorBefore = false)
        {
            foreach (string line in WrapGuideText(MeasurementText(page), value, ContentWidth(page), _guideLanguage))
            {
                entries.Add(new RoleMenuEntry(line, GuideFontSize, FontStyles.Normal, GuideLineHeight,
                    false, UseLanguageFont, separatorBefore: separatorBefore));
                separatorBefore = false;
            }
        }
        void Button(string label, Action action, bool enabled = true, StageRole? emblem = null,
            bool emblemGrayedOut = false, bool separatorBefore = false)
        {
            Action? click = enabled ? () =>
            {
                if (_openPage != page || _activeView != view) return;
                try { action(); }
                catch (Exception exception)
                {
                    _utilityMessage = Localized("Operation failed. Check the RoleShuffle log.");
                    StageRolesPlugin.ModLogger.LogError(exception);
                }
                if (_openPage == page && _activeView == view) RefreshRoleSettingsRows(page);
            } : null;
            entries.Add(new RoleMenuEntry(label, 20, FontStyles.Bold, emblem.HasValue ? 56 : 40,
                false, UseLanguageFont, click, emblem, emblem.HasValue && RoleCatalog.IsSecretRole(emblem.Value),
                isControl: true, emblemGrayedOut: emblemGrayedOut, isOff: emblemGrayedOut,
                separatorBefore: separatorBefore));
        }
        bool Enabled(StageRole role) => editable ? _config.RoleIsEnabled(role) : RoleGuideSync.IsVisible(role, _config);

        Text(Localized("ON/OFF applies from the next role assignment."));
        if (!editable) Text(Localized("Only the host can change roles or apply presets."));
        if (_utilityMessage.Length > 0) Text(_utilityMessage);

        if (view == RoleMenuView.Presets)
        {
            Button(Localized("BACK TO ROLE SETTINGS"), () => SwitchView(page, RoleMenuView.Settings), separatorBefore: true);
            Text(Localized("Presets change role ON/OFF only."));
            if (editable)
            {
                var saved = StageRolesPlugin.Instance.RoleSettings.CustomPresets;
                if (!saved.Available) Text(Localized("Saved presets unavailable."));
                for (int slot = 0; slot < CustomRolePresets.Capacity; slot++)
                {
                    int index = slot;
                    var preset = saved.Get(slot);
                    string name = PresetLabel(slot, preset);
                    Text(name + " — " + (preset == null ? Localized("Empty") :
                        RoleText.Format("Enabled roles: {0}/{1}", _guideLanguage, preset.Count, RoleCatalog.AllRoles.Count)),
                        separatorBefore: true);
                    if (preset != null)
                        Text(RoleText.Format("Note: {0}", _guideLanguage,
                            preset.Note.Length > 0 ? preset.Note : Localized("No note")));
                    Button(RoleText.Format("Edit note: {0}", _guideLanguage, name),
                        () => EditCustomPresetNote(page, index), preset != null);
                    Button(RoleText.Format("Apply: {0}", _guideLanguage, name), () =>
                    {
                        if (StageRolesPlugin.Instance.RoleSettings.TryApplyCustomPreset(index)) SwitchView(page, RoleMenuView.Settings);
                    }, preset != null);
                    Button(RoleText.Format("Rename: {0}", _guideLanguage, name), () => RenameCustomPreset(page, index), preset != null);
                    if (preset != null)
                        for (int destination = 0; destination < CustomRolePresets.Capacity; destination++)
                        {
                            int target = destination;
                            if (target == index) continue;
                            Button(RoleText.Format("Duplicate to: {0}", _guideLanguage, PresetLabel(target, saved.Get(target))),
                                () => PreviewPresetCopy(index, target));
                        }
                    if (_presetTransferSlot == index && _presetTransfer != null)
                    {
                        var draft = _presetTransfer;
                        Text(Localized("Duplicate preview"));
                        Text(PresetLabel(index, draft));
                        Text(RoleText.Format("Note: {0}", _guideLanguage, draft.Note));
                        foreach (StageRole role in RoleCatalog.AllRoles)
                            if (draft.Includes(role) != (preset?.Includes(role) ?? false))
                                Text((draft.Includes(role) ? "+ " : "- ") + RoleCatalog.DisplayName(role));
                        Text(Localized("Only this saved slot changes. Active role settings stay unchanged."));
                        Button(Localized("Confirm save to this slot"), () => ConfirmPresetTransfer(index, draft));
                        Button(Localized("CANCEL"), ClearPresetTransfer);
                    }
                    bool confirm = preset != null && _presetOverwriteSlot == index;
                    string key = confirm ? "Confirm overwrite: {0}" : preset == null ? "Save current: {0}" : "Overwrite: {0}";
                    Button(RoleText.Format(key, _guideLanguage, name), () =>
                    {
                        if (!RoleSelectionSettings.CanEdit) return;
                        if (confirm && _presetOverwriteSlot != index) return;
                        if (preset != null && !confirm) { _presetOverwriteSlot = index; return; }
                        if (StageRolesPlugin.Instance.RoleSettings.TrySaveCustomPreset(index, confirm))
                        { _utilityMessage = Localized("Saved."); _presetOverwriteSlot = -1; }
                    }, saved.Available);
                    if (confirm) Button(Localized("CANCEL"), () => _presetOverwriteSlot = -1);
                }
            }
            foreach (RolePresetDefinition preset in RolePresets.All)
            {
                Button(RoleText.Format("Apply: {0}", _guideLanguage, Localized(preset.Name)), () =>
                {
                    if (StageRolesPlugin.Instance.RoleSettings.TryApplyPreset(preset.Id))
                        SwitchView(page, RoleMenuView.Settings);
                }, editable, separatorBefore: true);
                Text(Localized(preset.Description));
                Text(RoleText.Format("Enabled roles: {0}/{1}", _guideLanguage, preset.Count, RoleCatalog.AllRoles.Count));
            }
        }
        else
        {
            Button(Localized("PRESETS"), () => SwitchView(page, RoleMenuView.Presets));
            if (AddListOptions(page, entries))
            {
                Button(Localized("Draw eligibility"), () => OpenDrawEligibility(page));
                AddTeamCompositionControls(page, entries);
                AddRoleFilters(page, entries);
            }
            if (!available) Text(Localized("Host role settings are not available yet."));
            else
            {
                int enabledCount = 0;
                bool hasCandidate = false;
                foreach (StageRole role in RoleCatalog.AllRoles)
                {
                    if (Enabled(role)) enabledCount++;
                    if (_config.RoleIsEnabled(role) && !RoleCatalog.IsSecretRole(role) && _config.RoleWeightValue(role) > 0)
                        hasCandidate = true;
                }
                Text(RoleText.Format("Enabled roles: {0}/{1}", _guideLanguage, enabledCount, RoleCatalog.AllRoles.Count));
                Text(RoleText.Format("Selection: {0}", _guideLanguage, Localized(RolePresets.MatchingName(Enabled))));
                if (editable && !_config.Enabled.Value) Text(Localized("Role assignment is disabled in MOD settings."));
                if (editable && !hasCandidate) Text(Localized("No regular roles with a positive weight are enabled. Random assignment has no candidates."));
                foreach (StageRole role in RoleCatalog.AllRoles)
                {
                    if (!MatchesRoleFilter(role)) continue;
                    bool roleEnabled = Enabled(role);
                    string state = Localized(roleEnabled ? "ON" : "OFF");
                    string label = $"[{state}] {RoleCatalog.DisplayName(role)}";
                    if (editable && _config.RoleWeightValue(role) == 0) label += " — " + Localized("Weight 0");
                    Button(label, () => StageRolesPlugin.Instance.RoleSettings.TrySetEnabled(role, !_config.RoleIsEnabled(role)),
                        editable, role, emblemGrayedOut: !roleEnabled);
                }
            }
        }
        ApplyEntries(page, entries);
        _openSignature = RoleSettingsSignature();
    }
}
