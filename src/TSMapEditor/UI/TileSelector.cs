using MapEditorLibrary;
using MapEditorLibrary.CCEngine;
using MapEditorLibrary.Models;
using Microsoft.Xna.Framework;
using Rampastring.Tools;
using Rampastring.XNAUI;
using Rampastring.XNAUI.XNAControls;
using System;
using System.Collections.Generic;
using System.Linq;
using TSMapEditor.Rendering;
using TSMapEditor.UI.Controls;
using TSMapEditor.UI.CursorActions;

namespace TSMapEditor.UI;

enum TileSetSortMode
{
    ID,
    Name
}

public class TileSelector : EditorWindow
{
    private const int ResizeDragThreshold = 30;

    public TileSelector(WindowManager windowManager, Map map, TheaterGraphics theaterGraphics,
        PlaceTerrainCursorAction placeTerrainCursorAction, EditorState editorState) : base(windowManager)
    {
        this.map = map;
        this.theaterGraphics = theaterGraphics;
        this.placeTerrainCursorAction = placeTerrainCursorAction;
        this.editorState = editorState;
        EnableDropShadow = false;
        AllowDragging = false;
        CenterByDefault = false;
        HandleResolutionChanges = false;
    }

    protected override void OnClientRectangleUpdated()
    {
        if (Initialized)
        {
            lbTileSetList.Height = Height - tbSearch.Bottom;
            lbTileSetList.Width = Constants.TileSetListWidth;
            TileDisplay.Height = Height;
            TileDisplay.Width = Width - Constants.TileSetListWidth;
        }

        base.OnClientRectangleUpdated();
    }

    private readonly Map map;
    private readonly TheaterGraphics theaterGraphics;
    private readonly PlaceTerrainCursorAction placeTerrainCursorAction;
    private readonly EditorState editorState;

    public TileDisplay TileDisplay { get; private set; }

    private SortButton btnSort;
    private EditorListBoxSearchTextBox tbSearch;
    private TileSetListBox lbTileSetList;
    private XNAContextMenu tileSetContextMenu;

    /// <summary>
    /// One entry for each tile set, regardless of the groups in the theater's configuration.
    /// </summary>
    private List<TileSetGroup> separateTileSets;

    /// <summary>
    /// The groups in the theater's configuration, and one entry for each tile set that belongs to none of them.
    /// </summary>
    private List<TileSetGroup> groupedTileSets;

    private TileSetSortMode _tileSetSortMode = TileSetSortMode.Name;
    private TileSetSortMode TileSetSortMode
    {
        get => _tileSetSortMode;
        set
        {
            _tileSetSortMode = value;
            RefreshTileSets();
            UIHelpers.CenterSelectedElement(lbTileSetList);
        }
    }

    private bool _groupTileSets = true;
    private bool GroupTileSets
    {
        get => _groupTileSets;
        set
        {
            _groupTileSets = value;

            // Follow the displayed tiles to the entry that has them in the other list
            var displayedTileSet = TileDisplay.TileSetGroup?.Members[0].TileSet;
            if (displayedTileSet != null)
                TileDisplay.SetTileSetGroup(ListedTileSetGroups.Find(group => group.Members.Exists(member => member.TileSet == displayedTileSet)));

            RefreshTileSets();
            UIHelpers.CenterSelectedElement(lbTileSetList);
        }
    }

    private List<TileSetGroup> ListedTileSetGroups => GroupTileSets ? groupedTileSets : separateTileSets;

    private bool isBeingDragged = false;
    private int previousMouseY;

