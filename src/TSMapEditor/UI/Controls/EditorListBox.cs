using Microsoft.Xna.Framework;
using Rampastring.XNAUI;
using Rampastring.XNAUI.XNAControls;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TSMapEditor.UI.Controls;

public class EditorListBox : XNAListBox
{
    public EditorListBox(WindowManager windowManager) : base(windowManager)
    {
        SelectedIndexChanged += (_, _) => ResetMultiSelection();
    }

    /// <summary>
    /// If set to true, the user is able to select several items by holding Ctrl or Shift.
    /// <see cref="XNAListBox.SelectedIndex"/> is always the item that was clicked last.
    /// Selecting an item in any other way selects only that item.
    /// </summary>
    public bool AllowMultiSelect { get; set; }

    private readonly HashSet<XNAListBoxItem> multiSelectedItems = new HashSet<XNAListBoxItem>();

    /// <summary>
    /// The item where a selection with Shift starts.
    /// </summary>
    private XNAListBoxItem rangeStartItem;

    private bool isChangingMultiSelection;

    public override void Initialize()
    {
        base.Initialize();

        if (BackgroundTexture.IsEmpty)
        {
            var color = ((CustomUISettings)UISettings.ActiveSettings).ListBoxBackgroundColor;
            BackgroundTexture = AssetLoader.GetSolidUITexture(color);
            PanelBackgroundDrawMode = PanelBackgroundImageDrawMode.STRETCHED;
        }
    }

    /// <summary>
    /// Returns all selected items in the order of the list.
    /// </summary>
    public List<XNAListBoxItem> GetSelectedItems() => Items.FindAll(IsItemSelected);

    private bool IsItemSelected(XNAListBoxItem item) => item == SelectedItem || multiSelectedItems.Contains(item);

    /// <summary>
    /// Selects the item under the cursor. If the item is one of several selected items, they all stay selected.
    /// Meant for opening a context menu.
    /// </summary>
    public void SelectHoveredItem()
    {
        if (HoveredItem != null && IsItemSelected(HoveredItem))
            ChangeMultiSelection(GetSelectedItems(), HoveredIndex);
        else
            SelectedIndex = HoveredIndex;
    }

    public override void OnMouseLeftDown(InputEventArgs inputEventArgs)
    {
        List<XNAListBoxItem> oldSelection = GetSelectedItems();
        int rangeStart = Items.Contains(rangeStartItem) ? Items.IndexOf(rangeStartItem) : SelectedIndex;

        base.OnMouseLeftDown(inputEventArgs);

        // The base class has selected the clicked item
        if (AllowMultiSelect && HoveredItem != null && HoveredIndex == SelectedIndex)
            HandleMultiSelectClick(oldSelection, rangeStart);
    }

    private void HandleMultiSelectClick(List<XNAListBoxItem> oldSelection, int rangeStart)
    {
        XNAListBoxItem clickedItem = SelectedItem;

        if (Keyboard.IsShiftHeldDown() && rangeStart > -1 && rangeStart < Items.Count)
        {
            int first = Math.Min(rangeStart, SelectedIndex);
            int last = Math.Max(rangeStart, SelectedIndex);
            ChangeMultiSelection(Items.GetRange(first, last - first + 1).Where(item => item.Visible && item.Selectable), SelectedIndex);
            rangeStartItem = Items[rangeStart];
            return;
        }

        if (!Keyboard.IsCtrlHeldDown())
        {
            ResetMultiSelection();
            return;
        }

        if (oldSelection.Remove(clickedItem) && oldSelection.Count > 0)
            ChangeMultiSelection(oldSelection, Items.IndexOf(oldSelection[^1]));
        else
            ChangeMultiSelection(oldSelection.Append(clickedItem), SelectedIndex);

        rangeStartItem = clickedItem;
    }

    private void ChangeMultiSelection(IEnumerable<XNAListBoxItem> items, int selectedIndex)
    {
        List<XNAListBoxItem> newSelection = items.ToList();

        isChangingMultiSelection = true;
        SelectedIndex = selectedIndex;
        isChangingMultiSelection = false;

        multiSelectedItems.Clear();
        multiSelectedItems.UnionWith(newSelection);
    }

    private void ResetMultiSelection()
    {
        if (isChangingMultiSelection)
            return;

        multiSelectedItems.Clear();
        rangeStartItem = SelectedItem;
    }

    protected override void DrawListBoxItem(int index, int y)
    {
        // The base class highlights the item that was clicked last
        if (index != SelectedIndex && multiSelectedItems.Contains(Items[index]))
        {
            int width = Width - 2;
            if (!DrawSelectionUnderScrollbar && EnableScrollbar && ScrollBar.IsDrawn())
                width -= ScrollBar.Width;

            FillRectangle(new Rectangle(1, y, width, GetListBoxItemLineCount(Items[index]) * LineHeight), FocusColor * 0.6f);
        }

        base.DrawListBoxItem(index, y);
    }
}
