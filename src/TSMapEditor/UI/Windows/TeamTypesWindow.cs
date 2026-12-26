using MapEditorLibrary;
using MapEditorLibrary.Models;
using MapEditorLibrary.Models.Enums;
using Rampastring.XNAUI;
using Rampastring.XNAUI.XNAControls;
using System;
using System.Collections.Generic;
using System.Linq;
using TSMapEditor.Settings;
using TSMapEditor.UI.Controls;

namespace TSMapEditor.UI.Windows;

public enum TeamTypeSortMode
{
    ID,
    Name,
    Color,
    ColorThenName,
    HouseThenName,
}

public class TaskForceEventArgs : EventArgs
{
    public TaskForceEventArgs(TaskForce taskForce)
    {
        TaskForce = taskForce;
    }

    public TaskForce TaskForce { get; }
}

public class ScriptEventArgs : EventArgs
{
    public ScriptEventArgs(Script script)
    {
        Script = script;
    }

    public Script Script { get; }
}

public class TeamTypesWindow : INItializableWindow, IOpenable
{
    public TeamTypesWindow(WindowManager windowManager, Map map, ReferenceListWindow referenceListWindow) : base(windowManager)
    {
        this.map = map;
        this.referenceListWindow = referenceListWindow;
    }

    private readonly Map map;
    private readonly ReferenceListWindow referenceListWindow;

    public event EventHandler<TaskForceEventArgs> TaskForceOpened;
    public event EventHandler<ScriptEventArgs> ScriptOpened;
    public event EventHandler<TagEventArgs> TagOpened;

    private EditorSuggestionTextBox tbFilter;
    private EditorListBox lbTeamTypes;
    private EditorTextBox tbName;
    private XNADropDown ddVeteranLevel;
    private XNADropDown ddHouse;
    private EditorNumberTextBox tbPriority;
    private EditorNumberTextBox tbMax;
    private EditorNumberTextBox tbTechLevel;
    private XNADropDown ddMindControlDecision;
    private EditorNumberTextBox tbTransportWaypoint;
    private XNADropDown ddTeamTypeColor;
    private EditorNumberTextBox tbGroup;
    private EditorNumberTextBox tbWaypoint;
    private EditorPopUpSelector selTaskForce;
    private EditorPopUpSelector selScript;
    private EditorPopUpSelector selTag;

    private TeamType editedTeamType;
    private List<XNACheckBox> checkBoxes = new List<XNACheckBox>();

    private XNALabel lblSelectedTeamType;
    private LinkedValueContextMenu linkedValueContextMenu;

    /// <summary>
    /// The labels of the values that linked copies can take from their main TeamType, by value name.
    /// </summary>
    private readonly Dictionary<string, XNALabel> valueLabels = new Dictionary<string, XNALabel>();

    private SelectTaskForceWindow selectTaskForceWindow;
    private SelectScriptWindow selectScriptWindow;
    private SelectTagWindow selectTagWindow;
    private SelectTeamTypeWindow selectMainTeamTypeWindow;

    private TeamTypeSortMode _teamTypeSortMode = TeamTypeSortMode.Name;
    private TeamTypeSortMode TeamTypeSortMode
    {
        get => _teamTypeSortMode;
        set
        {
            if (value != _teamTypeSortMode)
            {
                _teamTypeSortMode = value;                    
            }
            RefreshListAndFollowSelection();
        }
    }

