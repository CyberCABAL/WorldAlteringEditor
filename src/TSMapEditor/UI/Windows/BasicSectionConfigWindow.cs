using MapEditorLibrary;
using MapEditorLibrary.Models;
using Rampastring.XNAUI;
using Rampastring.XNAUI.XNAControls;
using System;
using System.Collections.Generic;
using System.Globalization;
using TSMapEditor.UI.Controls;

namespace TSMapEditor.UI.Windows;

/// <summary>
/// A window that allows the user to configure basic properties of the map.
/// </summary>
public class BasicSectionConfigWindow : INItializableWindow
{
    public BasicSectionConfigWindow(WindowManager windowManager, Map map) : base(windowManager)
    {
        this.map = map;
    }

    /// <summary>
    /// A check box for a key that the map might not have.
    /// </summary>
    /// <param name="GameDefault">What the game uses if the map doesn't have the key.</param>
    private sealed record OptionalFlag(XNACheckBox CheckBox, bool GameDefault, Func<bool?> GetValue, Action<bool?> SetValue);

    /// <summary>
    /// A selector for a theme or movie. The tag of the selector is the name that is written to the map.
    /// </summary>
    private sealed record NameSelector(EditorPopUpSelector Selector, Func<string> GetValue, Action<string> SetValue, Func<string, string> GetText);

    private readonly Map map;

    private readonly List<OptionalFlag> optionalFlags = [];
    private readonly List<NameSelector> nameSelectors = [];

    /// <summary>
    /// The selector that a theme or movie is being selected for.
    /// </summary>
    private NameSelector activeSelector;

    private EditorTextBox tbName;
    private EditorTextBox tbAuthor;
    private EditorNumberTextBox tbCarryOverMoney;
    private EditorNumberTextBox tbCarryOverCap;
    private EditorNumberTextBox tbPercent;
    private EditorNumberTextBox tbInitialTime;
    private EditorNumberTextBox tbHomeCell;
    private EditorTextBox tbNextScenario;
    private EditorTextBox tbAltNextScenario;
    private XNACheckBox chkEndOfGame;
    private XNACheckBox chkOneTimeOnly;
    private XNACheckBox chkSkipScore;
    private XNACheckBox chkSkipMapSelect;
    private XNACheckBox chkIgnoreGlobalAITriggers;
    private XNACheckBox chkOfficial;
    private XNACheckBox chkTruckCrate;
    private XNACheckBox chkTrainCrate;
    private XNACheckBox chkMultiplayerOnly;
    private XNACheckBox chkGrowingTiberium;
    private XNACheckBox chkGrowingVeins;
    private XNACheckBox chkGrowingIce;
    private XNACheckBox chkTiberiumDeathToVisceroid;
    private XNACheckBox chkFreeRadar;
    private XNACheckBox chkRequiredAddOn;

    private SelectThemeWindow selectThemeWindow;
    private SelectMovieWindow selectMovieWindow;

