using MapEditorLibrary;
using MapEditorLibrary.CCEngine;
using MapEditorLibrary.GameMath;
using MapEditorLibrary.Misc;
using MapEditorLibrary.Models;
using MapEditorLibrary.Models.Enums;
using Microsoft.Xna.Framework;
using Rampastring.XNAUI;
using Rampastring.XNAUI.XNAControls;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TSMapEditor.Rendering;
using TSMapEditor.Settings;
using TSMapEditor.UI.Controls;
using TSMapEditor.UI.CursorActions;
using TSMapEditor.UI.Notifications;

namespace TSMapEditor.UI.Windows;

public class ScriptListBoxItemTag
{
    public ScriptListBoxItemTag(ScriptActionEntry scriptActionEntry, string text, string description)
    {
        ScriptActionEntry = scriptActionEntry;
        Text = text;
        Description = description;
    }

    public ScriptActionEntry ScriptActionEntry { get; set; }

    public string Text { get; set; }
    public string Description { get; set; }

    /// <summary>
    /// The color of the description. If null, the default color is used.
    /// </summary>
    public Color? DescriptionColor { get; set; }

    public void Process(int maxWidth, int fontIndex)
    {
        DescriptionLines.Clear();

        if (Description == null)
            return;

        int textWidth = (int)Renderer. MeasureString(Text + " ", fontIndex).X;
        int remainingWidth = maxWidth - textWidth;

        int descriptionWidth = (int)Renderer.MeasureString(Description, fontIndex).X;
        if (descriptionWidth > remainingWidth)
        {
            var lines = Renderer.GetFixedTextLines(Description, fontIndex, remainingWidth);
            DescriptionLines.Add(lines[0]);
            lines.RemoveAt(0);

            string remainingText = string.Join(" ", lines);
            DescriptionLines.AddRange(Renderer.GetFixedTextLines(remainingText, fontIndex, maxWidth));
        }
        else
        {
            DescriptionLines.Add(Description);
        }
    }

    public List<string> DescriptionLines { get; } = new List<string>();
}

public class ScriptActionListBox : EditorListBox
{
    public ScriptActionListBox(WindowManager windowManager) : base(windowManager)
    {
        AllowMultiLineItems = false;
    }

    public ScriptListBoxItemTag TagFromItem(int index) => (ScriptListBoxItemTag)Items[index].Tag;

    public void AddTaggedItem(ScriptListBoxItemTag tag)
    {
        var item = new XNAListBoxItem() { Tag = tag };
        tag.Process(Width - GetScrollBarWidth(), FontIndex);
        AddItem(item);
    }

    public void UpdateItemTag(int index, string text, string description)
    {
        var tag = TagFromItem(index);
        tag.Text = text;
        tag.Description = description;
        tag.Process(Width - GetScrollBarWidth(), FontIndex);
    }

    protected override int GetListBoxItemLineCount(XNAListBoxItem listBoxItem)
    {
        ScriptListBoxItemTag tag = (ScriptListBoxItemTag)listBoxItem.Tag;
        if (tag.DescriptionLines.Count <= 1)
            return 1;

        return tag.DescriptionLines.Count;
    }

    protected override void DrawListBoxItem(int index, int y)
    {
        const int ITEM_TEXT_TEXTURE_MARGIN = 2;

        XNAListBoxItem lbItem = Items[index];

        int x = TextBorderDistance;

        if (index == SelectedIndex)
        {
            int drawnWidth;

            if (DrawSelectionUnderScrollbar || !ScrollBar.IsDrawn() || !EnableScrollbar)
            {
                drawnWidth = Width - 2;
            }
            else
            {
                drawnWidth = Width - 2 - ScrollBar.Width;
            }

            FillRectangle(new Rectangle(1, y, drawnWidth,
                GetListBoxItemLineCount(lbItem) * LineHeight),
                FocusColor);
        }

        if (lbItem.Texture != null)
        {
            int textureHeight = lbItem.Texture.Height;
            int textureWidth = lbItem.Texture.Width;
            int textureYPosition = 0;

            if (lbItem.Texture.Height > LineHeight)
            {
                double scaleRatio = textureHeight / (double)LineHeight;
                textureHeight = LineHeight;
                textureWidth = (int)(textureWidth / scaleRatio);
            }
            else
            {
                textureYPosition = (LineHeight - textureHeight) / 2;
            }

            DrawTexture(lbItem.Texture,
                new Rectangle(x, y + textureYPosition,
                textureWidth, textureHeight), Color.White);

            x += textureWidth + ITEM_TEXT_TEXTURE_MARGIN;
        }

        x += lbItem.TextXPadding;

        var tag = TagFromItem(index);
        if (tag.Description == null)
        {
            DrawStringWithShadow(tag.Text, FontIndex, new Vector2(x, y), UISettings.ActiveSettings.AltColor);
        }
        else
        {
            Color descriptionColor = tag.DescriptionColor ?? UISettings.ActiveSettings.SubtleTextColor;
            string text = tag.Text + " ";
            int width = (int)Renderer.MeasureString(text, FontIndex).X;
            DrawStringWithShadow(text, FontIndex, new Vector2(x, y), UISettings.ActiveSettings.AltColor);
            DrawStringWithShadow(tag.DescriptionLines[0], FontIndex, new Vector2(x + width, y), descriptionColor);
            for (int i = 1; i < tag.DescriptionLines.Count; i++)
            {
                DrawStringWithShadow(tag.DescriptionLines[i], FontIndex, new Vector2(x, y + (i * LineHeight)), descriptionColor);
            }
        }
    }
}

public enum ScriptSortMode
{
    ID,
    Name,
    Color,
    ColorThenName,
}

/// <summary>
/// A window that allows the user to edit map scripts.
/// </summary>
public class ScriptsWindow : INItializableWindow, IOpenable
{
    public ScriptsWindow(WindowManager windowManager, Map map, EditorState editorState,
        INotificationManager notificationManager, ICursorActionTarget cursorActionTarget, ReferenceListWindow referenceListWindow) : base(windowManager)
    {
        this.map = map;
        this.referenceListWindow = referenceListWindow;
        this.editorState = editorState ?? throw new ArgumentNullException(nameof(editorState));
        this.notificationManager = notificationManager ?? throw new ArgumentNullException(nameof(notificationManager));
        this.cursorActionTarget = cursorActionTarget;
        selectCellCursorAction = new SelectCellCursorAction(cursorActionTarget);
    }

    private readonly Map map;
    private readonly ReferenceListWindow referenceListWindow;
    private readonly EditorState editorState;
    private readonly INotificationManager notificationManager;
    private readonly ICursorActionTarget cursorActionTarget;
    private SelectCellCursorAction selectCellCursorAction;

    private EditorListBox lbScriptTypes;
    private EditorSuggestionTextBox tbFilter;
    private EditorTextBox tbName;
    private ScriptActionListBox lbActions;
    private EditorPopUpSelector selTypeOfAction;
    private XNALabel lblParameterDescription;
    private EditorNumberTextBox tbParameterValue;
    private MenuButton btnEditorPresetValues;
    private EditorButton btnEditorPresetValuesWindow;
    private EditorButton btnGoToTarget;
    private XNALabel lblActionDescriptionValue;
    private XNADropDown ddScriptColor;
    private XNALabel lblSelectedScript;
    private XNALabel lblScriptColor;
    private LinkedValueContextMenu linkedValueContextMenu;

    private SelectScriptActionWindow selectScriptActionWindow;
    private SelectScriptActionPresetOptionWindow selectScriptActionPresetOptionWindow;
    private EditorContextMenu actionListContextMenu;

    private SelectBuildingTargetWindow selectBuildingTargetWindow;
    private SelectAnimationWindow selectAnimationWindow;
    private SelectScriptWindow selectMainScriptWindow;

    private Script editedScript;

    private bool isAddingAction = false;
    private int insertIndex = -1;

    private ScriptSortMode _scriptSortMode = ScriptSortMode.Name;
    private ScriptSortMode ScriptSortMode
    {
        get => _scriptSortMode;
        set
        {
            if (value != _scriptSortMode)
            {
                _scriptSortMode = value;                    
            }
            RefreshListAndFollowSelection();
        }
    }