    public override void Initialize()
    {
        Name = nameof(TeamTypesWindow);
        base.Initialize();

        tbFilter = FindChild<EditorSuggestionTextBox>(nameof(tbFilter));
        lbTeamTypes = FindChild<EditorListBox>(nameof(lbTeamTypes));
        tbName = FindChild<EditorTextBox>(nameof(tbName));
        ddVeteranLevel = FindChild<XNADropDown>(nameof(ddVeteranLevel));
        ddHouse = FindChild<XNADropDown>(nameof(ddHouse));
        tbPriority = FindChild<EditorNumberTextBox>(nameof(tbPriority));
        tbMax = FindChild<EditorNumberTextBox>(nameof(tbMax));
        tbTechLevel = FindChild<EditorNumberTextBox>(nameof(tbTechLevel));
        ddMindControlDecision = FindChild<XNADropDown>(nameof(ddMindControlDecision));
        tbTransportWaypoint = FindChild<EditorNumberTextBox>(nameof(tbTransportWaypoint));
        tbGroup = FindChild<EditorNumberTextBox>(nameof(tbGroup));
        tbWaypoint = FindChild<EditorNumberTextBox>(nameof(tbWaypoint));
        selTaskForce = FindChild<EditorPopUpSelector>(nameof(selTaskForce));
        selScript = FindChild<EditorPopUpSelector>(nameof(selScript));
        selTag = FindChild<EditorPopUpSelector>(nameof(selTag));
        ddTeamTypeColor = FindChild<XNADropDown>(nameof(ddTeamTypeColor));

        ddTeamTypeColor.AddItem(Translate(this, "HouseColor", "House Color"));
        UIHelpers.AddColorOptionsToDropDown(TeamType.SupportedColors, ddTeamTypeColor);
        ddTeamTypeColor.SelectedIndexChanged += DdTeamTypeColor_SelectedIndexChanged;

        tbFilter.TextChanged += TbFilter_TextChanged;

        lblSelectedTeamType = FindChild<XNALabel>(nameof(lblSelectedTeamType));
        linkedValueContextMenu = new LinkedValueContextMenu(WindowManager);
        linkedValueContextMenu.Name = nameof(linkedValueContextMenu);
        AddChild(linkedValueContextMenu);

        AddLinkableValue(nameof(TeamType.VeteranLevel), "lblVeteranLevel", ddVeteranLevel);
        AddLinkableValue(nameof(TeamType.HouseType), "lblHouse", ddHouse);
        AddLinkableValue(nameof(TeamType.Priority), "lblPriority", tbPriority);
        AddLinkableValue(nameof(TeamType.Max), "lblMax", tbMax);
        AddLinkableValue(nameof(TeamType.TechLevel), "lblTechLevel", tbTechLevel);
        AddLinkableValue(nameof(TeamType.MindControlDecision), "lblMindControlDecision", ddMindControlDecision);
        AddLinkableValue(nameof(TeamType.EditorColor), "lblTeamTypeColor", ddTeamTypeColor);
        AddLinkableValue(nameof(TeamType.Group), "lblGroup", tbGroup);
        AddLinkableValue(nameof(TeamType.Waypoint), "lblWaypoint", tbWaypoint);
        AddLinkableValue(nameof(TeamType.TaskForce), "lblTaskForce", selTaskForce);
        AddLinkableValue(nameof(TeamType.Script), "lblScript", selScript);
        AddLinkableValue(nameof(TeamType.Tag), "lblTag", selTag);
        AddLinkableValue(nameof(TeamType.TransportWaypoint), "lblTransportWaypoint", tbTransportWaypoint);

        var panelBooleans = FindChild<EditorPanel>("panelBooleans");
        AddBooleanProperties(panelBooleans);

        lbTeamTypes.SelectedIndexChanged += LbTeamTypes_SelectedIndexChanged;

        FindChild<EditorButton>("btnNewTeamType").LeftClick += BtnNewTeamType_LeftClick;
        FindChild<EditorButton>("btnDeleteTeamType").LeftClick += BtnDeleteTeamType_LeftClick;
        FindChild<EditorButton>("btnCloneTeamType").LeftClick += BtnCloneTeamType_LeftClick;
        FindChild<EditorButton>("btnCreateLinkedCopy").LeftClick += (_, _) => CreateLinkedCopy();

        selectTaskForceWindow = new SelectTaskForceWindow(WindowManager, map);
        var taskForceDarkeningPanel = DarkeningPanel.InitializeAndAddToParentControlWithChild(WindowManager, Parent, selectTaskForceWindow);
        taskForceDarkeningPanel.Hidden += (s, e) => SelectionWindow_ApplyEffect(nameof(TeamType.TaskForce), w => editedTeamType.TaskForce = w.SelectedObject, selectTaskForceWindow);

        selectScriptWindow = new SelectScriptWindow(WindowManager, map);
        var scriptDarkeningPanel = DarkeningPanel.InitializeAndAddToParentControlWithChild(WindowManager, Parent, selectScriptWindow);
        scriptDarkeningPanel.Hidden += (s, e) => SelectionWindow_ApplyEffect(nameof(TeamType.Script), w => editedTeamType.Script = w.SelectedObject, selectScriptWindow);

        selectTagWindow = new SelectTagWindow(WindowManager, map);
        var tagDarkeningPanel = DarkeningPanel.InitializeAndAddToParentControlWithChild(WindowManager, Parent, selectTagWindow);
        tagDarkeningPanel.Hidden += (s, e) => SelectionWindow_ApplyEffect(nameof(TeamType.Tag), w => editedTeamType.Tag = w.SelectedObject, selectTagWindow);

        selectMainTeamTypeWindow = new SelectTeamTypeWindow(WindowManager, map);
        var mainTeamTypeDarkeningPanel = DarkeningPanel.InitializeAndAddToParentControlWithChild(WindowManager, Parent, selectMainTeamTypeWindow);
        mainTeamTypeDarkeningPanel.Hidden += SelectMainTeamTypeDarkeningPanel_Hidden;

        selTaskForce.MouseScrolled += SelTaskForce_MouseScrolled;
        selTaskForce.LeftClick += (s, e) => 
        {
            if (editedTeamType == null)
                return;

            if (Keyboard.IsCtrlHeldDown() && editedTeamType.TaskForce != null)
            {
                OpenTaskForce();
            }
            else
            {
                selectTaskForceWindow.Open(editedTeamType.TaskForce);
            }
        };

        selScript.MouseScrolled += SelScript_MouseScrolled;
        selScript.LeftClick += (s, e) =>
        {
            if (editedTeamType == null)
                return;

            if (Keyboard.IsCtrlHeldDown() && editedTeamType.Script != null)
            {
                OpenScript();
            }
            else
            {
                selectScriptWindow.Open(editedTeamType.Script);
            }
        };

        FindChild<EditorButton>("btnOpenTaskForce").LeftClick += (s, e) => OpenTaskForce();
        FindChild<EditorButton>("btnOpenScript").LeftClick += (s, e) => OpenScript();
        FindChild<EditorButton>("btnOpenTag").LeftClick += (s, e) => OpenTag();

        selTag.MouseScrolled += SelTag_MouseScrolled;
        selTag.LeftClick += (s, e) => { if (editedTeamType != null) selectTagWindow.Open(editedTeamType.Tag); };

        var sortContextMenu = new EditorContextMenu(WindowManager);
        sortContextMenu.Name = nameof(sortContextMenu);
        sortContextMenu.AddItem(Translate(this, "SortByID", "Sort by ID"), () => TeamTypeSortMode = TeamTypeSortMode.ID);
        sortContextMenu.AddItem(Translate(this, "SortByName", "Sort by Name"), () => TeamTypeSortMode = TeamTypeSortMode.Name);
        sortContextMenu.AddItem(Translate(this, "SortByColor", "Sort by Color"), () => TeamTypeSortMode = TeamTypeSortMode.Color);
        sortContextMenu.AddItem(Translate(this, "SortByColorName", "Sort by Color, then by Name"), () => TeamTypeSortMode = TeamTypeSortMode.ColorThenName);
        sortContextMenu.AddItem(Translate(this, "SortByHouseName", "Sort by House, then by Name"), () => TeamTypeSortMode = TeamTypeSortMode.HouseThenName);
        sortContextMenu.Width = (int)Renderer.MeasureString(sortContextMenu.Items[^1].Text, sortContextMenu.FontIndex).X + Constants.UIEmptySideSpace * 2;
        AddChild(sortContextMenu);

        FindChild<EditorButton>("btnSortOptions").LeftClick += (s, e) => sortContextMenu.Open(GetCursorPoint());

        var teamTypeContextMenu = new EditorContextMenu(WindowManager);
        teamTypeContextMenu.Name = nameof(teamTypeContextMenu);
        teamTypeContextMenu.Width = lbTeamTypes.Width;
        teamTypeContextMenu.AddItem(Translate(this, "ViewReferences", "View References"), ShowTeamTypeReferences, null, () => !IsMultiSelection());
        teamTypeContextMenu.AddItem(Translate(this, "CreateLinkedCopy", "Create Linked Copy"), CreateLinkedCopy, null, () => !IsMultiSelection());
        teamTypeContextMenu.AddItem(Translate(this, "LinkTo", "Link to..."), () => selectMainTeamTypeWindow.Open(editedTeamType.LinkedMain));
        teamTypeContextMenu.AddItem(Translate(this, "GoToMain", "Go to Main TeamType"), () => SelectTeamType(editedTeamType.LinkedMain, reveal: true), null, () => !IsMultiSelection() && editedTeamType.LinkedMain != null);
        teamTypeContextMenu.AddItem(Translate(this, "Unlink", "Unlink"), UnlinkSelectedTeamTypes, null, () => GetSelectedTeamTypes().Exists(teamType => teamType.LinkedMain != null));
        AddChild(teamTypeContextMenu);

        lbTeamTypes.AllowMultiSelect = true;
        lbTeamTypes.AllowRightClickUnselect = false;
        lbTeamTypes.RightClick += (s, e) =>
        {
            lbTeamTypes.SelectHoveredItem();
            if (editedTeamType != null)
                teamTypeContextMenu.Open(GetCursorPoint());
        };

        map.TeamTypesChanged += Map_TeamTypesChanged;
        map.ScriptingChanged += Map_ScriptingChanged;
    }