    public override void Initialize()
    {
        Name = nameof(TileSelector);

        btnSort = new SortButton(WindowManager);
        btnSort.Name = nameof(btnSort);
        btnSort.X = Constants.TileSetListWidth - btnSort.Width;
        AddChild(btnSort);

        tbSearch = new EditorListBoxSearchTextBox(WindowManager);
        tbSearch.Name = nameof(tbSearch);
        tbSearch.Width = Constants.TileSetListWidth - btnSort.Width;
        tbSearch.Suggestion = Translate(this, "SearchTileSets", "Search TileSet...");
        AddChild(tbSearch);
        tbSearch.ItemMatches = ItemMatchesSearch;

        lbTileSetList = new TileSetListBox(WindowManager);
        lbTileSetList.Name = nameof(lbTileSetList);
        lbTileSetList.Y = tbSearch.Bottom;
        lbTileSetList.Height = Height - tbSearch.Bottom;
        lbTileSetList.Width = Constants.TileSetListWidth;
        lbTileSetList.AllowRightClickUnselect = false;
        lbTileSetList.SelectedIndexChanged += LbTileSetList_SelectedIndexChanged;
        AddChild(lbTileSetList);
        tbSearch.ListBox = lbTileSetList;

        TileDisplay = new TileDisplay(WindowManager, map, theaterGraphics, placeTerrainCursorAction, editorState);
        TileDisplay.Name = nameof(TileDisplay);
        TileDisplay.Height = Height;
        TileDisplay.Width = Width - Constants.TileSetListWidth;
        TileDisplay.X = Constants.TileSetListWidth;
        AddChild(TileDisplay);

        lbTileSetList.BackgroundTexture = TileDisplay.BackgroundTexture;
        lbTileSetList.PanelBackgroundDrawMode = TileDisplay.PanelBackgroundDrawMode;

        var sortContextMenu = new EditorContextMenu(WindowManager);
        sortContextMenu.Name = nameof(sortContextMenu);
        sortContextMenu.Width = 200;
        sortContextMenu.AddItem(Translate(this, "SortById", "Sort by ID"), () => TileSetSortMode = TileSetSortMode.ID);
        sortContextMenu.AddItem(Translate(this, "SortByName", "Sort by Name"), () => TileSetSortMode = TileSetSortMode.Name);

        if (theaterGraphics.Theater.TileSetGroups.Count > 0)
        {
            sortContextMenu.AddItem(Translate(this, "GroupTileSets", "Group TileSets"), () => GroupTileSets = true, null, () => !GroupTileSets);
            sortContextMenu.AddItem(Translate(this, "UngroupTileSets", "Ungroup TileSets"), () => GroupTileSets = false, null, () => GroupTileSets);
        }

        AddChild(sortContextMenu);

        btnSort.LeftClick += (s, e) => sortContextMenu.Open(GetCursorPoint());

        tileSetContextMenu = new EditorContextMenu(WindowManager);
        tileSetContextMenu.Name = nameof(tileSetContextMenu);
        tileSetContextMenu.Width = 200;
        tileSetContextMenu.AddItem(Translate(this, "Pin", "Pin"),
            () => { lbTileSetList.SetAsFavourite((TileSetGroup)lbTileSetList.SelectedItem.Tag); RefreshTileSets(); },
            null,
            () => lbTileSetList.SelectedItem != null && !lbTileSetList.IsFavourite((TileSetGroup)lbTileSetList.SelectedItem.Tag));

        tileSetContextMenu.AddItem(Translate(this, "Unpin", "Unpin"),
            () => { lbTileSetList.ClearFavouriteStatus((TileSetGroup)lbTileSetList.SelectedItem.Tag); RefreshTileSets(); },
            null,
            () => lbTileSetList.SelectedItem != null && lbTileSetList.IsFavourite((TileSetGroup)lbTileSetList.SelectedItem.Tag));

        tileSetContextMenu.AddItem(Translate(this, "UnpinAll", "Unpin All"),
            () => { lbTileSetList.ClearAllFavourites(); RefreshTileSets(); });

        tileSetContextMenu.AddItem(Translate(this, "Unselect", "Unselect"), () => lbTileSetList.SelectedIndex = -1);
        AddChild(tileSetContextMenu);

        lbTileSetList.RightClick += LbTileSetList_RightClick;

        base.Initialize();

        InitTileSetGroups();
        RefreshTileSets();

        KeyboardCommands.Instance.NextTileSet.Action = NextTileSet;
        KeyboardCommands.Instance.PreviousTileSet.Action = PreviousTileSet;
        WindowManager.RenderResolutionChanged += WindowManager_RenderResolutionChanged;
    }