    public override void Initialize()
    {
        Name = nameof(BasicSectionConfigWindow);
        base.Initialize();

        tbName = FindChild<EditorTextBox>(nameof(tbName));
        tbAuthor = FindChild<EditorTextBox>(nameof(tbAuthor));
        tbCarryOverMoney = FindChild<EditorNumberTextBox>(nameof(tbCarryOverMoney));
        tbCarryOverCap = FindChild<EditorNumberTextBox>(nameof(tbCarryOverCap));
        tbPercent = FindChild<EditorNumberTextBox>(nameof(tbPercent));
        tbInitialTime = FindChild<EditorNumberTextBox>(nameof(tbInitialTime));

        tbHomeCell = FindChild<EditorNumberTextBox>(nameof(tbHomeCell));            
        tbHomeCell.MaximumTextLength = (Constants.MaxWaypoint - 1).ToString(CultureInfo.InvariantCulture).Length;

        tbNextScenario = FindChild<EditorTextBox>(nameof(tbNextScenario));
        tbAltNextScenario = FindChild<EditorTextBox>(nameof(tbAltNextScenario));
        chkEndOfGame = FindChild<XNACheckBox>(nameof(chkEndOfGame));
        chkOneTimeOnly = FindChild<XNACheckBox>(nameof(chkOneTimeOnly));
        chkSkipScore = FindChild<XNACheckBox>(nameof(chkSkipScore));
        chkSkipMapSelect = FindChild<XNACheckBox>(nameof(chkSkipMapSelect));
        chkIgnoreGlobalAITriggers = FindChild<XNACheckBox>(nameof(chkIgnoreGlobalAITriggers));
        chkOfficial = FindChild<XNACheckBox>(nameof(chkOfficial));
        chkTruckCrate = FindChild<XNACheckBox>(nameof(chkTruckCrate));
        chkTrainCrate = FindChild<XNACheckBox>(nameof(chkTrainCrate));
        chkMultiplayerOnly = FindChild<XNACheckBox>(nameof(chkMultiplayerOnly));
        chkGrowingTiberium = FindChild<XNACheckBox>(nameof(chkGrowingTiberium));
        chkGrowingVeins = FindChild<XNACheckBox>(nameof(chkGrowingVeins));
        chkGrowingIce = FindChild<XNACheckBox>(nameof(chkGrowingIce));
        chkTiberiumDeathToVisceroid = FindChild<XNACheckBox>(nameof(chkTiberiumDeathToVisceroid));
        chkFreeRadar = FindChild<XNACheckBox>(nameof(chkFreeRadar));
        chkRequiredAddOn = FindChild<XNACheckBox>(nameof(chkRequiredAddOn));

        chkSkipMapSelect.CheckedChanged += (s, e) => RefreshNextScenarioInput();

        AddOptionalFlag("chkTimerInherit", false, () => map.Basic.TimerInherit, value => map.Basic.TimerInherit = value);
        AddOptionalFlag("chkDestroyableBridges", true, () => map.SpecialFlags.DestroyableBridges, value => map.SpecialFlags.DestroyableBridges = value);
        AddOptionalFlag("chkFasterTiberiumGrowth", false, () => map.SpecialFlags.TiberiumGrows, value => map.SpecialFlags.TiberiumGrows = value);
        AddOptionalFlag("chkSpreadingTiberium", true, () => map.SpecialFlags.TiberiumSpreads, value => map.SpecialFlags.TiberiumSpreads = value);

        selectThemeWindow = new SelectThemeWindow(WindowManager, map, true);
        var themeDarkeningPanel = DarkeningPanel.InitializeAndAddToParentControlWithChild(WindowManager, Parent, selectThemeWindow);
        themeDarkeningPanel.Hidden += (s, e) => activeSelector = null;
        selectThemeWindow.ObjectSelected += (s, e) => SetName(activeSelector, selectThemeWindow.SelectedObject?.ININame);

        selectMovieWindow = new SelectMovieWindow(WindowManager, map);
        var movieDarkeningPanel = DarkeningPanel.InitializeAndAddToParentControlWithChild(WindowManager, Parent, selectMovieWindow);
        movieDarkeningPanel.Hidden += (s, e) => activeSelector = null;
        selectMovieWindow.ObjectSelected += (s, e) => SetName(activeSelector, selectMovieWindow.SelectedObject);

        AddThemeSelector("selTheme", Constants.NoneValue2, () => map.Basic.Theme, value => map.Basic.Theme = value);

        AddMovieSelector("selIntroMovie", () => map.Basic.Intro, value => map.Basic.Intro = value);
        AddMovieSelector("selBriefingMovie", () => map.Basic.Brief, value => map.Basic.Brief = value);
        AddMovieSelector("selActionMovie", () => map.Basic.Action, value => map.Basic.Action = value);
        AddMovieSelector("selWinMovie", () => map.Basic.Win, value => map.Basic.Win = value);
        AddMovieSelector("selLoseMovie", () => map.Basic.Lose, value => map.Basic.Lose = value);
        AddMovieSelector("selPostScoreMovie", () => map.Basic.PostScore, value => map.Basic.PostScore = value);
        AddMovieSelector("selPreMapSelectMovie", () => map.Basic.PreMapSelect, value => map.Basic.PreMapSelect = value);

        // Ares and Phobos only exist for Yuri's Revenge, so these are left alone for other games.
        // The layout can also leave them out.
        if (Constants.HasYRWaypoints)
        {
            AddOptionalFlag("chkShowBriefing", false, () => map.Basic.ShowBriefing, value => map.Basic.ShowBriefing = value, optionalControl: true);
            AddOptionalFlag("chkMCVRedeploys", false, () => map.Basic.MCVRedeploys, value => map.Basic.MCVRedeploys = value, optionalControl: true);

            string defaultText = Translate(this, "DefaultTheme", "Default");
            AddThemeSelector("selBriefingTheme", defaultText, () => map.Basic.BriefingTheme, value => map.Basic.BriefingTheme = value, optionalControl: true);
            AddThemeSelector("selLoadingTheme", defaultText, () => map.Basic.LoadingTheme, value => map.Basic.LoadingTheme = value, optionalControl: true);
        }

        FindChild<EditorButton>("btnApply").LeftClick += BtnApply_LeftClick;
    }