    public override void Initialize()
    {
        Name = nameof(ScriptsWindow);
        base.Initialize();

        lbScriptTypes = FindChild<EditorListBox>(nameof(lbScriptTypes));
        tbFilter = FindChild<EditorSuggestionTextBox>(nameof(tbFilter));            
        tbName = FindChild<EditorTextBox>(nameof(tbName));
        lbActions = FindChild<ScriptActionListBox>(nameof(lbActions));
        selTypeOfAction = FindChild<EditorPopUpSelector>(nameof(selTypeOfAction));
        lblParameterDescription = FindChild<XNALabel>(nameof(lblParameterDescription));
        tbParameterValue = FindChild<EditorNumberTextBox>(nameof(tbParameterValue));
        btnEditorPresetValues = FindChild<MenuButton>(nameof(btnEditorPresetValues));
        btnEditorPresetValuesWindow = FindChild<EditorButton>(nameof(btnEditorPresetValuesWindow));
        btnGoToTarget = FindChild<EditorButton>(nameof(btnGoToTarget));
        lblActionDescriptionValue = FindChild<XNALabel>(nameof(lblActionDescriptionValue));
        ddScriptColor = FindChild<XNADropDown>(nameof(ddScriptColor));
        lblSelectedScript = FindChild<XNALabel>(nameof(lblSelectedScript));
        lblScriptColor = FindChild<XNALabel>(nameof(lblScriptColor));

        ddScriptColor.AddItem(Translate(this, "HouseColor", "House Color"));
        UIHelpers.AddColorOptionsToDropDown(Script.SupportedColors, ddScriptColor);

        tbFilter.TextChanged += TbFilter_TextChanged;

        var presetValuesContextMenu = new EditorContextMenu(WindowManager);
        presetValuesContextMenu.Width = 250;
        btnEditorPresetValues.ContextMenu = presetValuesContextMenu;
        btnEditorPresetValues.ContextMenu.OptionSelected += ContextMenu_OptionSelected;
        btnEditorPresetValues.LeftClick += BtnEditorPresetValues_LeftClick;

        btnEditorPresetValuesWindow.LeftClick += BtnEditorPresetValuesWindow_LeftClick;
        btnEditorPresetValuesWindow.Disable();

        btnGoToTarget.LeftClick += BtnGoToTarget_LeftClick;
        btnGoToTarget.AllowClick = false;

        tbName.TextChanged += TbName_TextChanged;
        tbParameterValue.TextChanged += TbParameterValue_TextChanged;
        tbParameterValue.MouseScrolled += TbParameterValue_MouseScrolled;
        lbScriptTypes.SelectedIndexChanged += LbScriptTypes_SelectedIndexChanged;
        lbActions.SelectedIndexChanged += LbActions_SelectedIndexChanged;

        var sortContextMenu = new EditorContextMenu(WindowManager);
        sortContextMenu.Name = nameof(sortContextMenu);
        sortContextMenu.AddItem(Translate(this, "SortByID", "Sort by ID"), () => ScriptSortMode = ScriptSortMode.ID);
        sortContextMenu.AddItem(Translate(this, "SortByName", "Sort by Name"), () => ScriptSortMode = ScriptSortMode.Name);
        sortContextMenu.AddItem(Translate(this, "SortByColor", "Sort by Color"), () => ScriptSortMode = ScriptSortMode.Color);
        sortContextMenu.AddItem(Translate(this, "SortByColorName", "Sort by Color, then by Name"), () => ScriptSortMode = ScriptSortMode.ColorThenName);
        sortContextMenu.Width = (int)Renderer.MeasureString(sortContextMenu.Items[^1].Text, sortContextMenu.FontIndex).X + Constants.UIEmptySideSpace * 2;
        AddChild(sortContextMenu);

        FindChild<EditorButton>("btnSortOptions").LeftClick += (s, e) => sortContextMenu.Open(GetCursorPoint());

        var scriptContextMenu = new EditorContextMenu(WindowManager);
        scriptContextMenu.Name = nameof(scriptContextMenu);
        scriptContextMenu.AddItem(Translate(this, "ViewReferences", "View References"), ShowScriptReferences, null, () => !IsMultiSelection());
        scriptContextMenu.AddItem(Translate(this, "CloneToNextWaypoint", "Clone to Next Waypoint"), () => CloneScript(isLinkedCopy: false, useNextWaypoint: true), null, () => !IsMultiSelection());
        scriptContextMenu.AddItem(Translate(this, "CreateLinkedCopy", "Create Linked Copy"), () => CloneScript(isLinkedCopy: true, useNextWaypoint: false), null, () => !IsMultiSelection());
        scriptContextMenu.AddItem(Translate(this, "LinkedCopyToNextWaypoint", "Linked Copy to Next Waypoint"), () => CloneScript(isLinkedCopy: true, useNextWaypoint: true), null, () => !IsMultiSelection());
        scriptContextMenu.AddItem(Translate(this, "LinkTo", "Link to..."), () => selectMainScriptWindow.Open(editedScript.LinkedMain));
        scriptContextMenu.AddItem(Translate(this, "GoToMain", "Go to Main Script"), () => SelectScript(editedScript.LinkedMain, reveal: true), null, () => !IsMultiSelection() && editedScript.LinkedMain != null);
        scriptContextMenu.AddItem(Translate(this, "Unlink", "Unlink"), UnlinkSelectedScripts, null, () => GetSelectedScripts().Exists(script => script.LinkedMain != null));
        int maxTextWidth = (int)scriptContextMenu.Items.Max(item => Renderer.MeasureString(item.Text, scriptContextMenu.FontIndex).X);
        scriptContextMenu.Width = Math.Max(lbScriptTypes.Width, maxTextWidth + Constants.UIEmptySideSpace * 2);
        AddChild(scriptContextMenu);

        linkedValueContextMenu = new LinkedValueContextMenu(WindowManager);
        linkedValueContextMenu.Name = nameof(linkedValueContextMenu);
        AddChild(linkedValueContextMenu);

        lblScriptColor.RightClick += (_, _) => OpenColorContextMenu();
        ddScriptColor.RightClick += (_, _) => OpenColorContextMenu();
        lblParameterDescription.RightClick += (_, _) => OpenParameterContextMenu();
        tbParameterValue.RightClick += (_, _) => OpenParameterContextMenu();

        lbScriptTypes.AllowMultiSelect = true;
        lbScriptTypes.AllowRightClickUnselect = false;
        lbScriptTypes.RightClick += (s, e) =>
        {
            lbScriptTypes.SelectHoveredItem();
            if (editedScript != null)
                scriptContextMenu.Open(GetCursorPoint());
        };

        selectScriptActionWindow = new SelectScriptActionWindow(WindowManager, map.EditorConfig);
        var selectScriptActionDarkeningPanel = DarkeningPanel.InitializeAndAddToParentControlWithChild(WindowManager, Parent, selectScriptActionWindow);
        selectScriptActionDarkeningPanel.Hidden += SelectScriptActionDarkeningPanel_Hidden;

        selectScriptActionPresetOptionWindow = new SelectScriptActionPresetOptionWindow(WindowManager, map);
        var selectScriptActionPresetDarkeningPanel = DarkeningPanel.InitializeAndAddToParentControlWithChild(WindowManager, Parent, selectScriptActionPresetOptionWindow);
        selectScriptActionPresetDarkeningPanel.Hidden += SelectScriptActionPresetDarkeningPanel_Hidden;

        selectBuildingTargetWindow = new SelectBuildingTargetWindow(WindowManager, map);
        var buildingTargetWindowDarkeningPanel = DarkeningPanel.InitializeAndAddToParentControlWithChild(WindowManager, Parent, selectBuildingTargetWindow);
        buildingTargetWindowDarkeningPanel.Hidden += BuildingTargetWindowDarkeningPanel_Hidden;

        selectAnimationWindow = new SelectAnimationWindow(WindowManager, map);
        selectAnimationWindow.IncludeNone = false;
        var animationWindowDarkeningPanel = DarkeningPanel.InitializeAndAddToParentControlWithChild(WindowManager, Parent, selectAnimationWindow);
        animationWindowDarkeningPanel.Hidden += AnimationWindowDarkeningPanel_Hidden;

        selectMainScriptWindow = new SelectScriptWindow(WindowManager, map);
        var selectMainScriptDarkeningPanel = DarkeningPanel.InitializeAndAddToParentControlWithChild(WindowManager, Parent, selectMainScriptWindow);
        selectMainScriptDarkeningPanel.Hidden += SelectMainScriptDarkeningPanel_Hidden;

        selTypeOfAction.MouseLeftDown += SelTypeOfAction_MouseLeftDown;

        FindChild<EditorButton>("btnAddScript").LeftClick += BtnAddScript_LeftClick;
        FindChild<EditorButton>("btnDeleteScript").LeftClick += BtnDeleteScript_LeftClick;
        FindChild<EditorButton>("btnCloneScript").LeftClick += (_, _) => CloneScript(isLinkedCopy: false, useNextWaypoint: Keyboard.IsShiftHeldDown());
        FindChild<EditorButton>("btnCreateLinkedCopy").LeftClick += (_, _) => CloneScript(isLinkedCopy: true, useNextWaypoint: Keyboard.IsShiftHeldDown());
        FindChild<EditorButton>("btnAddAction").LeftClick += BtnAddAction_LeftClick;
        FindChild<EditorButton>("btnDeleteAction").LeftClick += BtnDeleteAction_LeftClick;
        FindChild<EditorButton>("btnInsertAction").LeftClick += (_, _) => InsertAction();
        FindChild<EditorButton>("btnCloneAction").LeftClick += (_, _) => CloneAction();
        FindChild<EditorButton>("btnMoveUp").LeftClick += (_, _) => MoveActionUp();
        FindChild<EditorButton>("btnMoveDown").LeftClick += (_, _) => MoveActionDown();

        selectCellCursorAction.CellSelected += SelectCellCursorAction_CellSelected;

        actionListContextMenu = new EditorContextMenu(WindowManager);
        actionListContextMenu.Name = nameof(actionListContextMenu);
        actionListContextMenu.Width = 180;
        actionListContextMenu.AddItem(Translate(this, "MoveUp", "Move Up"), MoveActionUp, () => editedScript != null && lbActions.SelectedItem != null && lbActions.SelectedIndex > 0);
        actionListContextMenu.AddItem(Translate(this, "MoveDown", "Move Down"), MoveActionDown, () => editedScript != null && lbActions.SelectedItem != null && lbActions.SelectedIndex < lbActions.Items.Count - 1);
        actionListContextMenu.AddItem(Translate(this, "CloneAction", "Clone Action"), CloneAction, () => editedScript != null && lbActions.SelectedItem != null);
        actionListContextMenu.AddItem(Translate(this, "InsertNewAction", "Insert New Action Here"), InsertAction, () => editedScript != null && lbActions.SelectedItem != null);
        actionListContextMenu.AddItem(Translate(this, "DeleteAction", "Delete Action"), DeleteAction, () => editedScript != null && lbActions.SelectedItem != null);
        actionListContextMenu.AddItem(Translate("LinkedCopies.ResetToMain", "Use Value of Main"), ResetParameterToMain, IsSelectedParameterOverridden, () => editedScript.LinkedMain != null);
        actionListContextMenu.AddItem(Translate("LinkedCopies.ApplyToMain", "Apply Value to Main"), ApplyParameterToMain, IsSelectedParameterOverridden, () => editedScript.LinkedMain != null);
        AddChild(actionListContextMenu);

        lbActions.AllowRightClickUnselect = false;
        lbActions.RightClick += (s, e) => { if (editedScript != null) { lbActions.SelectedIndex = lbActions.HoveredIndex; actionListContextMenu.Open(GetCursorPoint()); } };

        map.ScriptingChanged += Map_ScriptingChanged;
    }