    private void SelTag_MouseScrolled(object sender, InputEventArgs e)
    {
        e.Handled = true;

        if (editedTeamType == null)
            return;

        ChangeValue(nameof(TeamType.Tag), () => editedTeamType.Tag = UIHelpers.GetScrollItem(map.Tags, editedTeamType.Tag, Cursor, false));
        EditTeamType(editedTeamType);
    }

    private void SelScript_MouseScrolled(object sender, InputEventArgs e)
    {
        e.Handled = true;

        if (editedTeamType == null)
            return;

        ChangeValue(nameof(TeamType.Script), () => editedTeamType.Script = UIHelpers.GetScrollItem(map.Scripts, editedTeamType.Script, Cursor, true));
        EditTeamType(editedTeamType);
    }

    private void SelTaskForce_MouseScrolled(object sender, InputEventArgs e)
    {
        e.Handled = true;

        if (editedTeamType == null)
            return;

        ChangeValue(nameof(TeamType.TaskForce), () => editedTeamType.TaskForce = UIHelpers.GetScrollItem(map.TaskForces, editedTeamType.TaskForce, Cursor, true));
        EditTeamType(editedTeamType);
    }

    private void Map_TeamTypesChanged(object sender, EventArgs e)
    {
        QueueScriptingRefresh();
    }

    private void Map_ScriptingChanged(object sender, ScriptingChangedEventArgs e)
    {
        if (e.AffectsAny(typeof(TeamType), typeof(TaskForce), typeof(Script), typeof(Tag)))
            QueueScriptingRefresh();
    }

    private void QueueScriptingRefresh()
    {
        if (Visible)
            AddCallback(RefreshScriptingData);
    }

    /// <summary>
    /// Refreshes the list after its sorting or filter has changed, keeping the edited
    /// element selected and in view. If the filter hides the element, it is unselected.
    /// </summary>
    private void RefreshListAndFollowSelection()
    {
        RefreshScriptingData();
        UIHelpers.CenterSelectedElement(lbTeamTypes);
    }

    private void RefreshScriptingData()
    {
        var teamType = editedTeamType;
        if (teamType != null && !map.TeamTypes.Contains(teamType))
            teamType = null;

        ListTeamTypes();
        SelectTeamType(teamType);

        if (lbTeamTypes.SelectedItem == null)
            EditTeamType(null);
    }

    private void OpenTaskForce()
    {
        if (editedTeamType == null || editedTeamType.TaskForce == null)
            return;

        TaskForceOpened?.Invoke(this, new TaskForceEventArgs(editedTeamType.TaskForce));
    }

    private void OpenScript()
    {
        if (editedTeamType == null || editedTeamType.Script == null)
            return;

        ScriptOpened?.Invoke(this, new ScriptEventArgs(editedTeamType.Script));
    }

    private void OpenTag()
    {
        if (editedTeamType == null || editedTeamType.Tag == null)
            return;

        TagOpened?.Invoke(this, new TagEventArgs(editedTeamType.Tag));
    }