    private void AddOptionalFlag(string controlName, bool gameDefault, Func<bool?> getValue, Action<bool?> setValue, bool optionalControl = false)
    {
        var checkBox = FindChild<XNACheckBox>(controlName, optionalControl);

        if (checkBox != null)
            optionalFlags.Add(new OptionalFlag(checkBox, gameDefault, getValue, setValue));
    }

    private void AddThemeSelector(string controlName, string noneText, Func<string> getValue, Action<string> setValue, bool optionalControl = false)
    {
        AddNameSelector(controlName, getValue, setValue, optionalControl,
            name => GetTheme(name)?.ToString() ?? (string.IsNullOrWhiteSpace(name) ? noneText : name),
            name =>
            {
                selectThemeWindow.NoneText = noneText;
                selectThemeWindow.Open(GetTheme(name));
            });
    }

    private void AddMovieSelector(string controlName, Func<string> getValue, Action<string> setValue)
    {
        AddNameSelector(controlName, getValue, setValue, false,
            name => string.IsNullOrWhiteSpace(name) || Helpers.IsStringNoneValue(name) ? Constants.NoneValue2 : name,
            name => selectMovieWindow.Open(name));
    }

    private void AddNameSelector(string controlName, Func<string> getValue, Action<string> setValue, bool optionalControl,
        Func<string, string> getText, Action<string> openSelection)
    {
        var selector = FindChild<EditorPopUpSelector>(controlName, optionalControl);

        if (selector == null)
            return;

        var nameSelector = new NameSelector(selector, getValue, setValue, getText);
        nameSelectors.Add(nameSelector);

        selector.LeftClick += (s, e) =>
        {
            activeSelector = nameSelector;
            openSelection((string)selector.Tag);
        };
    }

    /// <summary>
    /// Finds a theme like the game does, ignoring the case of the name.
    /// </summary>
    private Theme GetTheme(string iniName) =>
        map.Rules.Themes.List.Find(theme => theme.ININame.Equals(iniName, StringComparison.OrdinalIgnoreCase));

    private static void SetName(NameSelector nameSelector, string name)
    {
        nameSelector.Selector.Tag = name;
        nameSelector.Selector.Text = nameSelector.GetText(name);
    }

    /// <summary>
    /// The game only uses the next scenarios if it skips the map selection.
    /// </summary>
    private void RefreshNextScenarioInput()
    {
        bool isUsed = chkSkipMapSelect.Checked;

        foreach (EditorTextBox textBox in new[] { tbNextScenario, tbAltNextScenario })
        {
            textBox.InputEnabled = isUsed;
            textBox.TextColor = isUsed ? UISettings.ActiveSettings.AltColor : UISettings.ActiveSettings.DisabledItemColor;
        }

        foreach (string labelName in new[] { "lblNextScenario", "lblAltNextScenario" })
            FindChild<XNALabel>(labelName).TextColor = isUsed ? UISettings.ActiveSettings.TextColor : UISettings.ActiveSettings.DisabledItemColor;
    }