    private void AnimationWindowDarkeningPanel_Hidden(object sender, EventArgs e)
    {
        if (editedScript == null || lbActions.SelectedItem == null)
            return;

        if (selectAnimationWindow.SelectedObject != null)
        {
            SetSelectedActionArgument(selectAnimationWindow.SelectedObject.Index);
            RefreshParameterEntryText();
        }
    }

    private void BuildingTargetWindowDarkeningPanel_Hidden(object sender, EventArgs e)
    {
        if (editedScript == null || lbActions.SelectedItem == null)
            return;

        if (selectBuildingTargetWindow.SelectedObject > -1)
        {
            tbParameterValue.Text = GetBuildingWithPropertyText(selectBuildingTargetWindow.SelectedObject, selectBuildingTargetWindow.Property);
        }
    }

    private void MoveActionUp()
    {
        if (editedScript == null || lbActions.SelectedItem == null || lbActions.SelectedIndex <= 0)
            return;

        EditActionList(() =>
        {
            int viewTop = lbActions.ViewTop;
            editedScript.Actions.Swap(lbActions.SelectedIndex - 1, lbActions.SelectedIndex);
            HandleActionListChanged();
            lbActions.SelectedIndex--;
            lbActions.ViewTop = viewTop;
        });
    }

    private void MoveActionDown()
    {
        if (editedScript == null || lbActions.SelectedItem == null || lbActions.SelectedIndex >= editedScript.Actions.Count - 1)
            return;

        EditActionList(() =>
        {
            int viewTop = lbActions.ViewTop;
            editedScript.Actions.Swap(lbActions.SelectedIndex, lbActions.SelectedIndex + 1);
            HandleActionListChanged();
            lbActions.SelectedIndex++;
            lbActions.ViewTop = viewTop;
        });
    }

    /// <summary>
    /// Runs an operation that changes which actions the edited script has.
    /// The actions of a linked copy always follow its main script, so it needs to be unlinked first.
    /// </summary>
    private void EditActionList(Action editOperation)
    {
        if (editedScript.LinkedMain == null)
        {
            editOperation();
            return;
        }

        var messageBox = EditorMessageBox.Show(WindowManager,
            Translate(this, "ActionsAreLinked.Title", "Linked copy"),
            string.Format(Translate(this, "ActionsAreLinked.Description", "'{0}' is a linked copy, so its actions follow the main script '{1}'." + Environment.NewLine + Environment.NewLine +
                "To change the actions of all linked copies, change them in the main script." + Environment.NewLine + Environment.NewLine +
                "Do you want to unlink '{0}' and change only its own actions?"),
                editedScript.Name, editedScript.LinkedMain.Name),
            MessageBoxButtons.YesNo);

        messageBox.YesClickedAction = _ =>
        {
            UnlinkScript();

            // The script is unselected if the list filter hides it
            if (editedScript != null)
                editOperation();
        };
    }

    private void HandleActionListChanged()
    {
        ScriptLinks.SyncCopies(map.Scripts, editedScript);
        EditScript(editedScript);
    }

    private void SetSelectedActionArgument(int argument)
    {
        ScriptLinks.SetArgument(map.Scripts, editedScript, editedScript.Actions[lbActions.SelectedIndex], argument);
        RefreshSelectedActionText();
    }

    private void RefreshSelectedActionText()
    {
        ScriptActionEntry entry = editedScript.Actions[lbActions.SelectedIndex];
        (string text, string description) = GetActionEntryText(lbActions.SelectedIndex, entry);
        lbActions.UpdateItemTag(lbActions.SelectedIndex, text, description);
        lbActions.TagFromItem(lbActions.SelectedIndex).DescriptionColor = GetActionDescriptionColor(entry);
        lblParameterDescription.TextColor = LinkedValueContextMenu.GetLabelColor(editedScript.LinkedMain != null, entry.IsArgumentOverridden);
    }

    private static Color? GetActionDescriptionColor(ScriptActionEntry entry) =>
        entry.IsArgumentOverridden ? LinkedValueContextMenu.OverriddenValueColor : null;

    private void CloneAction()
    {
        if (editedScript == null || lbActions.SelectedItem == null)
            return;

        EditActionList(CloneSelectedAction);
    }