    private void SelectionWindow_ApplyEffect<T>(string valueName, Action<T> action, T window)
    {
        if (lbTeamTypes.SelectedItem == null || editedTeamType == null)
        {
            return;
        }

        ChangeValue(valueName, () => action(window));
        EditTeamType(editedTeamType);
    }

    private void ShowTeamTypeReferences()
    {
        if (editedTeamType == null)
            return;

        var references = GetReferences(editedTeamType).ToList();
        if (references.Count == 0)
        {
            EditorMessageBox.Show(WindowManager,
                Translate(this, "NoReferences.Title", "No references found"),
                string.Format(Translate(this, "NoReferences.Description", "The selected TeamType \"{0}\" ({1}) is not used by any Triggers or AITriggers."),
                    editedTeamType.Name, editedTeamType.ININame),
                MessageBoxButtons.OK);

            return;
        }

        referenceListWindow.Open(Translate("ReferenceListWindow.SourceType.TeamType", "TeamType"), editedTeamType.Name, references);
    }

    private IEnumerable<(string Text, object Target)> GetReferences(TeamType teamType)
    {
        string actionFormat = Translate("ReferenceListWindow.TriggerAction", "Trigger \"{0}\" ({1}), action #{2} \"{3}\"");
        string eventFormat = Translate("ReferenceListWindow.TriggerEvent", "Trigger \"{0}\" ({1}), event #{2} \"{3}\"");

        foreach (var trigger in map.Triggers)
        {
            for (int actionIndex = 0; actionIndex < trigger.Actions.Count; actionIndex++)
            {
                var action = trigger.Actions[actionIndex];
                if (!map.EditorConfig.TriggerActionTypes.TryGetValue(action.ActionIndex, out var actionType))
                    continue;

                int parameterCount = Math.Min(action.Parameters.Length, actionType.Parameters.Length);
                for (int i = 0; i < parameterCount; i++)
                {
                    if (actionType.Parameters[i].TriggerParamType != TriggerParamType.TeamType || action.Parameters[i] != teamType.ININame)
                        continue;

                    yield return (string.Format(actionFormat, trigger.Name, trigger.ID, actionIndex + 1, actionType.Name), trigger);
                    break;
                }
            }

            for (int eventIndex = 0; eventIndex < trigger.Conditions.Count; eventIndex++)
            {
                var condition = trigger.Conditions[eventIndex];
                if (!map.EditorConfig.TriggerEventTypes.TryGetValue(condition.ConditionIndex, out var eventType))
                    continue;

                int parameterCount = Math.Min(condition.Parameters.Length, eventType.Parameters.Length);
                for (int i = 0; i < parameterCount; i++)
                {
                    if (eventType.Parameters[i].TriggerParamType != TriggerParamType.TeamType || condition.Parameters[i] != teamType.ININame)
                        continue;

                    yield return (string.Format(eventFormat, trigger.Name, trigger.ID, eventIndex + 1, eventType.Name), trigger);
                    break;
                }
            }
        }

        foreach (var aiTrigger in map.AITriggerTypes)
        {
            if (aiTrigger.PrimaryTeam == teamType)
            {
                yield return (string.Format(Translate(this, "AITriggerPrimaryTeamReference", "Local AITrigger \"{0}\" ({1}) as primary team"),
                    aiTrigger.Name, aiTrigger.ININame), aiTrigger);
            }

            if (aiTrigger.SecondaryTeam == teamType)
            {
                yield return (string.Format(Translate(this, "AITriggerSecondaryTeamReference", "Local AITrigger \"{0}\" ({1}) as secondary team"),
                    aiTrigger.Name, aiTrigger.ININame), aiTrigger);
            }
        }

        if (map.Rules.TeamTypes.Exists(tt => tt.ININame == teamType.ININame))
        {
            yield return (string.Format(Translate(this, "GlobalTeamTypeOverridden",
                "This TeamType overrides a global TeamType {0}. As such, it may be used by global AI Triggers."), teamType.ININame), null);
        }
    }

    private TaskForce GetFirstUnusedTaskForce()
    {
        for (int i = 0; i < map.TaskForces.Count; i++)
        {
            TaskForce taskForce = map.TaskForces[i];
            if (!map.TeamTypes.Exists(tt => tt.TaskForce == taskForce))
                return taskForce;
        }

        return null;
    }

    private void BtnNewTeamType_LeftClick(object sender, EventArgs e)
    {
        map.TeamTypesChanged -= Map_TeamTypesChanged;

        var teamType = new TeamType(map.GetNewUniqueInternalId()) { Name = "New TeamType" };

        if (UserSettings.Instance.SmartScriptActionDefaultValues)
        {
            teamType.TaskForce = GetFirstUnusedTaskForce();
            if (teamType.TaskForce == null && map.TaskForces.Count > 0)
                teamType.TaskForce = map.TaskForces[map.TaskForces.Count - 1];
        }

        map.EditorConfig.TeamTypeFlags.ForEach(flag => { if (flag.DefaultValue) teamType.EnableFlag(flag.Name); });
        map.AddTeamType(teamType);
        ListTeamTypes();
        SelectTeamType(teamType, reveal: true);
        WindowManager.SelectedControl = tbName;
        tbName.SetSelection(0, tbName.Text.Length);

        map.TeamTypesChanged += Map_TeamTypesChanged;
    }

