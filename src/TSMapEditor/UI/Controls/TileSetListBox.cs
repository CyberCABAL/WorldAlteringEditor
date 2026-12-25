using MapEditorLibrary.CCEngine;
using Microsoft.Xna.Framework;
using Rampastring.XNAUI;
using Rampastring.XNAUI.Graphics;
using Rampastring.XNAUI.XNAControls;
using TSMapEditor.Settings;

namespace TSMapEditor.UI.Controls;

public class TileSetListBox : XNAListBox
{
    public TileSetListBox(WindowManager windowManager) : base(windowManager)
    {
        favouriteTileSetTexture = AssetLoader.LoadUITexture("star.png");
    }

    private readonly TextureReference favouriteTileSetTexture;

    public bool IsFavourite(TileSetGroup tileSetGroup) => UserSettings.Instance.PinnedTileSets.Contains(tileSetGroup.Name);

    public void SetAsFavourite(TileSetGroup tileSetGroup)
    {
        if (!IsFavourite(tileSetGroup))
        {
            UserSettings.Instance.PinnedTileSets.Add(tileSetGroup.Name);
            _ = UserSettings.Instance.SaveSettingsAsync();
        }
    }

    public void ClearFavouriteStatus(TileSetGroup tileSetGroup)
    {
        if (IsFavourite(tileSetGroup))
        {
            UserSettings.Instance.PinnedTileSets.Remove(tileSetGroup.Name);
            _ = UserSettings.Instance.SaveSettingsAsync();
        }
    }

    public void ClearAllFavourites()
    {
        UserSettings.Instance.PinnedTileSets.ClearAll();
        _ = UserSettings.Instance.SaveSettingsAsync();
    }

    protected override void DrawListBoxItem(int index, int y)
    {
        base.DrawListBoxItem(index, y);
        var tileSetGroup = (TileSetGroup)Items[index].Tag;

        if (!IsFavourite(tileSetGroup))
            return;

        int lineWidth = Width - 2 - (EnableScrollbar && ScrollBar.IsDrawn() ? ScrollBar.Width : 0);

        int textureYOffset = (LineHeight - favouriteTileSetTexture.Height) / 2;

        DrawTexture(favouriteTileSetTexture, new Point(lineWidth - 1 - favouriteTileSetTexture.Width, y + textureYOffset), Color.White);
    }
}