    private void CloneSelectedAction()
    {
        int viewTop = lbActions.ViewTop;
        int index = lbActions.SelectedIndex + 1;

        var clonedEntry = editedScript.Actions[lbActions.SelectedIndex].Clone();

        // Smart script action cloning
        if (UserSettings.Instance.SmartScriptActionCloning || Keyboard.IsShiftHeldDown() || Keyboard.IsAltHeldDown())
        {
            var scriptActionType = map.EditorConfig.ScriptActions.GetValueOrDefault(clonedEntry.Action);

            if (scriptActionType != null && scriptActionType.ParamType == TriggerParamType.Waypoint)
            {
                int indexOffset = Keyboard.IsAltHeldDown() ? -1 : 1;

                if (map.Waypoints.Exists(wp => wp.Identifier == clonedEntry.Argument + indexOffset))
                {
                    clonedEntry.Argument = clonedEntry.Argument + indexOffset;
                }
            }
        }

        editedScript.Actions.Insert(index, clonedEntry);
        HandleActionListChanged();
        lbActions.SelectedIndex = index;
        lbActions.ViewTop = viewTop;
    }

    private void InsertAction()
    {
        if (editedScript == null || lbActions.SelectedItem == null)
            return;

        EditActionList(() =>
        {
            isAddingAction = true;
            insertIndex = lbActions.SelectedIndex;
            selectScriptActionWindow.Open(null);
        });
    }

    private void DeleteAction()
    {
        if (editedScript == null || lbActions.SelectedItem == null)
            return;

        EditActionList(() =>
        {
            int copyCount = ScriptLinks.GetCopies(map.Scripts, editedScript).Count;

            if (copyCount == 0 || Keyboard.IsShiftHeldDown())
            {
                DeleteSelectedAction();
                return;
            }

            var messageBox = EditorMessageBox.Show(WindowManager,
                Translate(this, "DeleteLinkedAction.Title", "Confirm"),
                string.Format(Translate(this, "DeleteLinkedAction.Description", "This also deletes the action from all linked copies of '{0}' (number of copies: {1})." + Environment.NewLine + Environment.NewLine +
                    "Are you sure you wish to delete the action?" + Environment.NewLine + Environment.NewLine +
                    "(You can hold Shift to skip this confirmation dialog.)"),
                    editedScript.Name, copyCount),
                MessageBoxButtons.YesNo);
            messageBox.YesClickedAction = _ => DeleteSelectedAction();
        });
    }

    private void DeleteSelectedAction()
    {
        if (editedScript == null || lbActions.SelectedItem == null)
            return;

        int viewTop = lbActions.ViewTop;
        editedScript.Actions.RemoveAt(lbActions.SelectedIndex);
        HandleActionListChanged();
        lbActions.ViewTop = viewTop;
    }

    private void SelectCellCursorAction_CellSelected(object sender, Point2D e)
    {
        tbParameterValue.Text = ((e.Y * 1000) + e.X).ToString(CultureInfo.InvariantCulture);
    }

    private void BtnEditorPresetValues_LeftClick(object sender, EventArgs e)
    {
        if (editedScript == null)
            return;

        if (lbActions.SelectedItem == null)
            return;

        ScriptActionEntry entry = editedScript.Actions[lbActions.SelectedIndex];
        ScriptAction action = map.EditorConfig.ScriptActions.GetValueOrDefault(entry.Action);

        if (action == null)
            return;

        if (action.ParamType == TriggerParamType.Cell)
        {
            editorState.CursorAction = selectCellCursorAction;
            notificationManager.AddNotification(Translate(this, "SelectCell", "Select a cell from the map."));
        }
        else if (action.ParamType == TriggerParamType.BuildingWithProperty)
        {
            var (index, property) = SplitBuildingWithProperty(entry.Argument);
            selectBuildingTargetWindow.Open(index, property);
        }
        else if (action.ParamType == TriggerParamType.Animation)
        {
            var animType = entry.Argument > -1 && entry.Argument < map.Rules.AnimTypes.Count ? map.Rules.AnimTypes[entry.Argument] : null;
            selectAnimationWindow.Open(animType);
        }
    }

    private void BtnEditorPresetValuesWindow_LeftClick(object sender, EventArgs e)
    {
        if (editedScript == null)
            return;

        if (lbActions.SelectedItem == null)
            return;

        var item = selectScriptActionPresetOptionWindow.GetMatchingItem(tbParameterValue.Text);
        selectScriptActionPresetOptionWindow.Open(item);
    }

    private static bool IsGoToTargetSupported(ScriptAction action) =>
        action != null && (action.ParamType == TriggerParamType.Waypoint || action.ParamType == TriggerParamType.Cell);

    private void BtnGoToTarget_LeftClick(object sender, EventArgs e)
    {
        if (editedScript == null || lbActions.SelectedItem == null)
            return;

        ScriptActionEntry entry = editedScript.Actions[lbActions.SelectedIndex];
        ScriptAction action = map.EditorConfig.ScriptActions.GetValueOrDefault(entry.Action);

        if (action == null)
            return;

        if (action.ParamType == TriggerParamType.Waypoint)
        {
            Waypoint waypoint = map.Waypoints.Find(wp => wp.Identifier == entry.Argument);
            if (waypoint == null)
            {
                notificationManager.AddNotification(string.Format(Translate(this, "WaypointNotFound",
                    "Waypoint {0} does not exist on the map."), entry.Argument));
                return;
            }

            cursorActionTarget.Camera.CenterOnCell(waypoint.Position);
        }
        else if (action.ParamType == TriggerParamType.Cell)
        {
            // Cell arguments are written as Y * 1000 + X
            var cellCoords = new Point2D(entry.Argument % 1000, entry.Argument / 1000);
            if (map.GetTile(cellCoords) == null)
            {
                notificationManager.AddNotification(string.Format(Translate(this, "CellNotFound",
                    "Cell {0} is not on the map."), entry.Argument));
                return;
            }

            cursorActionTarget.Camera.CenterOnCell(cellCoords);
        }
    }

    private void ShowScriptReferences()
    {
        if (editedScript == null)
            return;

        var referringLocalTeamTypes = map.TeamTypes.FindAll(tt => tt.Script == editedScript);
        var referringGlobalTeamTypes = map.Rules.TeamTypes.FindAll(tt => tt.Script != null && tt.Script.ININame == editedScript.ININame);

        if (referringLocalTeamTypes.Count == 0 && referringGlobalTeamTypes.Count == 0)
        {
            EditorMessageBox.Show(WindowManager,
                Translate(this, "NoReferencesFound.Title", "No references found"),
                string.Format(Translate(this, "NoReferencesFound.Description",
                    "The selected Script \"{0}\" ({1}) is not used by any TeamTypes, either local (map) or global (AI.ini)."),
                    editedScript.Name, editedScript.ININame),
                MessageBoxButtons.OK);

            return;
        }

        string localTeamTypeFormat = Translate("ReferenceListWindow.LocalTeamType", "Local TeamType \"{0}\" ({1})");
        string globalTeamTypeFormat = Translate("ReferenceListWindow.GlobalTeamType", "Global TeamType \"{0}\" ({1})");
        var references = new List<(string Text, object Target)>();
        foreach (var teamType in referringLocalTeamTypes)
            references.Add((string.Format(localTeamTypeFormat, teamType.Name, teamType.ININame), teamType));

        foreach (var teamType in referringGlobalTeamTypes)
            references.Add((string.Format(globalTeamTypeFormat, teamType.Name, teamType.ININame), null));

        referenceListWindow.Open(Translate("ReferenceListWindow.SourceType.Script", "Script"), editedScript.Name, references);
    }

    private void BtnAddScript_LeftClick(object sender, EventArgs e)
    {
        var newScript = new Script(map.GetNewUniqueInternalId()) { Name = "New script" };
        map.Scripts.Add(newScript);
        ListScripts();
        SelectScriptForNaming(newScript);
    }

    /// <summary>
    /// Selects a new script and its name, so that the user can enter another name.
    /// </summary>
    public void SelectScriptForNaming(Script script)
    {
        SelectScript(script, reveal: true);
        WindowManager.SelectedControl = tbName;
        tbName.SetSelection(0, tbName.Text.Length);
    }