    private void BtnDeleteTeamType_LeftClick(object sender, EventArgs e)
    {
        if (editedTeamType == null)
            return;

        if (Keyboard.IsShiftHeldDown())
        {
            DeleteTeamType();
        }
        else
        {
            string description = string.Format(Translate(this, "DeletionConfirmation.Description", "Are you sure you wish to delete '{0}'?" + Environment.NewLine + Environment.NewLine +
                "You'll need to manually fix any Triggers and AITriggers using the TeamType." + Environment.NewLine + Environment.NewLine +
                "(You can hold Shift to skip this confirmation dialog.)"),
                editedTeamType.Name);

            List<TeamType> copies = TeamTypeLinks.GetCopies(map.TeamTypes, editedTeamType);
            if (copies.Count > 0)
            {
                description += Environment.NewLine + Environment.NewLine +
                    string.Format(Translate("LinkedCopies.DeleteMain", "Its linked copies stay (number of copies: {0}). '{1}' becomes their new main."), copies.Count, copies[0].Name);
            }

            var messageBox = EditorMessageBox.Show(WindowManager,
                Translate(this, "DeletionConfirmation.Title", "Confirm"),
                description,
                MessageBoxButtons.YesNo);
            messageBox.YesClickedAction = _ => DeleteTeamType();
        }
    }

    private void DeleteTeamType()
    {
        if (editedTeamType == null)
            return;

        map.TeamTypesChanged -= Map_TeamTypesChanged;

        map.RemoveTeamType(editedTeamType);
        map.AITriggerTypes.ForEach(aitt =>
        {
            if (aitt.PrimaryTeam == editedTeamType)
                aitt.PrimaryTeam = null;

            if (aitt.SecondaryTeam == editedTeamType)
                aitt.SecondaryTeam = null;
        });
        ListTeamTypes();
        RefreshSelectedTeamType();

        map.TeamTypesChanged += Map_TeamTypesChanged;
    }

    private void BtnCloneTeamType_LeftClick(object sender, EventArgs e)
    {
        if (editedTeamType == null)
            return;

        AddAndSelectTeamType(editedTeamType.Clone(map.GetNewUniqueInternalId()));
    }

    private void CreateLinkedCopy()
    {
        if (editedTeamType == null)
            return;

        AddAndSelectTeamType(TeamTypeLinks.CreateCopy(editedTeamType, map.GetNewUniqueInternalId()));
    }

    private void AddAndSelectTeamType(TeamType newTeamType)
    {
        map.TeamTypesChanged -= Map_TeamTypesChanged;

        map.AddTeamType(newTeamType);
        ListTeamTypes();
        SelectTeamType(newTeamType, reveal: true);

        map.TeamTypesChanged += Map_TeamTypesChanged;
    }

    private List<TeamType> GetSelectedTeamTypes() => lbTeamTypes.GetSelectedItems().ConvertAll(item => (TeamType)item.Tag);

    private bool IsMultiSelection() => lbTeamTypes.GetSelectedItems().Count > 1;

    private void UnlinkSelectedTeamTypes()
    {
        GetSelectedTeamTypes().ForEach(TeamTypeLinks.Unlink);
        RefreshLinks();
    }

    /// <summary>
    /// Refreshes the window after the links of the edited TeamType have changed.
    /// </summary>
    private void RefreshLinks()
    {
        RefreshScriptingData();
        EditTeamType(editedTeamType);
    }

    private void SelectMainTeamTypeDarkeningPanel_Hidden(object sender, EventArgs e)
    {
        TeamType selectedTeamType = selectMainTeamTypeWindow.SelectedObject;

        if (editedTeamType == null || selectedTeamType == null)
            return;

        // The main TeamType of a linked copy cannot be a linked copy itself
        TeamType main = selectedTeamType.LinkedMain ?? selectedTeamType;

        List<TeamType> selectedTeamTypes = GetSelectedTeamTypes();
        bool isOnlyMainSelected = selectedTeamTypes.TrueForAll(teamType => teamType == main);

        if (isOnlyMainSelected || !map.TeamTypes.Contains(main))
        {
            EditorMessageBox.Show(WindowManager,
                Translate(this, "CannotLink.Title", "Cannot link TeamType"),
                string.Format(Translate(this, "CannotLink.Description", "'{0}' cannot be linked to '{1}'." + Environment.NewLine + Environment.NewLine +
                    "A TeamType can only be linked to another TeamType of the map that is not one of its own linked copies."),
                    editedTeamType.Name, selectedTeamType.Name),
                MessageBoxButtons.OK);

            return;
        }

        List<TeamType> teamTypesToLink = selectedTeamTypes.FindAll(teamType => teamType != main && teamType.LinkedMain != main);
        string[] namesOfCopies = map.TeamTypes.Where(teamType => teamTypesToLink.Contains(teamType.LinkedMain) && !teamTypesToLink.Contains(teamType)).Select(teamType => teamType.Name).ToArray();

        if (namesOfCopies.Length == 0)
        {
            LinkTeamTypes(teamTypesToLink, main);
            return;
        }

        var messageBox = EditorMessageBox.Show(WindowManager,
            Translate(this, "ConfirmLink.Title", "Confirm"),
            string.Format(Translate(this, "ConfirmLink.HasCopies", "These linked copies will also be linked to '{0}': {1}"),
                main.Name, UIHelpers.GetNameList(namesOfCopies)) + Environment.NewLine + Environment.NewLine +
            string.Format(Translate(this, "ConfirmLink.Question", "Do you want to link to '{0}'? Number of TeamTypes: {1}"), main.Name, teamTypesToLink.Count + namesOfCopies.Length),
            MessageBoxButtons.YesNo);
        messageBox.YesClickedAction = _ => LinkTeamTypes(teamTypesToLink, main);
    }

    private void LinkTeamTypes(List<TeamType> teamTypesToLink, TeamType main)
    {
        teamTypesToLink.ForEach(teamType => TeamTypeLinks.LinkWithCopies(map.TeamTypes, teamType, main));
        RefreshLinks();
    }