    private void InitTileSetGroups()
    {
        var theater = theaterGraphics.Theater;
        var placeableTileSets = theater.TileSets.FindAll(ts => ts.NonMarbleMadness < 0 && ts.AllowToPlace && ts.LoadedTileCount > 0);

        separateTileSets = placeableTileSets.ConvertAll(tileSet => new TileSetGroup(tileSet));

        groupedTileSets = theater.TileSetGroups
            .Select(group => new TileSetGroup(group.Name, group.TranslatedName,
                group.Members.FindAll(member => placeableTileSets.Contains(member.TileSet))))
            .Where(group => group.Members.Count > 0)
            .ToList();

        var groupedTiles = groupedTileSets.SelectMany(group => group.Members).ToLookup(member => member.TileSet, member => member.TileIndices);
        groupedTileSets.AddRange(separateTileSets.Where(entry => !groupedTiles.Contains(entry.Members[0].TileSet)));

        foreach (var tileSetTiles in groupedTiles)
        {
            TileSet tileSet = tileSetTiles.Key;
            var missingTiles = Enumerable.Range(0, tileSet.LoadedTileCount).Except(tileSetTiles.SelectMany(tileIndices => tileIndices)).ToList();

            if (missingTiles.Count > 0)
            {
                Logger.Log($"Warning: Tiles of TileSet {tileSet.SetName} ({tileSet.Index}) that are not in any tile set group: " +
                    string.Join(", ", missingTiles.Select(tileIndex => tileIndex + 1)));
            }
        }
    }

    private static bool ItemMatchesSearch(XNAListBoxItem item, string text)
    {
        return item.Text.Contains(text, StringComparison.OrdinalIgnoreCase) ||
            ((TileSetGroup)item.Tag).Members.Exists(member => member.TileSet.TranslatedName.Contains(text, StringComparison.OrdinalIgnoreCase));
    }

    private void LbTileSetList_RightClick(object sender, EventArgs e)
    {
        lbTileSetList.SelectedIndex = lbTileSetList.HoveredIndex;

        if (lbTileSetList.SelectedItem != null)
            tileSetContextMenu.Open(GetCursorPoint());
    }

    private void WindowManager_RenderResolutionChanged(object sender, EventArgs e)
    {
        Width = WindowManager.RenderResolutionX - X;
        Y = WindowManager.RenderResolutionY - Height;
    }

    public override void Kill()
    {
        WindowManager.RenderResolutionChanged -= WindowManager_RenderResolutionChanged;
        base.Kill();
    }

    public IEnumerable<TileSetGroup> TileSetGroups => lbTileSetList.Items.Select(item => (TileSetGroup)item.Tag);

    /// <summary>
    /// Selects a tile set group from the list.
    /// </summary>
    /// <param name="tileSetGroup">The group to select.</param>
    /// <param name="tileSet">The tile set of the group to scroll to. Optional.</param>
    public void SelectTileSetGroup(TileSetGroup tileSetGroup, TileSet tileSet = null)
    {
        editorState.CursorAction = null;
        tbSearch.Text = tbSearch.Suggestion;
        lbTileSetList.SelectedIndex = lbTileSetList.Items.FindIndex(item => item.Tag == tileSetGroup);
        lbTileSetList.TopIndex = lbTileSetList.SelectedIndex;

        if (lbTileSetList.IsScrolledToBottom())
            lbTileSetList.ScrollToBottom();

        if (tileSet != null)
            TileDisplay.ScrollToTileSet(tileSet);
    }