    private void BtnDeleteScript_LeftClick(object sender, EventArgs e)
    {
        if (editedScript == null)
            return;

        if (Keyboard.IsShiftHeldDown())
        {
            DeleteScript();
        }
        else
        {
            string description = string.Format(Translate(this, "DeleteConfirm.Description", "Are you sure you wish to delete '{0}'?" + Environment.NewLine + Environment.NewLine +
                "You'll need to manually fix any TeamTypes using the Script." + Environment.NewLine + Environment.NewLine +
                "(You can hold Shift to skip this confirmation dialog.)"),
                editedScript.Name);

            List<Script> copies = ScriptLinks.GetCopies(map.Scripts, editedScript);
            if (copies.Count > 0)
            {
                description += Environment.NewLine + Environment.NewLine +
                    string.Format(Translate("LinkedCopies.DeleteMain", "Its linked copies stay (number of copies: {0}). '{1}' becomes their new main."), copies.Count, copies[0].Name);
            }

            var messageBox = EditorMessageBox.Show(WindowManager,
                Translate(this, "DeleteConfirm.Title", "Confirm"),
                description,
                MessageBoxButtons.YesNo);
            messageBox.YesClickedAction = _ => DeleteScript();
        }
    }

    private void DeleteScript()
    {
        if (lbScriptTypes.SelectedItem == null)
            return;

        map.RemoveScript((Script)lbScriptTypes.SelectedItem.Tag);
        map.TeamTypes.ForEach(tt =>
        {
            if (tt.Script == editedScript)
                tt.Script = null;
        });
        ListScripts();
        RefreshSelectedScript();
    }

    /// <param name="useNextWaypoint">Whether the new script uses the next waypoint of the map
    /// instead of the waypoint that the edited script uses.</param>
    private void CloneScript(bool isLinkedCopy, bool useNextWaypoint)
    {
        if (editedScript == null)
            return;

        Waypoint nextWaypoint = null;
        int[] usedWaypoints = editedScript.Actions.Where(IsWaypointAction).Select(entry => entry.Argument).Distinct().ToArray();

        if (useNextWaypoint)
        {
            if (usedWaypoints.Length != 1)
            {
                notificationManager.AddNotification(string.Format(Translate(this, "NoSingleWaypoint",
                    "'{0}' cannot be cloned to the next waypoint, because it does not use exactly one waypoint."), editedScript.Name));
                return;
            }

            nextWaypoint = map.Waypoints.Where(waypoint => waypoint.Identifier > usedWaypoints[0]).MinBy(waypoint => waypoint.Identifier);

            if (nextWaypoint == null)
            {
                notificationManager.AddNotification(string.Format(Translate(this, "NoNextWaypoint",
                    "'{0}' cannot be cloned to the next waypoint, because the map has no waypoint above {1}."), editedScript.Name, usedWaypoints[0]));
                return;
            }
        }

        string iniName = map.GetNewUniqueInternalId();
        Script newScript = isLinkedCopy ? ScriptLinks.CreateCopy(editedScript, iniName) : editedScript.Clone(iniName);

        if (useNextWaypoint)
        {
            newScript.Name = Helpers.GetNameForClone(editedScript.Name, usedWaypoints[0], nextWaypoint.Identifier);

            foreach (ScriptActionEntry entry in newScript.Actions.Where(IsWaypointAction))
                ScriptLinks.SetArgument(map.Scripts, newScript, entry, nextWaypoint.Identifier);
        }

        map.Scripts.Add(newScript);
        ListScripts();
        SelectScript(newScript, reveal: true);
    }

    private bool IsWaypointAction(ScriptActionEntry entry) => GetScriptAction(entry.Action)?.ParamType == TriggerParamType.Waypoint;

    private List<Script> GetSelectedScripts() => lbScriptTypes.GetSelectedItems().ConvertAll(item => (Script)item.Tag);

    private bool IsMultiSelection() => lbScriptTypes.GetSelectedItems().Count > 1;

    private void UnlinkScript()
    {
        ScriptLinks.Unlink(editedScript);
        RefreshLinks();
    }

    private void UnlinkSelectedScripts()
    {
        GetSelectedScripts().ForEach(ScriptLinks.Unlink);
        RefreshLinks();
    }

    /// <summary>
    /// Refreshes the window after the links of the edited script have changed.
    /// </summary>
    private void RefreshLinks()
    {
        RefreshScriptingData();
        EditScript(editedScript);
    }

    private void SelectMainScriptDarkeningPanel_Hidden(object sender, EventArgs e)
    {
        Script selectedScript = selectMainScriptWindow.SelectedObject;

        if (editedScript == null || selectedScript == null)
            return;

        // The main script of a linked copy cannot be a linked copy itself
        Script main = selectedScript.LinkedMain ?? selectedScript;

        List<Script> selectedScripts = GetSelectedScripts();
        bool isOnlyMainSelected = selectedScripts.TrueForAll(script => script == main);

        if (isOnlyMainSelected || !map.Scripts.Contains(main))
        {
            EditorMessageBox.Show(WindowManager,
                Translate(this, "CannotLink.Title", "Cannot link script"),
                string.Format(Translate(this, "CannotLink.Description", "'{0}' cannot be linked to '{1}'." + Environment.NewLine + Environment.NewLine +
                    "A script can only be linked to another script of the map that is not one of its own linked copies."),
                    editedScript.Name, selectedScript.Name),
                MessageBoxButtons.OK);

            return;
        }

        List<Script> scriptsToLink = selectedScripts.FindAll(script => script != main && script.LinkedMain != main);
        string[] namesWithDifferentActions = scriptsToLink.Where(script => !ScriptLinks.HasSameActions(script, main)).Select(script => script.Name).ToArray();
        string[] namesOfCopies = map.Scripts.Where(script => scriptsToLink.Contains(script.LinkedMain) && !scriptsToLink.Contains(script)).Select(script => script.Name).ToArray();

        if (namesWithDifferentActions.Length == 0 && namesOfCopies.Length == 0)
        {
            LinkScripts(scriptsToLink, main);
            return;
        }

        string description = string.Empty;

        if (namesWithDifferentActions.Length > 0)
        {
            description = string.Format(Translate(this, "ConfirmLink.DifferentActions", "These scripts have different actions than '{0}': {1}" + Environment.NewLine +
                "They will get the actions of '{0}', but keep their own values for the actions that both have."),
                main.Name, UIHelpers.GetNameList(namesWithDifferentActions)) + Environment.NewLine + Environment.NewLine;
        }

        if (namesOfCopies.Length > 0)
        {
            description += string.Format(Translate(this, "ConfirmLink.HasCopies", "These linked copies will also be linked to '{0}': {1}"),
                main.Name, UIHelpers.GetNameList(namesOfCopies)) + Environment.NewLine + Environment.NewLine;
        }

        var messageBox = EditorMessageBox.Show(WindowManager,
            Translate(this, "ConfirmLink.Title", "Confirm"),
            description + string.Format(Translate(this, "ConfirmLink.Question", "Do you want to link to '{0}'? Number of scripts: {1}"), main.Name, scriptsToLink.Count + namesOfCopies.Length),
            MessageBoxButtons.YesNo);
        messageBox.YesClickedAction = _ => LinkScripts(scriptsToLink, main);
    }

    private void LinkScripts(List<Script> scriptsToLink, Script main)
    {
        scriptsToLink.ForEach(script => ScriptLinks.LinkWithCopies(map.Scripts, script, main));
        RefreshLinks();
    }

    private void OpenColorContextMenu()
    {
        if (editedScript?.LinkedMain == null)
            return;

        linkedValueContextMenu.Open(GetCursorPoint(), editedScript.IsColorOverridden,
            () =>
            {
                ScriptLinks.ResetColor(editedScript);
                RefreshLinks();
            },
            () =>
            {
                ScriptLinks.ApplyColorToMain(map.Scripts, editedScript);
                RefreshLinks();
            });
    }

    private void OpenParameterContextMenu()
    {
        if (editedScript?.LinkedMain == null || lbActions.SelectedItem == null)
            return;

        linkedValueContextMenu.Open(GetCursorPoint(), IsSelectedParameterOverridden(), ResetParameterToMain, ApplyParameterToMain);
    }

    private bool IsSelectedParameterOverridden() =>
        editedScript != null && lbActions.SelectedItem != null && editedScript.Actions[lbActions.SelectedIndex].IsArgumentOverridden;