    private void AddLinkableValue(string valueName, string labelName, XNAControl control)
    {
        var label = FindChild<XNALabel>(labelName);
        valueLabels.Add(valueName, label);

        label.RightClick += (_, _) => OpenLinkedValueContextMenu(valueName);
        control.RightClick += (_, _) => OpenLinkedValueContextMenu(valueName);
    }

    private void OpenLinkedValueContextMenu(string valueName)
    {
        if (editedTeamType?.LinkedMain == null)
            return;

        linkedValueContextMenu.Open(GetCursorPoint(), editedTeamType.OverriddenValues.Contains(valueName),
            () =>
            {
                TeamTypeLinks.ResetValue(editedTeamType, valueName);
                RefreshLinks();
            },
            () =>
            {
                TeamTypeLinks.ApplyValueToMain(map.TeamTypes, editedTeamType, valueName);
                RefreshLinks();
            });
    }

    /// <summary>
    /// Changes a value of the edited TeamType. In a linked copy, the value becomes an override.
    /// In a main TeamType, the value is passed on to its linked copies.
    /// </summary>
    private void ChangeValue(string valueName, Action changeOperation)
    {
        object oldValue = TeamTypeLinks.GetValue(editedTeamType, valueName);
        changeOperation();

        if (Equals(oldValue, TeamTypeLinks.GetValue(editedTeamType, valueName)))
            return;

        TeamTypeLinks.HandleValueChanged(map.TeamTypes, editedTeamType, valueName);
        lbTeamTypes.Items.ForEach(item => item.TextColor = ((TeamType)item.Tag).GetXNAColor());
        RefreshLinkInfo();
    }

    /// <summary>
    /// Shows whether the edited TeamType is a linked copy or has linked copies, and which values it takes from its main TeamType.
    /// </summary>
    private void RefreshLinkInfo()
    {
        bool isLinkedCopy = editedTeamType?.LinkedMain != null;

        foreach (var (valueName, label) in valueLabels)
            label.TextColor = LinkedValueContextMenu.GetLabelColor(isLinkedCopy, isLinkedCopy && editedTeamType.OverriddenValues.Contains(valueName));

        foreach (XNACheckBox checkBox in checkBoxes)
            checkBox.IdleColor = LinkedValueContextMenu.GetLabelColor(isLinkedCopy, isLinkedCopy && editedTeamType.OverriddenValues.Contains((string)checkBox.Tag));

        int copyCount = editedTeamType == null ? 0 : TeamTypeLinks.GetCopies(map.TeamTypes, editedTeamType).Count;

        if (isLinkedCopy)
            lblSelectedTeamType.Text = string.Format(Translate(this, "SelectedLinkedCopy", "Selected TeamType (linked copy of {0}):"), editedTeamType.LinkedMain.Name);
        else if (copyCount > 0)
            lblSelectedTeamType.Text = string.Format(Translate(this, "SelectedMain", "Selected TeamType (linked copies: {0}):"), copyCount);
        else
            lblSelectedTeamType.Text = Translate(this, "SelectedTeamType", "Selected TeamType:");
    }

    private void TbFilter_TextChanged(object sender, EventArgs e) => RefreshListAndFollowSelection();

    private void LbTeamTypes_SelectedIndexChanged(object sender, EventArgs e) => RefreshSelectedTeamType();

    private void RefreshSelectedTeamType()
    {
        if (lbTeamTypes.SelectedItem == null)
        {
            lbTeamTypes.SelectedIndex = -1;
            editedTeamType = null;
            EditTeamType(null);
            return;
        }

        EditTeamType((TeamType)lbTeamTypes.SelectedItem.Tag);
    }

    private void AddBooleanProperties(EditorPanel panelBooleans)
    {
        int currentColumnRight = 0;
        int currentColumnX = Constants.UIEmptySideSpace;
        XNACheckBox previousCheckBoxOnColumn = null;

        foreach (var teamTypeFlag in map.EditorConfig.TeamTypeFlags)
        {
            var checkBox = new XNACheckBox(WindowManager);
            checkBox.Tag = teamTypeFlag.Name;
            checkBox.Text = teamTypeFlag.UIName;
            checkBox.RightClick += (_, _) => OpenLinkedValueContextMenu(teamTypeFlag.Name);
            panelBooleans.AddChild(checkBox);
            checkBoxes.Add(checkBox);

            if (previousCheckBoxOnColumn == null)
            {
                checkBox.Y = Constants.UIEmptyTopSpace;
                checkBox.X = currentColumnX;
            }
            else
            {
                checkBox.Y = previousCheckBoxOnColumn.Bottom + Constants.UIVerticalSpacing;
                checkBox.X = currentColumnX;

                // Start new column
                if (checkBox.Bottom > panelBooleans.Height - Constants.UIEmptyBottomSpace)
                {
                    currentColumnX = currentColumnRight + Constants.UIHorizontalSpacing * 2;
                    checkBox.Y = Constants.UIEmptyTopSpace;
                    checkBox.X = currentColumnX;
                    currentColumnRight = 0;
                }
            }

            previousCheckBoxOnColumn = checkBox;
            currentColumnRight = Math.Max(currentColumnRight, checkBox.Right);
        }
    }

    public void Open()
    {
        Show();
        ListHouses();
        ListTeamTypes();
        SelectTeamType(editedTeamType);
    }

    private void ListHouses()
    {
        ddHouse.Items.Clear();
        ddHouse.AddItem(Constants.NoneValue1);
        map.GetHouseTypes().ForEach(ht => ddHouse.AddItem(ht.ININame, Helpers.GetHouseTypeUITextColor(ht)));
    }

