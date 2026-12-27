using MapEditorLibrary.Models;
using Rampastring.XNAUI;
using Rampastring.XNAUI.XNAControls;
using System;

namespace TSMapEditor.UI.Windows;

public class SelectMovieWindow : SelectObjectWindow<string>
{
    public SelectMovieWindow(WindowManager windowManager, Map map) : base(windowManager)
    {
        this.map = map;
    }

    private readonly Map map;

    public override void Initialize()
    {
        Name = nameof(SelectMovieWindow);
        base.Initialize();
    }

    protected override void LbObjectList_SelectedIndexChanged(object sender, EventArgs e)
    {
        SelectedObject = (string)lbObjectList.SelectedItem?.Tag;
    }

    protected override void ListObjects()
    {
        string initialMovie = SelectedObject;

        lbObjectList.Clear();
        lbObjectList.AddItem(new XNAListBoxItem() { Text = Translate(this, "None", "None") });

        foreach (string movie in map.Rules.Movies)
        {
            lbObjectList.AddItem(new XNAListBoxItem() { Text = movie, Tag = movie });

            if (movie.Equals(initialMovie, StringComparison.OrdinalIgnoreCase))
                lbObjectList.SelectedIndex = lbObjectList.Items.Count - 1;
        }
    }
}