    private void ResetParameterToMain()
    {
        ScriptLinks.ResetArgument(editedScript.Actions[lbActions.SelectedIndex]);
        RefreshSelectedActionText();
        LbActions_SelectedIndexChanged(this, EventArgs.Empty);
    }

    private void ApplyParameterToMain()
    {
        ScriptLinks.ApplyArgumentToMain(map.Scripts, editedScript, editedScript.Actions[lbActions.SelectedIndex]);
        RefreshSelectedActionText();
    }

    private void BtnAddAction_LeftClick(object sender, EventArgs e)
    {
        if (editedScript == null)
            return;

        EditActionList(() =>
        {
            isAddingAction = true;
            insertIndex = -1;
            selectScriptActionWindow.Open(null);
        });
    }

    private void BtnDeleteAction_LeftClick(object sender, EventArgs e) => DeleteAction();

    private void TbName_TextChanged(object sender, EventArgs e)
    {
        if (editedScript == null)
            return;

        editedScript.Name = tbName.Text;
        lbScriptTypes.SelectedItem.Text = tbName.Text;
    }

    private void TbFilter_TextChanged(object sender, EventArgs e) => RefreshListAndFollowSelection();

    private void DdScriptColor_SelectedIndexChanged(object sender, EventArgs e)
    {
        ScriptLinks.SetColor(map.Scripts, editedScript, ddScriptColor.SelectedIndex < 1 ? null : (string)ddScriptColor.SelectedItem.Tag);
        lbScriptTypes.Items.ForEach(item => item.TextColor = GetScriptColor((Script)item.Tag));
        RefreshLinkInfo();
    }

    private Color GetScriptColor(Script script) => map.GetScriptUIColor(script) ?? lbScriptTypes.DefaultItemColor;

    private void TbParameterValue_TextChanged(object sender, EventArgs e)
    {
        if (lbActions.SelectedItem == null || editedScript == null)
            return;

        SetSelectedActionArgument(tbParameterValue.Value);
    }

    private void TbParameterValue_MouseScrolled(object sender, InputEventArgs e)
    {
        e.Handled = true;

        if (lbActions.SelectedItem == null || editedScript == null)
            return;

        ScriptActionEntry entry = editedScript.Actions[lbActions.SelectedIndex];
        SetSelectedActionArgument(Cursor.ScrollWheelValue > 0 ? entry.Argument - 1 : entry.Argument + 1);

        tbParameterValue.TextChanged -= TbParameterValue_TextChanged;
        ScriptAction action = map.EditorConfig.ScriptActions.GetValueOrDefault(entry.Action);
        SetParameterEntryText(entry, action);
        tbParameterValue.TextChanged += TbParameterValue_TextChanged;
    }

    private void ContextMenu_OptionSelected(object sender, ContextMenuItemSelectedEventArgs e)
    {
        if (lbActions.SelectedItem == null || editedScript == null)
        {
            return;
        }

        tbParameterValue.Text = btnEditorPresetValues.ContextMenu.Items[e.ItemIndex].Text;
    }

    private void SelTypeOfAction_MouseLeftDown(object sender, EventArgs e)
    {
        if (lbActions.SelectedItem == null || editedScript == null)
        {
            return;
        }

        ScriptActionEntry entry = editedScript.Actions[lbActions.SelectedIndex];

        ScriptAction scriptAction = map.EditorConfig.ScriptActions.GetValueOrDefault(entry.Action);

        EditActionList(() =>
        {
            isAddingAction = false;
            selectScriptActionWindow.Open(scriptAction);
        });
    }

    private ScriptActionEntry CreateNewScriptActionEntry(int actionId)
    {
        var entry = new ScriptActionEntry(actionId, 0);

        if (UserSettings.Instance.SmartScriptActionDefaultValues)
        {
            var scriptActionType = map.EditorConfig.ScriptActions[actionId];

            switch (scriptActionType.ParamType)
            {
                case TriggerParamType.Quarry:
                    if (editedScript != null)
                    {
                        // Check if the script action already has an attack quarry action. If yes, default to "attack anything".
                        if (editedScript.Actions.Exists(ae =>
                        {
                            var otherScriptActionType = map.EditorConfig.ScriptActions.GetValueOrDefault(actionId);
                            if (otherScriptActionType != null && otherScriptActionType.ParamType == TriggerParamType.Quarry)
                            {
                                return true;
                            }

                            return false;
                        }))
                        {
                            entry.Argument = 1; // QUARRY_ANY (attack anything)
                            break;
                        }

                        // Default to a quarry type existing in the name of the action.
                        for (int i = 0; i < scriptActionType.PresetOptions.Count; i++)
                        {
                            if (editedScript.Name.Contains(scriptActionType.PresetOptions[i].Text, StringComparison.OrdinalIgnoreCase))
                            {
                                entry.Argument = i;
                                break;
                            }
                        }
                    }
                    break;
                case TriggerParamType.Waypoint:
                    Waypoint wp = map.GetFirstUnusedWaypoint();
                    if (wp != null)
                        entry.Argument = wp.Identifier;
                    break;
                default:
                    ScriptActionPresetOption preset = scriptActionType.PresetOptions.Find(p => editedScript.Name.Contains(p.Text, StringComparison.OrdinalIgnoreCase));
                    if (preset != null)
                        entry.Argument = preset.Value;
                    break;
            }
        }

        return entry;
    }

    private void SelectScriptActionDarkeningPanel_Hidden(object sender, EventArgs e)
    {
        if (editedScript == null)
        {
            return;
        }

        if (!isAddingAction && lbActions.SelectedItem == null)
        {
            return;
        }

        if (selectScriptActionWindow.SelectedObject != null)
        {
            if (isAddingAction)
            {
                if (insertIndex > -1 && insertIndex < editedScript.Actions.Count)
                {
                    int viewTop = lbActions.ViewTop;
                    int index = lbActions.SelectedIndex;
                    editedScript.Actions.Insert(index, CreateNewScriptActionEntry(selectScriptActionWindow.SelectedObject.ID));
                    HandleActionListChanged();
                    lbActions.SelectedIndex = index;
                    lbActions.ViewTop = viewTop;
                    insertIndex = -1;
                }
                else
                {
                    editedScript.Actions.Add(CreateNewScriptActionEntry(selectScriptActionWindow.SelectedObject.ID));
                    HandleActionListChanged();
                    lbActions.SelectedIndex = lbActions.Items.Count - 1;
                    lbActions.ScrollToBottom();
                }

                isAddingAction = false;
            }
            else
            {
                ScriptActionEntry entry = editedScript.Actions[lbActions.SelectedIndex];
                ScriptAction newAction = selectScriptActionWindow.SelectedObject;

                // Linked copies can keep their own parameters if they still mean the same, for example when changing Move to Patrol
                bool keepOverrides = GetScriptAction(entry.Action)?.ParamType == newAction.ParamType;

                ScriptLinks.SetAction(map.Scripts, editedScript, entry, newAction.ID, keepOverrides);
                RefreshSelectedActionText();
            }
        }

        LbActions_SelectedIndexChanged(this, EventArgs.Empty);

        // Reduce chance of the user accidentally using buttons to edit scripts after the script action selection window has been hidden
        InputIgnoreTime = TimeSpan.FromSeconds(Constants.UIAccidentalClickPreventionTime);
    }


    private void SelectScriptActionPresetDarkeningPanel_Hidden(object sender, EventArgs e)
    {
        if (lbActions.SelectedItem == null || editedScript == null)
        {
            return;
        }

        if (selectScriptActionPresetOptionWindow.SelectedObject != null)
            tbParameterValue.Text = selectScriptActionPresetOptionWindow.GetSelectedItemText();
    }

    private void RefreshParameterEntryText()
    {
        if (lbActions.SelectedItem == null || editedScript == null)
            return;

        ScriptActionEntry entry = editedScript.Actions[lbActions.SelectedIndex];
        ScriptAction action = map.EditorConfig.ScriptActions.GetValueOrDefault(entry.Action);
        tbParameterValue.TextChanged -= TbParameterValue_TextChanged;
        SetParameterEntryText(entry, action);
        tbParameterValue.TextChanged += TbParameterValue_TextChanged;
    }