    private void ListTeamTypes()
    {
        lbTeamTypes.Clear();
        
        IEnumerable<TeamType> sortedTeamTypes = map.TeamTypes;

        var shouldViewTop = false; // when filtering the scroll bar should update so we use a flag here
        if (tbFilter.Text != string.Empty && tbFilter.Text != tbFilter.Suggestion)
        {
            sortedTeamTypes = sortedTeamTypes.Where(teamType => teamType.Name.Contains(tbFilter.Text, StringComparison.CurrentCultureIgnoreCase));
            shouldViewTop = true;
        }

        switch (TeamTypeSortMode)
        {
            case TeamTypeSortMode.Color:
                sortedTeamTypes = sortedTeamTypes.OrderBy(teamType => teamType.GetXNAColor().ToString()).ThenBy(teamType => teamType.ININame);
                break;
            case TeamTypeSortMode.Name:
                sortedTeamTypes = sortedTeamTypes.OrderBy(teamType => teamType.Name).ThenBy(teamType => teamType.ININame);
                break;
            case TeamTypeSortMode.ColorThenName:
                sortedTeamTypes = sortedTeamTypes.OrderBy(teamType => teamType.GetXNAColor().ToString()).ThenBy(teamType => teamType.Name);
                break;
            case TeamTypeSortMode.HouseThenName:
                sortedTeamTypes = sortedTeamTypes.OrderBy(teamType => teamType.HouseType?.ININame).ThenBy(teamType => teamType.Name);
                break;
            case TeamTypeSortMode.ID:
            default:
                sortedTeamTypes = sortedTeamTypes.OrderBy(teamType => teamType.ININame);
                break;
        }

        foreach (var (teamType, isBelowMain) in UIHelpers.GroupLinkedCopies(sortedTeamTypes.ToList(), teamType => teamType.LinkedMain))
        {
            lbTeamTypes.AddItem(new XNAListBoxItem() 
            { 
                Text = teamType.Name,
                Tag = teamType,
                TextColor = teamType.GetXNAColor(),
                TextXPadding = isBelowMain ? Constants.UIEmptySideSpace : 0
            });
        }
        
        if (shouldViewTop)
            lbTeamTypes.TopIndex = 0;
    }

    public void SelectTeamType(TeamType teamType, bool reveal = false)
    {
        if (teamType == null)
        {
            lbTeamTypes.SelectedIndex = -1;
            return;
        }

        if (reveal)
            tbFilter.Text = tbFilter.Suggestion;

        int index = lbTeamTypes.Items.FindIndex(lbi => lbi.Tag == teamType);

        if (index < 0)
        {
            lbTeamTypes.SelectedIndex = -1;
            return;
        }

        lbTeamTypes.SelectedIndex = index;
        lbTeamTypes.ScrollToSelectedElement();
    }

    private void EditTeamType(TeamType teamType)
    {
        tbName.TextChanged -= TbName_TextChanged;
        ddVeteranLevel.SelectedIndexChanged -= DdVeteranLevel_SelectedIndexChanged;
        ddHouse.SelectedIndexChanged -= DdHouse_SelectedIndexChanged;
        tbPriority.TextChanged -= TbPriority_TextChanged;
        tbMax.TextChanged -= TbMax_TextChanged;
        tbTechLevel.TextChanged -= TbTechLevel_TextChanged;
        ddMindControlDecision.SelectedIndexChanged -= DdMindControlDecision_SelectedIndexChanged;
        ddTeamTypeColor.SelectedIndexChanged -= DdTeamTypeColor_SelectedIndexChanged;
        tbGroup.TextChanged -= TbGroup_TextChanged;
        tbWaypoint.TextChanged -= TbWaypoint_TextChanged;
        tbTransportWaypoint.TextChanged -= TbTransportWaypoint_TextChanged;
        checkBoxes.ForEach(chk => chk.CheckedChanged -= FlagCheckBox_CheckedChanged);

        editedTeamType = teamType;
        RefreshLinkInfo();

        if (editedTeamType == null)
        {
            tbName.Text = string.Empty;
            ddVeteranLevel.SelectedIndex = -1;
            ddHouse.SelectedIndex = -1;
            tbPriority.Text = string.Empty;
            tbMax.Text = string.Empty;
            tbTechLevel.Text = string.Empty;
            ddMindControlDecision.SelectedIndex = -1;

            ddTeamTypeColor.SelectedIndex = -1;
            tbGroup.Text = string.Empty;
            tbWaypoint.Text = string.Empty;
            tbTransportWaypoint.Text = string.Empty;

            selTaskForce.Text = string.Empty;
            selTaskForce.Tag = null;

            selScript.Text = string.Empty;
            selScript.Tag = null;

            selTag.Text = string.Empty;
            selTag.Tag = null;

            checkBoxes.ForEach(chk => chk.Checked = false);

            return;
        }

        tbName.Text = editedTeamType.Name;
        ddVeteranLevel.SelectedIndex = editedTeamType.VeteranLevel - 1;
        ddHouse.SelectedIndex = ddHouse.Items.FindIndex(i => i.Text == (editedTeamType.HouseType == null ? Constants.NoneValue1 : editedTeamType.HouseType.ININame));
        tbPriority.Value = editedTeamType.Priority;
        tbMax.Value = editedTeamType.Max;
        tbTechLevel.Value = editedTeamType.TechLevel;

        ddTeamTypeColor.SelectedIndex = ddTeamTypeColor.Items.FindIndex(item => (string)item.Tag == editedTeamType.EditorColor);
        if (ddTeamTypeColor.SelectedIndex == -1)
            ddTeamTypeColor.SelectedIndex = 0;

        tbGroup.Value = editedTeamType.Group;
        tbWaypoint.Value = Helpers.GetWaypointNumberFromAlphabeticalString(editedTeamType.Waypoint);

        if (Constants.IsRA2YR)
        {
            ddMindControlDecision.SelectedIndex = editedTeamType.MindControlDecision ?? -1;
            tbTransportWaypoint.Value = Helpers.GetWaypointNumberFromAlphabeticalString(editedTeamType.TransportWaypoint);
        }
        
        if (editedTeamType.TaskForce != null)
            selTaskForce.Text = editedTeamType.TaskForce.Name + " (" + editedTeamType.TaskForce.ININame + ")";
        else
            selTaskForce.Text = string.Empty;

        if (editedTeamType.Script != null)
            selScript.Text = editedTeamType.Script.Name + " (" + editedTeamType.Script.ININame + ")";
        else
            selScript.Text = string.Empty;

        if (editedTeamType.Tag != null)
            selTag.Text = editedTeamType.Tag.Name + " (" + editedTeamType.Tag.ID + ")";
        else
            selTag.Text = string.Empty;

        checkBoxes.ForEach(chk => chk.Checked = editedTeamType.IsFlagEnabled((string)chk.Tag));

        tbName.TextChanged += TbName_TextChanged;
        ddVeteranLevel.SelectedIndexChanged += DdVeteranLevel_SelectedIndexChanged;
        ddHouse.SelectedIndexChanged += DdHouse_SelectedIndexChanged;
        tbPriority.TextChanged += TbPriority_TextChanged;
        tbMax.TextChanged += TbMax_TextChanged;
        tbTechLevel.TextChanged += TbTechLevel_TextChanged;
        ddMindControlDecision.SelectedIndexChanged += DdMindControlDecision_SelectedIndexChanged;
        ddTeamTypeColor.SelectedIndexChanged += DdTeamTypeColor_SelectedIndexChanged;
        tbGroup.TextChanged += TbGroup_TextChanged;
        tbWaypoint.TextChanged += TbWaypoint_TextChanged;
        tbTransportWaypoint.TextChanged += TbTransportWaypoint_TextChanged;
        checkBoxes.ForEach(chk => chk.CheckedChanged += FlagCheckBox_CheckedChanged);
    }

