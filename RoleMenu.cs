using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HarmonyLib;
using MenuLib;
using MenuLib.MonoBehaviors;
using MenuLib.Structs;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace REPOJP.StageRoles;

internal sealed partial class RoleMenu : MonoBehaviour
{
    private const float RefreshIntervalSeconds = 0.25f;
    private const float MinimumContentWidth = 260f;
    private const float MaximumContentWidth = 520f;
    private const float AssignmentRowHeight = 32f;
    private const float GuideFontSize = 18f;
    private const float GuideTitleHeight = 30f;
    private const float GuideLineHeight = 25f;
    private const float GuideRoleSpacing = 10f;
    private const float RowPadding = 3f;
    private const float RowSpacing = 1.5f;
    private const float LanguageWrapWidthMultiplier = 1f;
    private const int RoleUiBuildNumber = 603;
    internal static int UiBuildNumber => RoleUiBuildNumber;

    private static bool _registered;
    private static readonly List<RoleMenuRow> _roleRows = new();
    private static StageRolesConfig _config = null!;
    private static REPOPopupPage? _openPage;
    private static MenuPage? _issuesDialog;
    private static int _issuesDialogDismissedFrame = -1;
    private static REPOButton? _assignmentsButton;
    private static REPOButton? _guideButton;
    private static REPOButton? _settingsButton;
    private static REPOButton? _baseUpgradesButton;
    private static REPOButton? _historyButton;
    private static REPOButton? _toolsButton;
    private static string _utilityMessage = string.Empty;
    private static REPOButton? _backButton;
    private static REPOLabel? _versionLabel;
    private static string _openSignature = string.Empty;
    private static string? _guideSignaturePayload;
    private static string? _guideVisibilitySignature;
    private static int _guideSignatureRevealed;
    private static string _guideSignature = string.Empty;
    private static bool _guideDetails;
    private static IReadOnlyList<RoleSnapshot>? _signatureAssignments;
    private static string _assignmentsSignature = string.Empty;
    private static bool _signatureTestingEnabled;
    private static string _signatureGuidePayload = string.Empty;
    private static string _signatureLocalSteamId = string.Empty;
    private static RoleGuideLanguage _signatureGuideLanguage;
    private static string _selectedAssignmentKey = string.Empty;
    private static bool _selectLocalAssignmentOnRefresh;
    private static RoleMenuView _activeView = RoleMenuView.Assignments;
    private static RoleGuideLanguage _guideLanguage = RoleGuideLanguage.English;
    private static bool _assignmentsEnabled = true;

    private static readonly Dictionary<RoleMenuView, float> _viewScrollOffsets = new();
    private static float? _restoreScrollOffset;
    private float _nextRefreshAt;

    internal static bool IsOpen { get; private set; }

    internal void Initialize(StageRolesConfig config)
    {
        _config = config;
        if (_registered)
        {
            return;
        }
        _registered = true;
        MenuAPI.AddElementToEscapeMenu(parent =>
        {
            CreateCornerRoleButton(parent, OpenRolePage);
        });
        MenuAPI.AddElementToLobbyMenu(parent =>
        {
            CreateCornerRoleButton(parent, OpenRoleGuidePage);
        });
    }

