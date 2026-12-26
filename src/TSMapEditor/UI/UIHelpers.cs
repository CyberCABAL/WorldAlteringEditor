using MapEditorLibrary.Misc;
using Rampastring.XNAUI.Input;
using Rampastring.XNAUI.XNAControls;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TSMapEditor.UI;

public static class UIHelpers
{
    public static T GetScrollItem<T>(List<T> list, T current, Cursor cursor, bool allowSelectionIfNull)
    {
        if (current == null)
        {
            if (list.Count > 0 && allowSelectionIfNull)
            {
                return current;
            }

            return default(T);
        }

        int index = list.IndexOf(current);

        // Check for possible error condition
        if (index < 0)
        {
            return default(T);
        }

        if (index > 0 && cursor.ScrollWheelValue > 0)
        {
            return list[index - 1];
        }

        if (index < list.Count - 1 && cursor.ScrollWheelValue < 0)
        {
            return list[index + 1];
        }

        return current;
    }

    /// <summary>
    /// Scrolls a list box so that its selected element is as close to the middle of the view as possible.
    /// Does nothing if no element is selected.
    /// </summary>
    public static void CenterSelectedElement(XNAListBox listBox)
    {
        if (listBox.SelectedItem == null)
            return;

        listBox.ScrollToBottom();
        int maxViewTop = listBox.ViewTop;

        // Let the list box calculate the element's position, as elements can span multiple lines
        listBox.TopIndex = listBox.SelectedIndex;
        int elementY = listBox.ViewTop;

        listBox.ViewTop = Math.Clamp(elementY - (listBox.Height - listBox.LineHeight) / 2, 0, maxViewTop);
    }

    /// <summary>
    /// Moves linked copies right behind the element that they are linked to. Otherwise keeps the order of the elements.
    /// A linked copy whose main element is not included stays where it is.
    /// </summary>
    /// <param name="getMain">Returns the main element of a linked copy, or null if the element is not a linked copy.</param>
    /// <returns>The elements, and whether they directly belong to an element above them.</returns>
    public static IEnumerable<(T Element, bool IsBelowMain)> GroupLinkedCopies<T>(IEnumerable<T> elements, Func<T, T> getMain) where T : class
    {
        var elementSet = new HashSet<T>(elements);
        ILookup<T, T> copies = elements.Where(element => getMain(element) != null).ToLookup(getMain);

        foreach (T element in elements)
        {
            T main = getMain(element);
            if (main != null && elementSet.Contains(main))
                continue;

            yield return (element, false);

            foreach (T copy in copies[element])
                yield return (copy, true);
        }
    }

    /// <summary>
    /// Returns a text with the names of elements for use in messages. Long lists are shortened.
    /// </summary>
    public static string GetNameList(IReadOnlyCollection<string> names)
    {
        const int maxNames = 8;

        string nameList = string.Join(", ", names.Take(maxNames));
        return names.Count > maxNames ? nameList + $", ... (+{names.Count - maxNames})" : nameList;
    }

    public static void AddColorOptionsToDropDown(NamedColor[] colors, XNADropDown dropDown)
    {
        foreach (var supportedColor in colors)
        {
            dropDown.AddItem(new XNADropDownItem()
            {
                Text = Translate("NamedColors." + supportedColor.Name, supportedColor.Name),
                TextColor = supportedColor.Value,
                Tag = supportedColor.Name
            });
        }
    }

    public static void AutoAssignTextBoxNextControls(XNAControl parentControl)
    {
        var textBoxes = parentControl.Children.OfType<XNATextBox>().ToList();

        for (int i = 0; i < textBoxes.Count; i++)
        {
            var box = textBoxes[i];

            if (box.NextControl != null)
                continue;

            var next = FindStartingFromIndex(textBoxes, i + 1, tb => tb.PreviousControl == null && tb.Y == box.Y);

            if (next == null)
                next = FindStartingFromIndex(textBoxes, i + 1, tb => tb.Y > box.Y);

            if (next != null)
            {
                box.NextControl = next;
                next.PreviousControl = box;
            }
        }
    }

    private static T FindStartingFromIndex<T>(List<T> list, int startIndex, Func<T, bool> predicate)
    {
        for (int i = startIndex; i < list.Count; i++)
        {
            if (predicate(list[i]))
                return list[i];
        }

        return default;
    }
}