    private void FlagCheckBox_CheckedChanged(object sender, EventArgs e)
    {
        var checkBox = (XNACheckBox)sender;
        string flagName = (string)checkBox.Tag;

        ChangeValue(flagName, () =>
        {
            if (checkBox.Checked)
                editedTeamType.EnableFlag(flagName);
            else
                editedTeamType.DisableFlag(flagName);
        });
    }

    private void TbWaypoint_TextChanged(object sender, EventArgs e)
    {
        ChangeValue(nameof(TeamType.Waypoint), () => editedTeamType.Waypoint = Helpers.WaypointNumberToAlphabeticalString(tbWaypoint.Value));
    }

    private void TbTransportWaypoint_TextChanged(object sender, EventArgs e)
    {
        if (Constants.IsRA2YR)
        {
            ChangeValue(nameof(TeamType.TransportWaypoint), () => editedTeamType.TransportWaypoint = Helpers.WaypointNumberToAlphabeticalString(tbTransportWaypoint.Value));
        }
    }

    private void DdTeamTypeColor_SelectedIndexChanged(object sender, EventArgs e)
    {
        ChangeValue(nameof(TeamType.EditorColor), () => editedTeamType.EditorColor = ddTeamTypeColor.SelectedIndex < 1 ? null : (string)ddTeamTypeColor.SelectedItem.Tag);
    }

    private void TbGroup_TextChanged(object sender, EventArgs e)
    {
        ChangeValue(nameof(TeamType.Group), () => editedTeamType.Group = tbGroup.Value);
    }

    private void TbTechLevel_TextChanged(object sender, EventArgs e)
    {
        ChangeValue(nameof(TeamType.TechLevel), () => editedTeamType.TechLevel = tbTechLevel.Value);
    }

    private void TbMax_TextChanged(object sender, EventArgs e)
    {
        ChangeValue(nameof(TeamType.Max), () => editedTeamType.Max = tbMax.Value);
    }

    private void TbPriority_TextChanged(object sender, EventArgs e)
    {
        ChangeValue(nameof(TeamType.Priority), () => editedTeamType.Priority = tbPriority.Value);
    }

    private void DdHouse_SelectedIndexChanged(object sender, EventArgs e)
    {
        // Select with offset of -1 because the first item of ddHouse is <none>
        HouseType houseType = ddHouse.SelectedItem == null || ddHouse.SelectedIndex == 0 ? null : map.GetHouseTypes()[ddHouse.SelectedIndex - 1];

        ChangeValue(nameof(TeamType.HouseType), () => editedTeamType.HouseType = houseType);
    }

    private void DdVeteranLevel_SelectedIndexChanged(object sender, EventArgs e)
    {
        ChangeValue(nameof(TeamType.VeteranLevel), () => editedTeamType.VeteranLevel = ddVeteranLevel.SelectedIndex + 1);
    }

    private void DdMindControlDecision_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (Constants.IsRA2YR)
        {
            ChangeValue(nameof(TeamType.MindControlDecision), () => editedTeamType.MindControlDecision = ddMindControlDecision.SelectedIndex);
        }
    }

    private void TbName_TextChanged(object sender, EventArgs e)
    {
        editedTeamType.Name = tbName.Text;
        lbTeamTypes.SelectedItem.Text = tbName.Text;
    }
}