    private void LbActions_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (lbActions.SelectedItem == null || editedScript == null)
        {
            selTypeOfAction.Text = string.Empty;
            selTypeOfAction.Tag = null;
            tbParameterValue.Text = string.Empty;
            lblParameterDescription.Text = Translate(this, "ParameterDescriptionText", "Parameter:");
            lblParameterDescription.TextColor = LinkedValueContextMenu.GetLabelColor(false, false);
            lblActionDescriptionValue.Text = string.Empty;
            btnGoToTarget.AllowClick = false;
            return;
        }

        ScriptActionEntry entry = editedScript.Actions[lbActions.SelectedIndex];
        ScriptAction action = map.EditorConfig.ScriptActions.GetValueOrDefault(entry.Action);

        selTypeOfAction.Text = GetActionNameFromIndex(entry.Action);
        btnGoToTarget.AllowClick = IsGoToTargetSupported(action);

        tbParameterValue.TextChanged -= TbParameterValue_TextChanged;
        SetParameterEntryText(entry, action);
        tbParameterValue.TextChanged += TbParameterValue_TextChanged;

        lblParameterDescription.Text = action == null ? 
            Translate(this, "ParameterDescriptionText", "Parameter:") :
            action.ParamDescription + ":";
        lblParameterDescription.TextColor = LinkedValueContextMenu.GetLabelColor(editedScript.LinkedMain != null, entry.IsArgumentOverridden);
        lblActionDescriptionValue.Text = GetActionDescriptionFromIndex(entry.Action);

        string text = null;

        if (action != null && action.UseWindowSelection && action.PresetOptions.Count > 0)
        {
            btnEditorPresetValues.Disable();
            btnEditorPresetValuesWindow.Enable();
            text = selectScriptActionPresetOptionWindow.FillPresetOptions(entry, action);
        }
        else
        {
            btnEditorPresetValues.Enable();
            btnEditorPresetValuesWindow.Disable();
            text = FillPresetContextMenu(entry, action);
        }

