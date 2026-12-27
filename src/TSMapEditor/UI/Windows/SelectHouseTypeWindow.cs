using System;
using System.Collections.Generic;
using System.Globalization;
using MapEditorLibrary;
using MapEditorLibrary.Models;
using Rampastring.XNAUI;
using Rampastring.XNAUI.XNAControls;

namespace TSMapEditor.UI.Windows;

public class SelectHouseTypeWindow : SelectObjectWindow<HouseType>
{
    public SelectHouseTypeWindow(WindowManager windowManager, Map map) : base(windowManager)
    {
        this.map = map;
    }

    private readonly Map map;

    /// <summary>
    /// Placeholder house types for special values, such as "-1 Any House".
    /// They only exist in this window and are never added to the map.
    /// </summary>
    private readonly List<HouseType> specialHouseTypes = new List<HouseType>();

    public override void Initialize()
    {
        Name = nameof(SelectHouseTypeWindow);
        base.Initialize();
    }

    /// <summary>
    /// Opens the window.
    /// </summary>
    /// <param name="houseTypeIndex">The index of the initially selected house type or special value.</param>
    /// <param name="specialValues">Special values to list before the house types,
    /// in the format "index name". Can be null.</param>
    public void Open(int houseTypeIndex, List<string> specialValues)
    {
        specialHouseTypes.Clear();

        if (specialValues != null)
        {
            foreach (string specialValue in specialValues)
            {
                string[] parts = specialValue.Split(' ', 2);
                specialHouseTypes.Add(new HouseType(parts.Length > 1 ? parts[1] : string.Empty)
                {
                    Index = int.Parse(parts[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture)
                });
            }
        }

        Open(specialHouseTypes.Find(ht => ht.Index == houseTypeIndex) ?? map.FindHouseType(houseTypeIndex));
    }

    protected override void LbObjectList_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (lbObjectList.SelectedItem == null)
        {
            SelectedObject = null;
            return;
        }

        SelectedObject = (HouseType)lbObjectList.SelectedItem.Tag;
    }

    protected override void ListObjects()
    {
        lbObjectList.Clear();

        specialHouseTypes.ForEach(AddHouseTypeToList);
        map.GetHouseTypes().ForEach(AddHouseTypeToList);
    }

    private void AddHouseTypeToList(HouseType houseType)
    {
        lbObjectList.AddItem(new XNAListBoxItem()
        {
            Text = $"{houseType.Index} {houseType.ININame}",
            TextColor = Helpers.GetHouseTypeUITextColor(houseType),
            Tag = houseType
        });

        if (houseType == SelectedObject)
            lbObjectList.SelectedIndex = lbObjectList.Items.Count - 1;
    }
}