    private static void CreateCornerRoleButton(
        Transform parent,
        Action onClick)
    {
        REPOButton button = MenuAPI.CreateREPOButton(
            "ROLES",
            onClick,
            parent,
            Vector2.zero);
        RectTransform rect = button.rectTransform;
        Vector2 buttonSize = button.labelTMP.GetPreferredValues();
        button.overrideButtonSize = buttonSize;
        rect.SetInsetAndSizeFromParentEdge(
            RectTransform.Edge.Right,
            36f,
            buttonSize.x);
        rect.SetInsetAndSizeFromParentEdge(
            RectTransform.Edge.Top,
            36f,
            buttonSize.y);
    }

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }
        if (_openPage == null)
        {
            ClearOpenPageTracking();
            return;
        }
        if (Time.unscaledTime < _nextRefreshAt)
        {
            return;
        }

        _nextRefreshAt = Time.unscaledTime + RefreshIntervalSeconds;
        if (RoleHudEditor.IsOpen || _issuesDialog != null) return;
        RoleGuideLanguage savedLanguage = GameLocalization.Language;
        if (_guideLanguage != savedLanguage)
        { _guideLanguage = savedLanguage; _utilityMessage = string.Empty; SwitchView(_openPage, _activeView); return; }
        if (_activeView == RoleMenuView.UpgradeDetails)
        { if (_openSignature != UpgradeBreakdownSync.Signature) RefreshUpgradeDetails(_openPage); return; }
        if (_activeView == RoleMenuView.RoleTesting)
        {
            if (_openSignature != RoleTestingSignature()) RefreshRoleTestingRows(_openPage);
            return;
        }
        if (_activeView is RoleMenuView.Settings or RoleMenuView.Presets)
        {
            if (_openSignature != RoleSettingsSignature()) RefreshRoleSettingsRows(_openPage);
            return;
        }
        if (_activeView == RoleMenuView.BaseUpgradeSettings)
        {
            if (_openSignature != BaseUpgradeSettingsSignature()) RefreshBaseUpgradeSettingsRows(_openPage);
            return;
        }
        if (_activeView is RoleMenuView.History or RoleMenuView.Tools or RoleMenuView.Report)
        {
            string utilitySignature = UtilitySignature();
            if (_openSignature != utilitySignature) RefreshUtilityRows(_openPage);
            return;
        }
        if (_activeView == RoleMenuView.Guide)
        {
            string guideSignature = BuildGuideSignature();
            if (!string.Equals(
                    guideSignature,
                    _openSignature,
                    StringComparison.Ordinal))
            {
                RefreshGuideRows(_openPage);
            }
            return;
        }
        if (_activeView == RoleMenuView.BaseUpgrades)
        {
            string baseUpgradeSignature =
                BaseUpgradePageSignature();
            if (!string.Equals(
                    baseUpgradeSignature,
                    _openSignature,
                    StringComparison.Ordinal))
            {
                RefreshBaseUpgradeRows(_openPage);
            }
            return;
        }

        IReadOnlyList<RoleSnapshot> assignments = RoleAssignmentSync.Read();
        string signature = BuildSignature(assignments);
        if (!string.Equals(signature, _openSignature, StringComparison.Ordinal))
        {
            RefreshAssignmentRows(_openPage, assignments, signature);
        }
    }

    private static void OpenRolePage()
    {
        OpenRolePage(assignmentsEnabled: true);
    }

    private static void OpenRoleGuidePage()
    {
        OpenRolePage(assignmentsEnabled: false);
    }

    private static void OpenRolePage(bool assignmentsEnabled)
    {
        try { BuildRolePage(assignmentsEnabled); }
        catch (Exception exception)
        {
            REPOPopupPage? failedPage = _openPage;
            ClearOpenPageTracking();
            if (failedPage != null) Destroy(failedPage.gameObject);
            StageRolesPlugin.ModLogger.LogError($"Could not open Roles: {exception}");
        }
    }

    private static void BuildRolePage(bool assignmentsEnabled)
    {
        REPOPopupPage page = MenuAPI.CreateREPOPopupPage(
            "Roles",
            REPOPopupPage.PresetSide.Right,
            shouldCachePage: false,
            pageDimmerVisibility: true,
            spacing: RowSpacing);
        Padding padding = page.maskPadding;
        padding.top = 24f;
        padding.bottom = 0f;
        page.maskPadding = padding;

        _openPage = page;
        _roleRows.Clear();
        _viewScrollOffsets.Clear();
        _restoreScrollOffset = 0f;
        _guideOptionsExpanded = _settingsOptionsExpanded = false;
        _assignmentsEnabled = assignmentsEnabled;
        _activeView = assignmentsEnabled
            ? RoleMenuView.Assignments
            : RoleMenuView.Guide;
        _guideLanguage = GameLocalization.Language;
        _guideDetails = false;
        _guideEligibility = false;
        _utilityMessage = string.Empty;
        _openSignature = string.Empty;
        _selectedAssignmentKey = string.Empty;
        _selectLocalAssignmentOnRefresh = assignmentsEnabled;

        page.AddElement(parent =>
        {
            _assignmentsButton = CreateNavigationButton(
                "CURRENT ROLES",
                () => SwitchView(page, RoleMenuView.Assignments),
                parent,
                new Vector2(108f, 272f));
            _guideButton = CreateNavigationButton(
                "ROLE GUIDE",
                () => SwitchView(page, RoleMenuView.Guide),
                parent,
                new Vector2(108f, 240f));
            _settingsButton = CreateNavigationButton("ROLE SETTINGS", () => SwitchView(page, RoleMenuView.Settings), parent, new Vector2(108f, 208f));
            _baseUpgradesButton = CreateNavigationButton(
                "BASE UPGRADES",
                () => SwitchView(page, RoleMenuView.BaseUpgrades),
                parent,
                new Vector2(108f, 176f));
            _baseUpgradesButton.labelTMP.fontSize = 20f;
            _historyButton = CreateNavigationButton("DRAW HISTORY", () => SwitchView(page, RoleMenuView.History), parent, new Vector2(108f, 144f));
            _toolsButton = CreateNavigationButton("TOOLS", () => SwitchView(page, RoleMenuView.Tools), parent, new Vector2(108f, 112f));
            _versionLabel = MenuAPI.CreateREPOLabel(
                $"RoleShuffle v{StageRolesPlugin.PluginVersion}" +
                $"(build-{RoleUiBuildNumber})",
                parent,
                new Vector2(108f, 54f));
            _versionLabel.rectTransform.sizeDelta = new Vector2(190f, 24f);
            _versionLabel.labelTMP.rectTransform.sizeDelta =
                new Vector2(190f, 24f);
            _versionLabel.labelTMP.alignment = TextAlignmentOptions.Left;
            _versionLabel.labelTMP.fontSize = 16f;
            _versionLabel.labelTMP.color =
                new Color(0.72f, 0.72f, 0.72f, 0.9f);
            if (!assignmentsEnabled)
            {
                DisableNavigationButton(_assignmentsButton);
            }
            UpdateNavigationLabels();
        });

        page.AddElement(parent =>
        {
            _backButton = MenuAPI.CreateREPOButton(
                "Back",
                () =>
                {
                    ClearOpenPageTracking();
                    page.ClosePage(closePagesAddedOnTop: true);
                },
                parent,
                new Vector2(66f, 18f));
        });
        page.onEscapePressed += () =>
        {
            // MenuLib also sends Escape to inactive pages. Consume it in the
            // confirmation dialog without closing the Roles page underneath.
            if (_issuesDialog != null || _issuesDialogDismissedFrame == Time.frameCount) return false;
            if (RoleHudEditor.IsOpen) { RoleHudEditor.Instance!.Close(false); return false; }
            ClearOpenPageTracking();
            return true;
        };
        IsOpen = true;
        SwitchView(page, _activeView);
        page.OpenPage(openOnTop: false);
    }

    private static void DisableNavigationButton(REPOButton button)
    {
        button.onClick = null;
        Button? unityButton = button.GetComponent<Button>();
        if (unityButton != null)
        {
            unityButton.interactable = false;
        }
        button.menuButton.enabled = false;
        button.labelTMP.color = new Color(0.35f, 0.35f, 0.35f, 0.75f);
    }

    private static REPOButton CreateNavigationButton(
        string text,
        Action onClick,
        Transform parent,
        Vector2 position)
    {
        REPOButton button = MenuAPI.CreateREPOButton(
            text,
            onClick,
            parent,
            position);
        button.overrideButtonSize = new Vector2(190f, 32f);
        button.labelTMP.alignment = TextAlignmentOptions.Left;
        button.labelTMP.fontSize = 20f;
        return button;
    }

    private static void SwitchView(REPOPopupPage page, RoleMenuView view)
    {
        if (!ReferenceEquals(_openPage, page))
        {
            return;
        }
        if (view == RoleMenuView.Assignments && !_assignmentsEnabled)
        {
            return;
        }

        if (_roleRows.Count > 0)
            _viewScrollOffsets[_activeView] = RoleMenuScrollPosition.Capture(page.menuScrollBox);
        _restoreScrollOffset = _viewScrollOffsets.TryGetValue(view, out float savedOffset) ? savedOffset : 0f;
        if (view == RoleMenuView.Assignments && _activeView != view)
        {
            _selectedAssignmentKey = string.Empty;
            _selectLocalAssignmentOnRefresh = true;
        }
        if (_activeView != view)
        {
            _presetOverwriteSlot = -1;
            ClearPresetTransfer();
            _testTarget = string.Empty;
            _testChoosePartner = false;
        }
        _activeView = view;
        _utilityMessage = string.Empty;
        UpdateNavigationLabels();
        if (view == RoleMenuView.UpgradeDetails)
        { RefreshUpgradeDetails(page); return; }
        if (view == RoleMenuView.RoleTesting)
        { RefreshRoleTestingRows(page); return; }
        if (view is RoleMenuView.Settings or RoleMenuView.Presets)
        { RefreshRoleSettingsRows(page); return; }
        if (view == RoleMenuView.BaseUpgradeSettings)
        { RefreshBaseUpgradeSettingsRows(page); return; }
        if (view is RoleMenuView.History or RoleMenuView.Tools or RoleMenuView.Report)
        { RefreshUtilityRows(page); return; }
        if (view == RoleMenuView.Assignments)
        {
            IReadOnlyList<RoleSnapshot> assignments = RoleAssignmentSync.Read();
            RefreshAssignmentRows(
                page,
                assignments,
                BuildSignature(assignments));
            return;
        }
        if (view == RoleMenuView.Guide)
        {
            RefreshGuideRows(page);
            return;
        }
        RefreshBaseUpgradeRows(page);
    }

    private static void ResetListPosition(REPOPopupPage page)
    {
        if (ReferenceEquals(_openPage, page)) _restoreScrollOffset = 0f;
    }

    private static bool UseLanguageFont => _guideLanguage != RoleGuideLanguage.English;
    private static string Localized(string english, string? japanese = null) => RoleText.Get(english, _guideLanguage, japanese);

    private static void UpdateNavigationLabels()
    {
        void Button(REPOButton? button, string key, bool active)
        {
            if (button == null) return;
            button.labelTMP.text = (active ? "> " : "  ") + Localized(key);
            button.labelTMP.font = RoleGuideFont.ForLanguage(button.labelTMP.font, _guideLanguage);
            RoleTextLayout.Apply(button.labelTMP, _guideLanguage);
            button.labelTMP.enableAutoSizing = true;
            button.labelTMP.fontSizeMin = 12;
            button.labelTMP.fontSizeMax = 20;
        }
        Button(_assignmentsButton, "CURRENT ROLES", _activeView == RoleMenuView.Assignments);
        Button(_guideButton, "ROLE GUIDE", _activeView == RoleMenuView.Guide);
        Button(_settingsButton, "ROLE SETTINGS", _activeView is RoleMenuView.Settings or RoleMenuView.Presets);
        Button(_baseUpgradesButton, "BASE UPGRADES", _activeView is RoleMenuView.BaseUpgrades or RoleMenuView.BaseUpgradeSettings or RoleMenuView.UpgradeDetails);
        Button(_historyButton, "DRAW HISTORY", _activeView == RoleMenuView.History);
        Button(_toolsButton, "TOOLS", _activeView is RoleMenuView.Tools or RoleMenuView.Report or RoleMenuView.RoleTesting);
        Button(_backButton, "Back", false);
        if (_openPage != null)
        {
            _openPage.headerTMP.text = Localized(_activeView switch
            {
                RoleMenuView.Assignments => "Current Roles",
                RoleMenuView.Guide => "Role Guide",
                RoleMenuView.Settings => "Role Settings",
                RoleMenuView.Presets => "Role Presets",
                RoleMenuView.UpgradeDetails => "My Upgrade Details",
                RoleMenuView.BaseUpgradeSettings => "Base Upgrade Settings",
                RoleMenuView.History => "Draw History",
                RoleMenuView.Tools => "Tools",
                RoleMenuView.RoleTesting => "Change player roles",
                RoleMenuView.Report => "Bug Report",
                _ => "Base Upgrades"
            });
            _openPage.headerTMP.font = RoleGuideFont.ForLanguage(_openPage.headerTMP.font, _guideLanguage);
            RoleTextLayout.Apply(_openPage.headerTMP, _guideLanguage);
            _openPage.headerTMP.enableAutoSizing = true;
            _openPage.headerTMP.fontSizeMin = 18;
            _openPage.headerTMP.fontSizeMax = 32;
        }
    }

    private static void RefreshAssignmentRows(
        REPOPopupPage page,
        IReadOnlyList<RoleSnapshot> assignments,
        string signature)
    {
        List<RoleMenuEntry> entries = new();
        string localSteamId = PlayerIdentity.SteamId(SemiFunc.PlayerGetLocal());
        int localIndex = -1;
        if (!string.IsNullOrEmpty(localSteamId))
        {
            for (int index = 0; index < assignments.Count; index++)
            {
                if (!string.Equals(assignments[index].SteamId, localSteamId, StringComparison.Ordinal)) continue;
                localIndex = index;
                break;
            }
        }
        if (_selectLocalAssignmentOnRefresh && localIndex >= 0)
        {
            _selectedAssignmentKey = AssignmentKey(assignments[localIndex], localIndex + 1);
            _selectLocalAssignmentOnRefresh = false;
        }
        if (assignments.Count == 0)
        {
            foreach (string line in WrapGuideText(
                         MeasurementText(page),
                         Localized("No roles are currently assigned."),
                         ContentWidth(page),
                         _guideLanguage))
            {
                entries.Add(new RoleMenuEntry(
                    line,
                    GuideFontSize,
                    FontStyles.Normal,
                    GuideLineHeight,
                    wrap: false,
                    useLanguageFont: UseLanguageFont));
            }
        }
        else
        {
            bool selectedAssignmentFound = false;
            for (int rowIndex = 0; rowIndex < assignments.Count; rowIndex++)
            {
                // Move only the local row. Preserve other players' order and
                // original indices so fallback labels and command targets agree.
                int sourceIndex = localIndex < 0 ? rowIndex
                    : rowIndex == 0 ? localIndex
                    : rowIndex <= localIndex ? rowIndex - 1 : rowIndex;
                RoleSnapshot snapshot = assignments[sourceIndex];
                int fallbackIndex = sourceIndex + 1;
                string playerName = string.IsNullOrWhiteSpace(snapshot.PlayerName)
                    ? $"{Localized("Player")} {fallbackIndex}"
                    : snapshot.PlayerName.Trim();
                bool isLocal = sourceIndex == localIndex;
                string assignmentKey = AssignmentKey(snapshot, fallbackIndex);
                bool isSelected = string.Equals(
                    assignmentKey,
                    _selectedAssignmentKey,
                    StringComparison.Ordinal);
                selectedAssignmentFound |= isSelected;
                entries.Add(new RoleMenuEntry(
                    (isSelected ? "> " : "  ") +
                    (_config.SetRoleCommandEnabled.Value && snapshot.PlayerNumber > 0
                        ? $"[{snapshot.PlayerNumber}] " : string.Empty) +
                    (isLocal
                        ? $"{Localized("YOU")} - {RoleCatalog.AssignmentName(snapshot.Role, snapshot.EffectiveRole)}"
                        : $"{playerName} - {RoleCatalog.AssignmentName(snapshot.Role, snapshot.EffectiveRole)}"),
                    isLocal ? 24f : 21f,
                    isLocal ? FontStyles.Bold : FontStyles.Normal,
                    48f,
                    wrap: false,
                    onClick: () => ToggleAssignmentDescription(
                        page,
                        assignmentKey),
                    emblemRole: snapshot.Role == StageRole.Imitator
                        ? snapshot.EffectiveRole : snapshot.Role));

                if (isSelected)
                {
                    string description = RoleGuidePresentation.Describe(
                        snapshot.Role,
                        _guideLanguage,
                        details: false,
                        configuredDetails: null,
                        secretRevealed: true);
                    TMP_Text measurementText = MeasurementText(page);
                    foreach (string line in WrapGuideText(
                                 measurementText,
                                 description,
                                 ContentWidth(page),
                                 _guideLanguage))
                    {
                        entries.Add(new RoleMenuEntry(
                            line,
                            GuideFontSize,
                            FontStyles.Normal,
                            GuideLineHeight,
                            wrap: false,
                            useLanguageFont:
                                UseLanguageFont));
                    }
                    entries.Add(new RoleMenuEntry(
                        string.Empty,
                        GuideFontSize,
                        FontStyles.Normal,
                        GuideRoleSpacing,
                        wrap: false));
                }
            }
            if (!selectedAssignmentFound)
            {
                _selectedAssignmentKey = string.Empty;
            }
        }
        ApplyEntries(page, entries);
        UpdateNavigationLabels();
        _openSignature = signature;
    }

    private static void ToggleAssignmentDescription(
        REPOPopupPage page,
        string assignmentKey)
    {
        if (!ReferenceEquals(_openPage, page) ||
            _activeView != RoleMenuView.Assignments)
        {
            return;
        }

        _selectLocalAssignmentOnRefresh = false;
        _selectedAssignmentKey = string.Equals(
            _selectedAssignmentKey,
            assignmentKey,
            StringComparison.Ordinal)
                ? string.Empty
                : assignmentKey;
        IReadOnlyList<RoleSnapshot> assignments = RoleAssignmentSync.Read();
        RefreshAssignmentRows(
            page,
            assignments,
            BuildSignature(assignments));
    }

    private static string AssignmentKey(
        RoleSnapshot snapshot,
        int fallbackIndex) =>
        !string.IsNullOrEmpty(snapshot.SteamId)
            ? $"steam:{snapshot.SteamId}"
            : $"fallback:{fallbackIndex}:{snapshot.PlayerName}:{(int)snapshot.Role}";

    private static void RefreshGuideRows(REPOPopupPage page)
    {
        float contentWidth = ContentWidth(page);
        IReadOnlyDictionary<StageRole, string> descriptions =
            RoleGuideSync.Read(_config, _guideLanguage);
        TMP_Text measurementText = MeasurementText(page);
        List<StageRole> visibleRoles = new();
        foreach (StageRole role in RoleCatalog.AllRoles)
        {
            if (MatchesRoleFilter(role)) visibleRoles.Add(role);
        }

        List<RoleMenuEntry> entries = new(visibleRoles.Count * 4);
        string mode = Localized(_guideEligibility ? "Draw eligibility" : _guideDetails ? "Details" : "Overview");
        if (AddListOptions(page, entries, mode))
        {
            entries.Add(new RoleMenuEntry((!_guideEligibility && !_guideDetails ? "> " : "  ") + Localized("Overview", "概要"),
                20f, FontStyles.Bold, 36f, false, UseLanguageFont,
                () => SwitchGuideMode(page, false), isControl: true));
            entries.Add(new RoleMenuEntry((!_guideEligibility && _guideDetails ? "> " : "  ") + Localized("Details", "詳細"),
                20f, FontStyles.Bold, 36f, false, UseLanguageFont,
                () => SwitchGuideMode(page, true), isControl: true));
            entries.Add(new RoleMenuEntry((_guideEligibility ? "> " : "  ") + Localized("Draw eligibility"),
                20f, FontStyles.Bold, 36f, false, UseLanguageFont,
                () => OpenDrawEligibility(page), isControl: true));
            AddRoleFilters(page, entries);
        }
        if (_guideEligibility)
        {
            AddDrawEligibilityRows(page, entries);
            ApplyEntries(page, entries);
            _openSignature = BuildGuideSignature();
            return;
        }
        if (visibleRoles.Count == 0) entries.Add(new RoleMenuEntry(Localized("No matching roles."), 18, FontStyles.Normal, 40, false, UseLanguageFont));
        for (int roleIndex = 0; roleIndex < visibleRoles.Count; roleIndex++)
        {
            StageRole role = visibleRoles[roleIndex];
            bool secretAssigned = RoleCatalog.IsSecretRole(role) && IsRoleAssigned(role);
            descriptions.TryGetValue(role, out string? configuredDetails);
            descriptions.TryGetValue(StageRole.Influenza, out string? influenzaDetails);
            string description = RoleGuidePresentation.Describe(role, _guideLanguage, _guideDetails,
                configuredDetails, secretAssigned, influenzaDetails);
            entries.Add(new RoleMenuEntry(
                secretAssigned
                    ? RoleCatalog.AssignmentName(role)
                    : RoleCatalog.DisplayName(role),
                20f,
                FontStyles.Bold,
                64f,
                wrap: false,
                emblemRole: role,
                unrevealedEmblem: RoleCatalog.IsSecretRole(role) && !secretAssigned));
            foreach (string line in WrapGuideText(
                         measurementText,
                         description,
                         contentWidth,
                         _guideLanguage))
            {
                entries.Add(new RoleMenuEntry(
                    line,
                    GuideFontSize,
                    FontStyles.Normal,
                    GuideLineHeight,
                    wrap: false,
                    useLanguageFont:
                        UseLanguageFont));
            }
            if (roleIndex + 1 < visibleRoles.Count)
            {
                entries.Add(new RoleMenuEntry(
                    string.Empty,
                    GuideFontSize,
                    FontStyles.Normal,
                    GuideRoleSpacing,
                    wrap: false));
            }
        }
        ApplyEntries(page, entries);
        _openSignature = BuildGuideSignature();
    }

    private static void SwitchGuideMode(REPOPopupPage page, bool details)
    {
        if (!ReferenceEquals(_openPage, page) || _activeView != RoleMenuView.Guide || (!_guideEligibility && _guideDetails == details)) return;
        _guideEligibility = false;
        _guideDetails = details;
        RefreshGuideRows(page);
    }

    private static string BuildGuideSignature()
    {
        string payload = RoleGuideSync.CurrentSignature(_config);
        string visibility = RoleGuideSync.VisibilitySignature(_config);
        int revealed = (IsRoleAssigned(StageRole.Superbot) ? 1 : 0) |
                       (IsRoleAssigned(StageRole.Disaster) ? 2 : 0);
        if (_guideSignaturePayload != payload || _guideSignatureRevealed != revealed ||
            _guideVisibilitySignature != visibility)
        {
            _guideSignaturePayload = payload;
            _guideVisibilitySignature = visibility;
            _guideSignatureRevealed = revealed;
            _guideSignature = payload + "|enabled:" + visibility +
                "|secrets:" + revealed;
        }
        return _guideSignature + RoleFilterSignature + "|details:" + _guideDetails + "|eligibility:" + _guideEligibility +
            (_guideEligibility ? RoleDrawEligibilitySync.Signature + "|self:" + PlayerIdentity.SteamId(SemiFunc.PlayerGetLocal()) : string.Empty);
    }

    private static bool IsRoleAssigned(StageRole role)
    {
        foreach (RoleSnapshot snapshot in RoleAssignmentSync.Read())
        {
            if (snapshot.Role == role)
            {
                return true;
            }
        }
        return false;
    }

    private static string UtilitySignature() => _activeView switch
    {
        RoleMenuView.History => (BaseUpgradeHistory.IsDisplayPreview ? "preview:" : "") + (BaseUpgradeHistory.DisplayPayload ?? "unavailable"),
        RoleMenuView.Tools => (RoleSyncStatus.Instance?.Describe(_guideLanguage) ?? "") + "|testing:" + TestRoles.Visible,
        _ => StageRolesPlugin.Instance.BugReport.LatestPath + _utilityMessage
    };

    private static void RefreshUtilityRows(REPOPopupPage page)
    {
        List<RoleMenuEntry> entries = new();
        void Text(string text, bool separatorBefore = false)
        {
            foreach (string paragraph in text.Replace("\r", "").Split('\n'))
            {
                if (paragraph.Length == 0)
                { entries.Add(new RoleMenuEntry("", 18, FontStyles.Normal, 10, false)); continue; }
                foreach (string line in WrapGuideText(MeasurementText(page), paragraph, ContentWidth(page), _guideLanguage))
                {
                    entries.Add(new RoleMenuEntry(line, GuideFontSize, FontStyles.Normal, GuideLineHeight, false, UseLanguageFont,
                        separatorBefore: separatorBefore));
                    separatorBefore = false;
                }
            }
        }
        void Button(string label, Action action)
        {
            RoleMenuView view = _activeView;
            entries.Add(new RoleMenuEntry("> " + label, 18, FontStyles.Bold, 40, false, UseLanguageFont, () =>
            {
                if (_openPage != page || _activeView != view) return;
                try { action(); }
                catch (Exception exception)
                {
                    _utilityMessage = Localized("Operation failed. Check the RoleShuffle log.", "操作に失敗しました。RoleShuffleのログを確認してください。");
                    StageRolesPlugin.ModLogger.LogError(exception);
                }
                if (_openPage == page && _activeView == view && !RoleHudEditor.IsOpen && _issuesDialog == null) RefreshUtilityRows(page);
            }));
        }

        if (_activeView == RoleMenuView.History)
        {
            if (BaseUpgradeHistory.IsDisplayPreview)
                Text(Localized("TEST PREVIEW — sample draw history (local only).", "テスト表示 — サンプルの抽選履歴（自分にだけ表示）。"));
            else Text(Localized("This run's latest 50 draws, newest first. Values are shared levels.", "このセーブの直近50回を新しい順に表示。数値は共有レベルです。"));
            if (BaseUpgradeHistory.DisplayPayload == null)
                Text(Localized("History has not been received. Older hosts do not provide it.", "履歴を受信していません。旧バージョンのホストは履歴を配信しません。"));
            else if (!DrawHistoryStore.TryParse(BaseUpgradeHistory.DisplayPayload, out _))
                Text(Localized("History data is invalid or unsupported. Request a refresh from TOOLS.", "履歴データが不正、または未対応です。TOOLSから表示データを再取得してください。"));
            else if (BaseUpgradeHistory.ReadForDisplay().Count == 0)
                Text(Localized("No recorded draws in this run. Draws before this update cannot be recovered.", "このセーブに抽選履歴はありません。更新前の抽選結果は復元できません。"));
            foreach (UpgradeDrawRecord record in BaseUpgradeHistory.ReadForDisplay())
            { Text("\n" + BaseUpgradeHistory.Describe(record, _guideLanguage), separatorBefore: true); }
        }
        else if (_activeView == RoleMenuView.Tools)
        {
            if (TestRoles.Visible) Button(Localized("Change player roles"), () => SwitchView(page, RoleMenuView.RoleTesting));
            Text(Localized("SYNC STATUS", "同期状態") + "\n" + (RoleSyncStatus.Instance?.Describe(_guideLanguage) ?? ""));
            Text(Localized("Display-data sync status.", "表示データの同期状態です。"));
            Button(Localized("REFRESH DISPLAY DATA", "表示データを再取得"), () => RoleSyncStatus.Instance?.RequestRefresh());
            Button(Localized("HUD EDITOR", "HUD編集モード"), () => RoleHudEditor.Open(_config, page, _roleRows[0].DefaultFont, _guideLanguage));
            Text(Localized("Adjust HUD position and size.", "HUDの位置とサイズを調整します。"));
            Button(Localized("REPORT A PROBLEM", "不具合レポート"), () => SwitchView(page, RoleMenuView.Report));
        }
        else
        {
            Text(Localized("Copy or open to create a report. Personal data is partly masked. Review before sharing; no automatic upload.", "コピー・開く操作でレポートを作成。個人情報は一部マスクされます。共有前に確認してください。自動送信はしません。"));
            Button(Localized("COPY REPORT", "レポートをコピー"), () =>
            {
                StageRolesPlugin.Instance.CreateBugReport();
                GUIUtility.systemCopyBuffer = StageRolesPlugin.Instance.BugReport.LatestText;
                _utilityMessage = Localized("Copied to clipboard.", "クリップボードにコピーしました。");
            });
            Button(Localized("OPEN SAVED REPORT", "保存したレポートを開く"), () =>
            {
                StageRolesPlugin.Instance.CreateBugReport();
                Application.OpenURL(new Uri(StageRolesPlugin.Instance.BugReport.LatestPath).AbsoluteUri);
                _utilityMessage = Localized("Saved to BepInEx/RoleShuffleReports. Add steps before sharing.", "BepInEx/RoleShuffleReportsに保存。共有前に再現手順を追記してください。");
            });
            Button(Localized("OPEN GITHUB ISSUES", "GitHub Issuesを開く"), () => ConfirmOpenIssues(page));
        }
        if (_utilityMessage.Length > 0)
            entries.Insert(0, new RoleMenuEntry(_utilityMessage, 18, FontStyles.Normal, 80, true, UseLanguageFont));
        ApplyEntries(page, entries);
        _openSignature = UtilitySignature();
    }

    private static void ConfirmOpenIssues(REPOPopupPage page)
    {
        if (_issuesDialog != null) return;
        bool decided = false;
        void Decide(bool open)
        {
            if (decided) return;
            decided = true;
            _issuesDialogDismissedFrame = Time.frameCount;
            if (!open || _openPage != page) return;
            try { Application.OpenURL(RoleBugReport.IssuesUrl); }
            catch (Exception exception)
            {
                _utilityMessage = Localized("Operation failed. Check the RoleShuffle log.", "操作に失敗しました。RoleShuffleのログを確認してください。");
                StageRolesPlugin.ModLogger.LogError(exception);
            }
        }
        MenuAPI.OpenPopup(Localized("OPEN EXTERNAL SITE", "外部サイトを開く"), new Color(1f, 0.65f, 0f),
            Localized("Open GitHub Issues in your browser? Nothing is sent automatically.", "ブラウザーでGitHub Issuesを開きます。自動送信はしません。") + "\n\n" + RoleBugReport.IssuesUrl,
            () => Decide(true), () => Decide(false));
        // OpenPopup creates the stock two-option dialog synchronously; its
        // singleton is only assigned in Start, so read the newly current page.
        _issuesDialog = AccessTools.Field(typeof(MenuManager), "currentMenuPage").GetValue(MenuManager.instance) as MenuPage;
        if (_issuesDialog == null) return;
        var dialog = _issuesDialog.GetComponent<MenuPageTwoOptions>();
        if (dialog == null) { _issuesDialog = null; return; }
        foreach (TextMeshProUGUI label in _issuesDialog.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            label.font = RoleGuideFont.ForLanguage(label.font, _guideLanguage) ?? label.font;
            RoleTextLayout.Apply(label, _guideLanguage);
        }
        dialog.option1Button.buttonTextString = Localized("OPEN IN BROWSER", "ブラウザーで開く");
        dialog.option2Button.buttonTextString = Localized("CANCEL", "取消");
        dialog.bodyTextMesh.textWrappingMode = TextWrappingModes.Normal;
        dialog.bodyTextMesh.enableAutoSizing = true;
        dialog.bodyTextMesh.fontSizeMin = 12;
        dialog.bodyTextMesh.fontSizeMax = 18;
    }

    private static string DisplayUpgradeName(string name) => name switch
    {
        "ExtraJump" => "Extra Jump",
        "TumbleClimb" => "Tumble Climb",
        "TumbleWings" => "Tumble Wings",
        "CrouchRest" => "Crouch Rest",
        "MapPlayerCount" => "Map Player Count",
        "DeathHeadBattery" => "Death Head Battery",
        _ => name
    };

    private static string SignedValue(int value) =>
        value > 0 ? $"+{value}" : value.ToString(CultureInfo.InvariantCulture);

    private static TMP_Text MeasurementText(REPOPopupPage page)
    {
        if (_roleRows.Count == 0)
        {
            _roleRows.Add(CreateRoleRow(page));
        }
        return _roleRows[0].Label.labelTMP;
    }

    private static IReadOnlyList<string> WrapGuideText(
        TMP_Text measurementText,
        string text,
        float contentWidth,
        RoleGuideLanguage language)
    {
        List<string> lines = new();
        IReadOnlyList<string> tokens = WrapTokens(text);
        if (tokens.Count == 0)
        {
            return lines;
        }

        float previousFontSize = measurementText.fontSize;
        FontStyles previousFontStyle = measurementText.fontStyle;
        TextWrappingModes previousWrapping = measurementText.textWrappingMode;
        bool previousAutoSizing = measurementText.enableAutoSizing;
        TMP_FontAsset previousFont = measurementText.font;
        bool previousShaping = measurementText.useTextShaper;
        bool previousRtl = measurementText.isRightToLeftText;
        try
        {
            RoleTextLayout.Apply(measurementText, language);
            float wrapWidth = contentWidth;
            if (language != RoleGuideLanguage.English)
            {
                TMP_FontAsset primaryFont = _roleRows.Count > 0
                    ? _roleRows[0].DefaultFont
                    : previousFont;
                TMP_FontAsset? mixedFont = RoleGuideFont.ForLanguage(primaryFont, language);
                if (mixedFont != null)
                {
                    measurementText.font = mixedFont;
                }
                wrapWidth *= LanguageWrapWidthMultiplier;
            }
            measurementText.fontSize = GuideFontSize;
            measurementText.fontStyle = FontStyles.Normal;
            measurementText.textWrappingMode = TextWrappingModes.NoWrap;
            measurementText.enableAutoSizing = false;
            StringBuilder line = new();
            foreach (string token in tokens)
            {
                if (token == "\n")
                {
                    if (line.Length > 0)
                    {
                        lines.Add(line.ToString().TrimEnd());
                        line.Clear();
                    }
                    continue;
                }
                if (line.Length == 0 && string.IsNullOrWhiteSpace(token))
                {
                    continue;
                }
                string candidate = line + token;
                if (line.Length == 0 ||
                    measurementText.GetPreferredValues(candidate).x <= wrapWidth)
                {
                    line.Clear();
                    line.Append(candidate);
                    continue;
                }

                lines.Add(line.ToString().TrimEnd());
                line.Clear();
                if (!string.IsNullOrWhiteSpace(token))
                {
                    line.Append(token);
                }
            }
            if (line.Length > 0)
            {
                lines.Add(line.ToString().TrimEnd());
            }
        }
        finally
        {
            measurementText.fontSize = previousFontSize;
            measurementText.fontStyle = previousFontStyle;
            measurementText.textWrappingMode = previousWrapping;
            measurementText.enableAutoSizing = previousAutoSizing;
            measurementText.font = previousFont;
            measurementText.useTextShaper = previousShaping;
            measurementText.isRightToLeftText = previousRtl;
        }
        return lines;
    }

    private static IReadOnlyList<string> WrapTokens(string text) => RoleTextLayout.Tokens(text);

    private static void ApplyEntries(
        REPOPopupPage page,
        IReadOnlyList<RoleMenuEntry> entries)
    {
        // Building/resizing rows can update MenuLib's layout repeatedly. Capture
        // the visible offset before that work and restore against the final size.
        float scrollOffset = _restoreScrollOffset ?? RoleMenuScrollPosition.Capture(page.menuScrollBox);
        _restoreScrollOffset = null;
        while (_roleRows.Count < entries.Count)
        {
            _roleRows.Add(CreateRoleRow(page));
        }

        float contentWidth = ContentWidth(page);
        for (int index = 0; index < _roleRows.Count; index++)
        {
            RoleMenuRow row = _roleRows[index];
            bool visible = index < entries.Count;
            row.Element.visibility = visible;
            if (!visible)
            {
                row.Emblem.gameObject.SetActive(false);
                row.Separator.gameObject.SetActive(false);
                row.Stepper?.Hide();
                continue;
            }

            RoleMenuEntry entry = entries[index];
            bool clickable = entry.OnClick != null;
            bool control = clickable || entry.IsControl;
            // A divider belongs to an item or feature, never to every wrapped
            // body line. Keep it inside the existing padding so wheel distance
            // and row heights are unaffected on all Roles pages.
            // Presets place dividers at section starts, including custom-slot headings.
            bool separate = entry.SeparatorBefore || (_activeView != RoleMenuView.Presets &&
                (control || entry.EmblemRole.HasValue || entry.Adjustment != null));
            // Adjacent buttons form one group unless an explicit divider starts a new one.
            bool consecutiveButtons = index > 0 && (control || entry.Adjustment != null) &&
                (entries[index - 1].OnClick != null || entries[index - 1].IsControl || entries[index - 1].Adjustment != null);
            row.Separator.gameObject.SetActive(_activeView != RoleMenuView.Guide && index > 0 && separate &&
                (entry.SeparatorBefore || !consecutiveButtons));
            row.Separator.rectTransform.sizeDelta = new Vector2(contentWidth, 1f);
            row.Separator.rectTransform.anchoredPosition = new Vector2(0f, entry.Height + 2f);
            row.Label.rectTransform.gameObject.SetActive(true);
            row.Button.labelTMP.gameObject.SetActive(false);
            TMP_Text labelText = row.Label.labelTMP;
            labelText.richText = false;
            labelText.text = entry.Text;
            RoleTextLayout.Apply(labelText, _guideLanguage);
            labelText.alignment = _guideLanguage == RoleGuideLanguage.Arabic
                ? (entry.Wrap ? TextAlignmentOptions.TopRight : TextAlignmentOptions.Right)
                : (entry.Wrap ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left);
            labelText.fontSize = entry.FontSize;
            labelText.fontStyle = entry.FontStyle;
            labelText.textWrappingMode = entry.Wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            labelText.enableAutoSizing = control || _activeView == RoleMenuView.BaseUpgrades;
            labelText.fontSizeMin = 12f;
            labelText.fontSizeMax = entry.FontSize;
            labelText.overflowMode = TextOverflowModes.Overflow;
            labelText.font = (UseLanguageFont || entry.UseLanguageFont)
                ? RoleGuideFont.ForLanguage(row.DefaultFont, _guideLanguage)
                : row.DefaultFont;
            row.Button.onClick = entry.OnClick;
            row.Button.menuButton.enabled = clickable;
            row.Visual.Configure(control, clickable, entry.IsOff);
            labelText.raycastTarget = false;
            Sprite? emblem = entry.EmblemRole.HasValue
                ? RoleEmblems.Get(entry.EmblemRole.Value, entry.UnrevealedEmblem, entry.EmblemGrayedOut) : null;
            row.Emblem.sprite = emblem;
            row.Emblem.gameObject.SetActive(emblem != null);
            float emblemSize = Mathf.Min(56f, entry.Height - 8f);
            float padding = control ? 12f : 0f;
            float textInset = padding + (emblem != null ? emblemSize + 10f : 0f);
            row.Emblem.rectTransform.sizeDelta = new Vector2(emblemSize, emblemSize);
            row.Emblem.rectTransform.anchoredPosition =
                new Vector2(padding, (entry.Height - emblemSize) * 0.5f);
            Vector2 size = new(contentWidth, entry.Height);
            row.Button.overrideButtonSize = size;
            row.Button.rectTransform.sizeDelta = size;
            row.Label.rectTransform.anchoredPosition = new Vector2(textInset, 0f);
            float reservedWidth = entry.Adjustment != null ? RoleMenuStepper.ReservedWidth(entry.Adjustment) : 0f;
            Vector2 textSize = new(contentWidth - textInset - padding - reservedWidth, entry.Height);
            row.Label.rectTransform.sizeDelta = textSize;
            labelText.rectTransform.sizeDelta = textSize;
            if (emblem != null || entry.Adjustment != null || _activeView == RoleMenuView.BaseUpgrades)
                labelText.overflowMode = TextOverflowModes.Ellipsis;
            float focusHeight = control ? entry.Height : Mathf.Max(12f, entry.Height * 0.5f);
            row.FocusRect.sizeDelta = new Vector2(contentWidth, focusHeight);
            row.FocusRect.anchoredPosition = new Vector2(
                0f,
                (entry.Height - focusHeight) * 0.5f);
            if (entry.Adjustment != null)
            {
                row.Stepper ??= new RoleMenuStepper(row.Button.rectTransform, page.menuScrollBox.scroller, row.DefaultFont);
                row.Stepper.Configure(entry.Adjustment, contentWidth, entry.Height);
            }
            else row.Stepper?.Hide();
        }
        page.scrollView.UpdateElements();
        RoleMenuScrollPosition.Restore(page.menuScrollBox, scrollOffset);
    }

    private static float ContentWidth(REPOPopupPage page)
    {
        float maskWidth = page.maskRectTransform != null
            ? page.maskRectTransform.rect.width
            : MaximumContentWidth;
        return Mathf.Clamp(
            maskWidth - 20f,
            MinimumContentWidth,
            MaximumContentWidth);
    }

    private static RoleMenuRow CreateRoleRow(REPOPopupPage page)
    {
        REPOButton? createdButton = null;
        REPOLabel? createdLabel = null;
        float topPadding = _roleRows.Count == 0 ? 20f : RowPadding;
        page.AddElementToScrollView(
            parent =>
            {
                createdButton = MenuAPI.CreateREPOButton(
                    string.Empty,
                    () => { },
                    parent,
                    Vector2.zero);
                createdLabel = MenuAPI.CreateREPOLabel(
                    string.Empty,
                    createdButton.rectTransform,
                    Vector2.zero);
                return createdButton.rectTransform;
            },
            topPadding: topPadding,
            bottomPadding: RowPadding);

        if (createdButton == null || createdLabel == null)
        {
            throw new InvalidOperationException("Failed to create a role menu row.");
        }
        REPOScrollViewElement element =
            createdButton.rectTransform.GetComponent<REPOScrollViewElement>();
        createdButton.menuButton.enabled = false;
        createdButton.labelTMP.gameObject.SetActive(false);
        createdButton.labelTMP.raycastTarget = false;
        createdButton.labelTMP.alignment = TextAlignmentOptions.Left;
        GameObject focusObject = new(
            "Role Focus Target",
            typeof(RectTransform),
            typeof(MenuSelectableElement));
        RectTransform focusRect = (RectTransform)focusObject.transform;
        focusRect.SetParent(createdButton.rectTransform, false);
        createdButton.menuButton.rectTransformSelection = focusRect;
        focusRect.anchorMin = Vector2.zero;
        focusRect.anchorMax = Vector2.zero;
        focusRect.pivot = Vector2.zero;
        createdLabel.labelTMP.raycastTarget = false;
        createdLabel.rectTransform.anchorMin = Vector2.zero;
        createdLabel.rectTransform.anchorMax = Vector2.zero;
        createdLabel.rectTransform.pivot = Vector2.zero;
        createdLabel.rectTransform.anchoredPosition = Vector2.zero;
        createdLabel.labelTMP.rectTransform.anchorMin = Vector2.zero;
        createdLabel.labelTMP.rectTransform.anchorMax = Vector2.zero;
        createdLabel.labelTMP.rectTransform.pivot = Vector2.zero;
        createdLabel.labelTMP.rectTransform.anchoredPosition = Vector2.zero;
        GameObject emblemObject = new("Role Emblem", typeof(RectTransform), typeof(Image));
        emblemObject.transform.SetParent(createdButton.rectTransform, false);
        Image emblem = emblemObject.GetComponent<Image>();
        emblem.raycastTarget = false;
        emblem.preserveAspect = true;
        emblem.color = Color.white;
        emblem.rectTransform.anchorMin = Vector2.zero;
        emblem.rectTransform.anchorMax = Vector2.zero;
        emblem.rectTransform.pivot = Vector2.zero;
        emblemObject.SetActive(false);
        GameObject separatorObject = new("Section Divider", typeof(RectTransform), typeof(Image));
        separatorObject.transform.SetParent(createdButton.rectTransform, false);
        Image separator = separatorObject.GetComponent<Image>();
        separator.raycastTarget = false;
        separator.color = new Color(0.65f, 0.4f, 0.16f, 0.6f);
        separator.rectTransform.anchorMin = separator.rectTransform.anchorMax = separator.rectTransform.pivot = Vector2.zero;
        separatorObject.SetActive(false);
        RoleMenuButtonVisual visual = createdButton.gameObject.AddComponent<RoleMenuButtonVisual>();
        visual.Initialize(createdButton, createdLabel.labelTMP);
        return new RoleMenuRow(
            createdButton,
            createdLabel,
            element,
            focusRect,
            emblem,
            separator,
            visual);
    }

    private static string BuildSignature(IReadOnlyList<RoleSnapshot> assignments)
    {
        bool testingEnabled = _config.SetRoleCommandEnabled.Value;
        string guidePayload = RoleGuideSync.CurrentSignature(_config);
        string localSteamId = PlayerIdentity.SteamId(SemiFunc.PlayerGetLocal());
        if (ReferenceEquals(_signatureAssignments, assignments) &&
            _signatureTestingEnabled == testingEnabled &&
            _signatureGuidePayload == guidePayload &&
            _signatureLocalSteamId == localSteamId &&
            _signatureGuideLanguage == _guideLanguage)
        {
            return _assignmentsSignature;
        }
        StringBuilder builder = new();
        builder.Append(localSteamId).Append('|');
        builder.Append(testingEnabled ? "numbers:on|" : "numbers:off|");
        builder.Append((int)_guideLanguage).Append('|').Append(guidePayload).Append('|');
        foreach (RoleSnapshot assignment in assignments)
        {
            builder.Append(assignment.SteamId)
                .Append('\u001f')
                .Append(assignment.PlayerName)
                .Append('\u001f')
                .Append((int)assignment.Role)
                .Append('\u001f')
                .Append((int)assignment.EffectiveRole)
                .Append('\u001f')
                .Append(assignment.PlayerNumber)
                .Append('\u001e');
        }
        _signatureAssignments = assignments;
        _signatureTestingEnabled = testingEnabled;
        _signatureGuidePayload = guidePayload;
        _signatureLocalSteamId = localSteamId;
        _signatureGuideLanguage = _guideLanguage;
        _assignmentsSignature = builder.ToString();
        return _assignmentsSignature;
    }

    private static void ClearOpenPageTracking()
    {
        _testTarget = string.Empty;
        _testChoosePartner = false;
        _presetOverwriteSlot = -1;
        RoleHudEditor.Instance?.Close(false);
        if (_issuesDialog != null) _issuesDialog.PageStateSet(MenuPage.PageState.Closing);
        _issuesDialog = null;
        _guideSignaturePayload = null;
        _guideSignature = string.Empty;
        _signatureAssignments = null;
        _assignmentsSignature = string.Empty;
        _signatureGuidePayload = string.Empty;
        _signatureLocalSteamId = string.Empty;
        IsOpen = false;
        _openPage = null;
        _assignmentsButton = null;
        _guideButton = null;
        _settingsButton = null;
        _baseUpgradesButton = null;
        _historyButton = null;
        _toolsButton = null;
        _backButton = null;
        _versionLabel = null;
        _roleRows.Clear();
        _viewScrollOffsets.Clear();
        _restoreScrollOffset = null;
        _guideOptionsExpanded = _settingsOptionsExpanded = false;
        _openSignature = string.Empty;
        _selectedAssignmentKey = string.Empty;
        _activeView = RoleMenuView.Assignments;
        _selectLocalAssignmentOnRefresh = false;
        _guideLanguage = RoleGuideLanguage.English;
        _guideDetails = false;
        _guideEligibility = false;
        _assignmentsEnabled = true;
    }

    internal static bool TryGetScrollSettings(
        MenuScrollBox scrollBox,
        out float lineHeight)
    {
        lineHeight = GuideLineHeight + RowPadding * 2f + RowSpacing;
        if (!IsOpen ||
            _openPage == null ||
            !ReferenceEquals(_openPage.menuScrollBox, scrollBox))
        {
            return false;
        }

        return true;
    }

    private readonly struct RoleMenuEntry(
        string text,
        float fontSize,
        FontStyles fontStyle,
        float height,
        bool wrap,
        bool useLanguageFont = false,
        Action? onClick = null,
        StageRole? emblemRole = null,
        bool unrevealedEmblem = false,
        bool isControl = false,
        bool emblemGrayedOut = false,
        RoleMenuAdjustment? adjustment = null,
        bool isOff = false,
        bool separatorBefore = false)
    {
        internal string Text { get; } = text;
        internal float FontSize { get; } = fontSize;
        internal FontStyles FontStyle { get; } = fontStyle;
        internal float Height { get; } = height;
        internal bool Wrap { get; } = wrap;
        internal bool UseLanguageFont { get; } = useLanguageFont;
        internal Action? OnClick { get; } = onClick;
        internal StageRole? EmblemRole { get; } = emblemRole;
        internal bool UnrevealedEmblem { get; } = unrevealedEmblem;
        internal bool IsControl { get; } = isControl;
        internal bool EmblemGrayedOut { get; } = emblemGrayedOut;
        internal RoleMenuAdjustment? Adjustment { get; } = adjustment;
        internal bool IsOff { get; } = isOff;
        internal bool SeparatorBefore { get; } = separatorBefore;
    }

    private sealed class RoleMenuRow(
        REPOButton button,
        REPOLabel label,
        REPOScrollViewElement element,
        RectTransform focusRect,
        Image emblem,
        Image separator,
        RoleMenuButtonVisual visual)
    {
        internal REPOButton Button { get; } = button;
        internal REPOLabel Label { get; } = label;
        internal REPOScrollViewElement Element { get; } = element;
        internal RectTransform FocusRect { get; } = focusRect;
        internal Image Emblem { get; } = emblem;
        internal Image Separator { get; } = separator;
        internal RoleMenuButtonVisual Visual { get; } = visual;
        internal RoleMenuStepper? Stepper { get; set; }
        internal TMP_FontAsset DefaultFont { get; } = label.labelTMP.font;
    }

    private enum RoleMenuView
    {
        Assignments,
        Guide,
        BaseUpgrades,
        UpgradeDetails,
        History,
        Tools,
        Report,
        Settings,
        Presets,
        BaseUpgradeSettings,
        RoleTesting
    }
}