        if (text != null)
            tbParameterValue.Text = text;
    }

    private void SetParameterEntryText(ScriptActionEntry scriptActionEntry, ScriptAction action)
    {
        if (action == null)
        {
            tbParameterValue.Value = scriptActionEntry.Argument;
            return;
        }

        if (action.ParamType == TriggerParamType.BuildingWithProperty)
        {
            tbParameterValue.Text = GetBuildingWithPropertyText(scriptActionEntry.Argument);
            return;
        }
        else if (action.ParamType == TriggerParamType.Animation)
        {
            if (scriptActionEntry.Argument > -1 && scriptActionEntry.Argument < map.Rules.AnimTypes.Count)
                tbParameterValue.Text = scriptActionEntry.Argument.ToString(CultureInfo.InvariantCulture) + " - " + map.Rules.AnimTypes[scriptActionEntry.Argument].ININame;
            else
                tbParameterValue.Text = scriptActionEntry.Argument.ToString(CultureInfo.InvariantCulture) + Translate(this, "UnknownAnimation", " - unknown animation");

            return;
        }
        else if (action.ParamType == TriggerParamType.LocalVariable)
        {
            LocalVariable localVariable = map.LocalVariables.Find(lv => lv.Index == scriptActionEntry.Argument);
            if (localVariable != null)
                tbParameterValue.Text = localVariable.Index + " - " + localVariable.Name;

            return;
        }

        int presetIndex = action.PresetOptions.FindIndex(p => p.Value == scriptActionEntry.Argument);

        if (presetIndex > -1)
        {
            tbParameterValue.Text = action.PresetOptions[presetIndex].GetOptionText();
        }
        else
        {
            tbParameterValue.Value = scriptActionEntry.Argument;
        }
    }

    private static Tuple<int, BuildingWithPropertyType> SplitBuildingWithProperty(int argument)
    {
        var property = argument switch
        {
            < (int)BuildingWithPropertyType.HighestThreat => BuildingWithPropertyType.LeastThreat,
            < (int)BuildingWithPropertyType.Nearest => BuildingWithPropertyType.HighestThreat,
            < (int)BuildingWithPropertyType.Farthest => BuildingWithPropertyType.Nearest,
            _ => BuildingWithPropertyType.Farthest,
        };
        return new(argument - (int)property, property);
    }

    private string GetBuildingWithPropertyText(int buildingTypeIndex, BuildingWithPropertyType property)
    {
        string description = property.ToDescription();
        BuildingType buildingType = map.Rules.BuildingTypes.GetElementIfInRange(buildingTypeIndex);
        int value = buildingTypeIndex + (int)property;

        if (buildingType == null)
            return value + Translate(this, "InvalidValue", " - invalid value");

        return value + " - " + buildingType.GetEditorDisplayName() + " (" + description + ")";
    }

    private string GetBuildingWithPropertyText(int argument)
    {
        var (index, property) = SplitBuildingWithProperty(argument);
        return GetBuildingWithPropertyText(index, property);
    }

    private string FillPresetContextMenu(ScriptActionEntry entry, ScriptAction action)
    {
        btnEditorPresetValues.ContextMenu.ClearItems();

        if (action == null)
        {
            return null;
        }

        action.PresetOptions.ForEach(p => btnEditorPresetValues.ContextMenu.AddItem(new XNAContextMenuItem() { Text = p.GetOptionText() }));

        if (action.ParamType == TriggerParamType.LocalVariable)
        {
            for (int i = 0; i < map.LocalVariables.Count; i++)
            {
                btnEditorPresetValues.ContextMenu.AddItem(new XNAContextMenuItem() { Text = i + " - " + map.LocalVariables[i].Name });
            }
        }
        else if (action.ParamType == TriggerParamType.Waypoint)
        {
            foreach (Waypoint waypoint in map.Waypoints)
            {
                btnEditorPresetValues.ContextMenu.AddItem(new XNAContextMenuItem() { Text = waypoint.Identifier.ToString() });
            }
        }
        else if (action.ParamType == TriggerParamType.HouseType)
        {
            foreach (var houseType in map.GetHouseTypes())
            {
                btnEditorPresetValues.ContextMenu.AddItem(new XNAContextMenuItem() { Text = houseType.Index + " " + houseType.ININame, TextColor = Helpers.GetHouseTypeUITextColor(houseType) });
            }
        }
        else if (action.ParamType == TriggerParamType.House)
        {
            foreach (var house in map.GetHouses())
            {
                btnEditorPresetValues.ContextMenu.AddItem(new XNAContextMenuItem() { Text = house.ID + " " + house.ININame, TextColor = Helpers.GetHouseUITextColor(house) });
            }
        }

        var fittingItem = btnEditorPresetValues.ContextMenu.Items.Find(item => item.Text == entry.Argument.ToString());
        if (fittingItem == null)
            fittingItem = btnEditorPresetValues.ContextMenu.Items.Find(item => item.Text.StartsWith(entry.Argument + " "));

        if (fittingItem != null)
            return fittingItem.Text;

        return null;
    }

    private void LbScriptTypes_SelectedIndexChanged(object sender, EventArgs e) => RefreshSelectedScript();

    private void RefreshSelectedScript()
    {
        if (lbScriptTypes.SelectedItem == null)
        {
            lbScriptTypes.SelectedIndex = -1;
            EditScript(null);
            return;
        }

        EditScript((Script)lbScriptTypes.SelectedItem.Tag);
    }

    private void Map_ScriptingChanged(object sender, ScriptingChangedEventArgs e)
    {
        if (Visible && e.AffectsAny(typeof(Script), typeof(TeamType), typeof(LocalVariable), typeof(Trigger), typeof(Tag)))
            AddCallback(RefreshScriptingData);
    }

    /// <summary>
    /// Refreshes the list after its sorting or filter has changed, keeping the edited
    /// element selected and in view. If the filter hides the element, it is unselected.
    /// </summary>
    private void RefreshListAndFollowSelection()
    {
        RefreshScriptingData();
        UIHelpers.CenterSelectedElement(lbScriptTypes);
    }

    private void RefreshScriptingData()
    {
        var script = editedScript;
        if (script != null && !map.Scripts.Contains(script))
            script = null;

        ListScripts();
        SelectScript(script);

        if (lbScriptTypes.SelectedItem == null)
            EditScript(null);
    }

    public void Open()
    {
        ListScripts();

        Show();
    }

    public void SelectScript(Script script, bool reveal = false)
    {
        if (reveal && script != null)
            tbFilter.Text = tbFilter.Suggestion;

        int index = lbScriptTypes.Items.FindIndex(lbi => lbi.Tag == script);

        if (index < 0)
        {
            lbScriptTypes.SelectedIndex = -1;
            return;
        }

        lbScriptTypes.SelectedIndex = index;
        lbScriptTypes.ScrollToSelectedElement();
    }

    private void ListScripts()
    {
        lbScriptTypes.Clear();

        IEnumerable<Script> sortedScripts = map.Scripts;

        bool shouldViewTop = false; // when filtering the scroll bar should update so we use a flag here
        if (tbFilter.Text != string.Empty && tbFilter.Text != tbFilter.Suggestion)
        {
            sortedScripts = sortedScripts.Where(script => script.Name.Contains(tbFilter.Text, StringComparison.CurrentCultureIgnoreCase));
            shouldViewTop = true;
        }

        switch (ScriptSortMode)
        {
            case ScriptSortMode.Color:
                sortedScripts = sortedScripts.OrderBy(script => GetScriptColor(script).ToString()).ThenBy(script => script.ININame);
                break;
            case ScriptSortMode.Name:
                sortedScripts = sortedScripts.OrderBy(script => script.Name).ThenBy(script => script.ININame);
                break;
            case ScriptSortMode.ColorThenName:
                sortedScripts = sortedScripts.OrderBy(script => GetScriptColor(script).ToString()).ThenBy(script => script.Name);
                break;
            case ScriptSortMode.ID:
            default:
                sortedScripts = sortedScripts.OrderBy(script => script.ININame);
                break;
        }

        foreach (var (script, isBelowMain) in UIHelpers.GroupLinkedCopies(sortedScripts.ToList(), script => script.LinkedMain))
        {
            lbScriptTypes.AddItem(new XNAListBoxItem() { 
                Text = script.Name,
                Tag = script,
                TextColor = GetScriptColor(script),
                TextXPadding = isBelowMain ? Constants.UIEmptySideSpace : 0
            });
        }

        if (shouldViewTop)
            lbScriptTypes.TopIndex = 0;
    }

    private void EditScript(Script script)
    {
        editedScript = script;
        ddScriptColor.SelectedIndexChanged -= DdScriptColor_SelectedIndexChanged;

        lbActions.Clear();
        lbActions.ViewTop = 0;
        RefreshLinkInfo();

        if (editedScript == null)
        {
            tbName.Text = string.Empty;
            selTypeOfAction.Text = string.Empty;
            selTypeOfAction.Tag = null;
            tbParameterValue.Text = string.Empty;
            btnEditorPresetValues.ContextMenu.ClearItems();
            lblActionDescriptionValue.Text = string.Empty;
            lblParameterDescription.Text = Translate(this, "ParameterDescriptionText", "Parameter:");
            lblParameterDescription.TextColor = LinkedValueContextMenu.GetLabelColor(false, false);
            ddScriptColor.SelectedIndex = -1;
            btnGoToTarget.AllowClick = false;

            return;
        }

        tbName.Text = editedScript.Name;
        for (int i = 0; i < editedScript.Actions.Count; i++)
        {
            var actionEntry = editedScript.Actions[i];
            (string text, string description) = GetActionEntryText(i, actionEntry);
            lbActions.AddTaggedItem(new ScriptListBoxItemTag(actionEntry, text, description) { DescriptionColor = GetActionDescriptionColor(actionEntry) });
        }

        ddScriptColor.SelectedIndex = ddScriptColor.Items.FindIndex(item => (string)item.Tag == editedScript.EditorColor);
        if (ddScriptColor.SelectedIndex < 0)
            ddScriptColor.SelectedIndex = 0;

        LbActions_SelectedIndexChanged(this, EventArgs.Empty);
        ddScriptColor.SelectedIndexChanged += DdScriptColor_SelectedIndexChanged;
        lbActions.ScrollToSelectedElement();
    }

    /// <summary>
    /// Shows whether the edited script is a linked copy or has linked copies.
    /// </summary>
    private void RefreshLinkInfo()
    {
        lblScriptColor.TextColor = LinkedValueContextMenu.GetLabelColor(editedScript?.LinkedMain != null, editedScript?.IsColorOverridden == true);

        int copyCount = editedScript == null ? 0 : ScriptLinks.GetCopies(map.Scripts, editedScript).Count;

        if (editedScript?.LinkedMain != null)
            lblSelectedScript.Text = string.Format(Translate(this, "SelectedLinkedCopy", "Selected Script (linked copy of {0}):"), editedScript.LinkedMain.Name);
        else if (copyCount > 0)
            lblSelectedScript.Text = string.Format(Translate(this, "SelectedMain", "Selected Script (linked copies: {0}):"), copyCount);
        else
            lblSelectedScript.Text = Translate(this, "SelectedScript", "Selected Script:");
    }

    private (string text, string description) GetActionEntryText(int index, ScriptActionEntry entry)
    {
        string actionEntryText;
        string textDetails = null;

        ScriptAction action = GetScriptAction(entry.Action);
        if (action == null)
        {
            actionEntryText = $"#{index} - Unknown";
            textDetails = $"{entry.Argument.ToString(CultureInfo.InvariantCulture)}";
        }
        else
        {
            actionEntryText = $"#{index} - {action.Name}";
            int presetOptionIndex = action.PresetOptions.FindIndex(presetOption => presetOption.Value == entry.Argument);
            bool hasValidPresetOption = presetOptionIndex > -1;

            switch (action.ParamType)
            {
                case TriggerParamType.BuildingWithProperty:
                    var (buildingTypeIndex, property) = SplitBuildingWithProperty(entry.Argument);
                    string propertyDescription = property.ToDescription();
                    BuildingType buildingType = map.Rules.BuildingTypes.GetElementIfInRange(buildingTypeIndex);

                    if (buildingType != null)
                        textDetails = $"{entry.Argument} - {buildingType.GetEditorDisplayName()} - {propertyDescription}";
                    break;

                case TriggerParamType.LocalVariable:
                    var localVar = map.LocalVariables.GetElementIfInRange(entry.Argument);
                    if (localVar != null)
                        textDetails = $"{localVar.Index} - {localVar.Name}";
                    break;

                case TriggerParamType.HouseType:
                    var houseType = map.Houses.GetElementIfInRange(entry.Argument);
                    if (houseType != null)
                        textDetails = $"{houseType.ID} - {houseType.ININame}";
                    break;

                case TriggerParamType.Animation:
                    var animation = map.Rules.AnimTypes.GetElementIfInRange(entry.Argument);
                    if (animation != null)
                        textDetails = $"{animation.Index} - {animation.ININame}";
                    break;

                case TriggerParamType.Unknown:
                    // special handling: script actions that have no type but still have presets should be handled by showing the preset value
                    // otherwise we'll show no text after the name of the action
                    if (hasValidPresetOption)
                        goto default;

                    textDetails = null;
                    break;

                default:
                    if (hasValidPresetOption)
                        textDetails = $"{presetOptionIndex} - {action.PresetOptions[presetOptionIndex].Text}";
                    else
                        textDetails = $"{entry.Argument.ToString(CultureInfo.InvariantCulture)}";
                    break;
            }
        }

        return (actionEntryText, textDetails);
    }

    private string GetActionNameFromIndex(int index)
    {
        ScriptAction action = GetScriptAction(index);
        if (action == null)
            return index + " Unknown";

        return index + " " + action.Name;
    }

    private string GetActionDescriptionFromIndex(int index)
    {
        ScriptAction action = GetScriptAction(index);
        string description = action == null ? Translate(this, "UnknownScriptAction", "Unknown script action. It has most likely been added with another editor.") : action.Description;

        return Renderer.FixText(description,
            lblActionDescriptionValue.FontIndex,
            lblActionDescriptionValue.Parent.Width - lblActionDescriptionValue.X * 2).Text;
    }

    private ScriptAction GetScriptAction(int index)
    {
        return map.EditorConfig.ScriptActions.GetValueOrDefault(index);
    }
}