    public void Open()
    {
        Show();

        tbName.Text = map.Basic.Name ?? string.Empty;
        tbAuthor.Text = map.Basic.Author ?? string.Empty;
        tbCarryOverMoney.DoubleValue = map.Basic.CarryOverMoney;
        tbCarryOverCap.Value = map.Basic.CarryOverCap;
        tbPercent.Value = map.Basic.Percent;
        tbInitialTime.Value = map.Basic.InitTime;
        tbHomeCell.Value = map.Basic.HomeCell;

        tbNextScenario.Text = map.Basic.NextScenario ?? string.Empty;
        tbAltNextScenario.Text = map.Basic.AltNextScenario ?? string.Empty;

        nameSelectors.ForEach(nameSelector => SetName(nameSelector, nameSelector.GetValue()));
        optionalFlags.ForEach(flag => flag.CheckBox.Checked = flag.GetValue() ?? flag.GameDefault);

        chkEndOfGame.Checked = map.Basic.EndOfGame;
        chkOneTimeOnly.Checked = map.Basic.OneTimeOnly;
        chkSkipScore.Checked = map.Basic.SkipScore;
        chkSkipMapSelect.Checked = map.Basic.SkipMapSelect;
        chkIgnoreGlobalAITriggers.Checked = map.Basic.IgnoreGlobalAITriggers;
        chkOfficial.Checked = map.Basic.Official;
        chkTruckCrate.Checked = map.Basic.TruckCrate;
        chkTrainCrate.Checked = map.Basic.TrainCrate;
        chkMultiplayerOnly.Checked = map.Basic.MultiplayerOnly;
        chkGrowingTiberium.Checked = map.Basic.TiberiumGrowthEnabled;
        chkGrowingVeins.Checked = map.Basic.VeinGrowthEnabled;
        chkGrowingIce.Checked = map.Basic.IceGrowthEnabled;
        chkTiberiumDeathToVisceroid.Checked = map.Basic.TiberiumDeathToVisceroid;
        chkFreeRadar.Checked = map.Basic.FreeRadar;
        chkRequiredAddOn.Checked = map.Basic.RequiredAddOn > 0;

        RefreshNextScenarioInput();
    }

    private void BtnApply_LeftClick(object sender, System.EventArgs e)
    {
        Hide();

        map.Basic.Name = tbName.Text;
        map.Basic.Author = tbAuthor.Text;
        map.Basic.CarryOverMoney = tbCarryOverMoney.DoubleValue;
        map.Basic.CarryOverCap = tbCarryOverCap.Value;
        map.Basic.Percent = tbPercent.Value;
        map.Basic.InitTime = tbInitialTime.Value;
        map.Basic.HomeCell = tbHomeCell.Value;

        // Don't add empty keys to maps that don't have them
        if (tbNextScenario.Text != (map.Basic.NextScenario ?? string.Empty))
            map.Basic.NextScenario = tbNextScenario.Text;

        if (tbAltNextScenario.Text != (map.Basic.AltNextScenario ?? string.Empty))
            map.Basic.AltNextScenario = tbAltNextScenario.Text;

        nameSelectors.ForEach(nameSelector => nameSelector.SetValue((string)nameSelector.Selector.Tag));

        // Maps that don't have a key only get it if the user changes the setting
        foreach (OptionalFlag flag in optionalFlags)
        {
            if (flag.CheckBox.Checked != (flag.GetValue() ?? flag.GameDefault))
                flag.SetValue(flag.CheckBox.Checked);
        }

        map.Basic.EndOfGame = chkEndOfGame.Checked;
        map.Basic.OneTimeOnly = chkOneTimeOnly.Checked;
        map.Basic.SkipScore = chkSkipScore.Checked;
        map.Basic.SkipMapSelect = chkSkipMapSelect.Checked;
        map.Basic.IgnoreGlobalAITriggers = chkIgnoreGlobalAITriggers.Checked;
        map.Basic.Official = chkOfficial.Checked;
        map.Basic.TruckCrate = chkTruckCrate.Checked;
        map.Basic.TrainCrate = chkTrainCrate.Checked;
        map.Basic.MultiplayerOnly = chkMultiplayerOnly.Checked;
        map.Basic.TiberiumGrowthEnabled = chkGrowingTiberium.Checked;
        map.Basic.VeinGrowthEnabled = chkGrowingVeins.Checked;
        map.Basic.IceGrowthEnabled = chkGrowingIce.Checked;
        map.Basic.TiberiumDeathToVisceroid = chkTiberiumDeathToVisceroid.Checked;
        map.Basic.FreeRadar = chkFreeRadar.Checked;
        if (!Constants.IsRA2YR)
        {
            map.Basic.RequiredAddOn = chkRequiredAddOn.Checked ? 1 : 0;
        }
    }
}