    private void NextTileSet()
    {
        if (lbTileSetList.Items.Count == 0)
            return;

        if (lbTileSetList.SelectedItem == null)
            lbTileSetList.SelectedIndex = 0;

        if (lbTileSetList.SelectedIndex == lbTileSetList.Items.Count - 1)
            return;

        lbTileSetList.SelectedIndex++;
    }

    private void PreviousTileSet()
    {
        if (lbTileSetList.Items.Count == 0)
            return;

        if (lbTileSetList.SelectedItem == null)
            lbTileSetList.SelectedIndex = lbTileSetList.Items.Count - 1;

        if (lbTileSetList.SelectedIndex == 0)
            return;

        lbTileSetList.SelectedIndex--;
    }

    public override void OnMouseLeftDown(InputEventArgs inputEventArgs)
    {
        inputEventArgs.Handled = true;
        var cursorPoint = GetCursorPoint();

        if (!isBeingDragged && cursorPoint.Y > 0 && cursorPoint.Y < ResizeDragThreshold && Cursor.LeftDown)
        {
            isBeingDragged = true;
            previousMouseY = GetCursorPoint().Y;
        }

        base.OnMouseLeftDown(inputEventArgs);
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);

        if (isBeingDragged)
        {
            var cursorPoint = GetCursorPoint();

            if (cursorPoint.Y < previousMouseY)
            {
                int difference = previousMouseY - cursorPoint.Y;
                Y -= difference;
                Height += difference;

                if (Height > WindowManager.RenderResolutionY)
                {
                    Height = WindowManager.RenderResolutionY;
                    Y = 0;
                }
            }
            else if (cursorPoint.Y > previousMouseY)
            {
                int difference = cursorPoint.Y - previousMouseY;
                Y += difference;
                Height -= difference;

                if (Height <= 10)
                {
                    Height = 10;
                    Y = WindowManager.RenderResolutionY - ScaledHeight;
                }
            }

            previousMouseY = GetCursorPoint().Y;

            if (!Cursor.LeftDown)
            {
                isBeingDragged = false;
            }
        }
    }

    private void LbTileSetList_SelectedIndexChanged(object sender, EventArgs e)
    {
        TileDisplay.SetTileSetGroup(lbTileSetList.SelectedItem?.Tag as TileSetGroup);

        // Unselect the listbox
        if (WindowManager.SelectedControl == lbTileSetList)
            WindowManager.SelectedControl = null;
    }

    private void RefreshTileSets()
    {
        lbTileSetList.Clear();
        IOrderedEnumerable<TileSetGroup> sortedGroups = ListedTileSetGroups.OrderBy(group => !lbTileSetList.IsFavourite(group));

        switch (TileSetSortMode)
        {
            case TileSetSortMode.ID:
                sortedGroups = sortedGroups.ThenBy(group => group.Members[0].TileSet.Index);
                break;
            case TileSetSortMode.Name:
                sortedGroups = sortedGroups.ThenBy(group => group.TranslatedName);
                break;
        }

        foreach (TileSetGroup tileSetGroup in sortedGroups)
        {
            lbTileSetList.AddItem(new XNAListBoxItem()
            {
                Text = tileSetGroup.TranslatedName,
                Tag = tileSetGroup,
                TextColor = tileSetGroup.Color ?? UISettings.ActiveSettings.AltColor
            });

            if (tileSetGroup == TileDisplay.TileSetGroup)
            {
                lbTileSetList.SelectedIndexChanged -= LbTileSetList_SelectedIndexChanged;
                lbTileSetList.SelectedIndex = lbTileSetList.Items.Count - 1;
                lbTileSetList.SelectedIndexChanged += LbTileSetList_SelectedIndexChanged;
            }
        }
    }

    public override void Draw(GameTime gameTime)
    {
        FillRectangle(new Rectangle(btnSort.Right, 0, Width, ResizeDragThreshold), new Color(0, 0, 0, 64));
        base.Draw(gameTime);
    }
}
