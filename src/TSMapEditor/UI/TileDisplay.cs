using MapEditorLibrary;
using MapEditorLibrary.CCEngine;
using MapEditorLibrary.Graphics;
using MapEditorLibrary.Models;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Rampastring.XNAUI;
using Rampastring.XNAUI.XNAControls;
using System;
using System.Collections.Generic;
using System.IO;
using TSMapEditor.Rendering;
using TSMapEditor.UI.CursorActions;

namespace TSMapEditor.UI;

class TileDisplayTile
{
    public TileDisplayTile(Point location, Point offset, Point size, MGTileImage tileImageToDisplay, MGTileImage tileImageToPlace)
    {
        Location = location;
        Offset = offset;
        Size = size;
        TileImageToDisplay = tileImageToDisplay;
        TileImageToPlace = tileImageToPlace;
    }

    public Point Location { get; set; }
    public Point Offset { get; set; }
    public Point Size { get; set; }
    public MGTileImage TileImageToDisplay { get; set; }
    public MGTileImage TileImageToPlace { get; set; }
}

/// <summary>
/// The name of a tile set, displayed above the first tile of the set.
/// </summary>
class TileDisplayLabel
{
    public TileDisplayLabel(Point location, TileSet tileSet)
    {
        Location = location;
        TileSet = tileSet;
    }

    public Point Location { get; }
    public TileSet TileSet { get; }
}

public class TileDisplay : XNAPanel
{
    private const int TILE_PADDING = 3;
    private const int SCROLL_RATE = 10;
    private const int KEYBOARD_SCROLL_RATE = 400;

    public TileDisplay(WindowManager windowManager, Map map, TheaterGraphics theaterGraphics,
        PlaceTerrainCursorAction placeTerrainCursorAction, EditorState editorState) : base(windowManager)
    {
        this.theaterGraphics = theaterGraphics;
        this.map = map;
        DrawMode = ControlDrawMode.UNIQUE_RENDER_TARGET;
        placeTerrainCursorAction.ActionExited += (s, e) => _selectedTile = null;
        this.editorState = editorState;
    }

    public event EventHandler SelectedTileChanged;

    private MGTileImage _selectedTile;
    public MGTileImage SelectedTile
    {
        get => _selectedTile;
        set
        {
            if (_selectedTile != value)
            {
                _selectedTile = value;
                SelectedTileChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    private readonly Map map;
    private readonly TheaterGraphics theaterGraphics;

    public TileSetGroup TileSetGroup { get; private set; }

    private List<TileDisplayTile> tilesInView = new List<TileDisplayTile>();
    private List<TileDisplayLabel> labels = new List<TileDisplayLabel>();

    private double _viewY = 0;
    private double ViewY
    {
        get => _viewY;
        set
        {
            if (value > 0)
                _viewY = 0;
            else
                _viewY = value;
        }
    }

    private readonly EditorState editorState;

    private Effect palettedDrawEffect;

    public override void Initialize()
    {
        base.Initialize();

        PanelBackgroundDrawMode = PanelBackgroundImageDrawMode.STRETCHED;

        palettedDrawEffect = AssetLoader.LoadEffect("Shaders/PalettedDrawNoDepth") ?? throw new FileNotFoundException("Shader not found: PalettedDrawNoDepth"); ;

        KeyboardCommands.Instance.NextTile.Action = NextTile;
        KeyboardCommands.Instance.PreviousTile.Action = PreviousTile;
        editorState.MarbleMadnessChanged += OnMarbleMadnessChanged;
    }

    /// <summary>
    /// Handles the "Next Tile" keyboard command.
    /// </summary>
    private void NextTile()
    {
        if (!AppliesToSelfAndAllParents(c => c.Enabled))
            return;

        int selectedTileIndex = tilesInView.FindIndex(t => t.TileImageToPlace == SelectedTile);

        if (SelectedTile == null || selectedTileIndex < 0)
        {
            // If no tile from the current tileset is selected, then select the first tile

            if (tilesInView.Count > 0)
                SelectedTile = tilesInView[0].TileImageToPlace;

            return;
        }

        if (Keyboard.IsAltHeldDown())
            selectedTileIndex += 5;
        else
            selectedTileIndex++;

        // Don't cross bounds
        if (selectedTileIndex >= tilesInView.Count)
            selectedTileIndex = tilesInView.Count - 1;

        SelectedTile = tilesInView[selectedTileIndex].TileImageToPlace;
    }

    /// <summary>
    /// Handles the "Previous Tile" keyboard command.
    /// </summary>
    private void PreviousTile()
    {
        if (!AppliesToSelfAndAllParents(c => c.Enabled))
            return;

        int selectedTileIndex = tilesInView.FindIndex(t => t.TileImageToPlace == SelectedTile);

        if (SelectedTile == null || selectedTileIndex < 0)
        {
            // If no tile from the current tileset is selected, then select the last tile

            if (tilesInView.Count > 0)
                SelectedTile = tilesInView[tilesInView.Count - 1].TileImageToPlace;

            return;
        }

        if (Keyboard.IsAltHeldDown())
            selectedTileIndex -= 5;
        else
            selectedTileIndex--;

        // Don't cross bounds
        if (selectedTileIndex < 0)
            selectedTileIndex = 0;

        SelectedTile = tilesInView[selectedTileIndex].TileImageToPlace;
    }

    protected override void OnClientRectangleUpdated()
    {
        base.OnClientRectangleUpdated();

        RefreshGraphics();
    }

    public void SetTileSetGroup(TileSetGroup tileSetGroup)
    {
        ViewY = 0;
        TileSetGroup = tileSetGroup;
        RefreshGraphics();
    }

    /// <summary>
    /// Scrolls the view to the first tile of a tile set in the current group.
    /// </summary>
    public void ScrollToTileSet(TileSet tileSet)
    {
        var label = labels.Find(l => l.TileSet == tileSet);
        if (label != null)
            ViewY = Constants.UIEmptyTopSpace - label.Location.Y;
    }

    private void RefreshGraphics()
    {
        ViewY = 0;
        tilesInView.Clear();
        labels.Clear();

        if (TileSetGroup == null)
            return;

        // The name of a lone tile set is already visible in the list of tile sets
        bool showLabels = TileSetGroup.Members.Count > 1;
        int labelHeight = (int)Renderer.GetTextDimensions("Tj", Constants.UIDefaultFont).Y + TILE_PADDING;

        var tilesOnCurrentLine = new List<TileDisplayTile>();
        int usableWidth = Width - (Constants.UIEmptySideSpace * 2);
        int y = Constants.UIEmptyTopSpace;
        int x = Constants.UIEmptySideSpace;
        int currentLineHeight = 0;
        int currentLineLabelHeight = 0;

        foreach (TileSetGroupMember member in TileSetGroup.Members)
        {
            TileSet tileSet = member.TileSet;
            bool isLabeled = showLabels;
            int labelRight = 0;

            foreach (int tileIndexInTileSet in member.TileIndices)
            {
                int tileIndex = tileSet.StartTileIndex + tileIndexInTileSet;
                if (tileIndex > theaterGraphics.TileCount)
                    break;

                MGTileImage tileImageToPlace = theaterGraphics.GetTileGraphics(tileIndex);
                MGTileImage tileImageToDisplay = editorState.IsMarbleMadness ? theaterGraphics.GetMarbleMadnessTileGraphics(tileIndex) : tileImageToPlace;

                if (tileImageToDisplay == null)
                    break;

                int width = tileImageToDisplay.GetWidth(out int minX);
                int height = tileImageToDisplay.GetHeight();
                int yOffset = tileImageToDisplay.GetYOffset();

                int labelWidth = isLabeled ? (int)Renderer.GetTextDimensions(tileSet.TranslatedName, Constants.UIDefaultFont).X : 0;

                if (x + Math.Max(width, labelWidth) > usableWidth)
                {
                    // Start a new line of tile graphics

                    x = Constants.UIEmptySideSpace;
                    y += currentLineLabelHeight + currentLineHeight + TILE_PADDING;
                    FinishLine(tilesOnCurrentLine, currentLineHeight, currentLineLabelHeight);
                    currentLineHeight = 0;
                    currentLineLabelHeight = 0;
                    labelRight = 0;
                    tilesOnCurrentLine.Clear();
                }

                if (isLabeled)
                {
                    labels.Add(new TileDisplayLabel(new Point(x, y), tileSet));
                    labelRight = x + labelWidth;
                    currentLineLabelHeight = labelHeight;
                    isLabeled = false;
                }

                if (minX > 0)
                    minX = 0;

                var tileDisplayTile = new TileDisplayTile(new Point(x, y), new Point(-minX, yOffset), new Point(width, height), tileImageToDisplay, tileImageToPlace);
                tilesInView.Add(tileDisplayTile);

                if (height > currentLineHeight)
                    currentLineHeight = height;
                x += width + TILE_PADDING;
                tilesOnCurrentLine.Add(tileDisplayTile);
            }

            // Separate the tile set from the next one, and don't let their names overlap
            x = Math.Max(x, labelRight) + Constants.UIEmptySideSpace;
        }

        FinishLine(tilesOnCurrentLine, currentLineHeight, currentLineLabelHeight);
    }

    /// <summary>
    /// Centers all tiles vertically relative to each other, below the labels of the line.
    /// </summary>
    private void FinishLine(List<TileDisplayTile> line, int lineHeight, int labelHeight)
    {
        foreach (var tile in line)
        {
            tile.Location = new Point(tile.Location.X, tile.Location.Y + labelHeight + (lineHeight - tile.TileImageToDisplay.GetHeight()) / 2);
        }
    }

    public override void OnMouseScrolled(InputEventArgs inputEventArgs)
    {
        inputEventArgs.Handled = true;
        base.OnMouseScrolled(inputEventArgs);
        ViewY += Cursor.ScrollWheelValue * SCROLL_RATE;
    }

    public override void OnMouseLeftDown(InputEventArgs inputEventArgs)
    {
        SelectedTile = GetTileUnderCursor()?.TileImageToPlace;

        if (SelectedTile != null)
            inputEventArgs.Handled = true;

        base.OnMouseLeftDown(inputEventArgs);
    }

    private TileDisplayTile GetTileUnderCursor()
    {
        if (!IsActive)
            return null;

        Point cursorPoint = GetCursorPoint();

        foreach (var tile in tilesInView)
        {
            var rectangle = new Rectangle(tile.Location.X, tile.Location.Y + (int)ViewY, tile.Size.X, tile.Size.Y);
            if (rectangle.Contains(cursorPoint))
                return tile;
        }

        return null;
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);

        if (IsActive)
        {
            if (Keyboard.IsKeyHeldDown(Keys.Up))
            {
                ViewY += KEYBOARD_SCROLL_RATE * gameTime.ElapsedGameTime.TotalSeconds;
            }
            else if (Keyboard.IsKeyHeldDown(Keys.Down))
            {
                ViewY -= KEYBOARD_SCROLL_RATE * gameTime.ElapsedGameTime.TotalSeconds;
            }
        }
    }

    private void SetTileRenderSettings()
    {
        Renderer.PushSettings(new SpriteBatchSettings(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, palettedDrawEffect));
    }

    public override void Draw(GameTime gameTime)
    {
        DrawPanel();

        foreach (var tile in tilesInView)
        {
            var rectangle = new Rectangle(tile.Location.X, tile.Location.Y + (int)ViewY, tile.Size.X, tile.Size.Y);
            FillRectangle(rectangle, Color.Black);
        }

        foreach (var label in labels)
        {
            DrawStringWithShadow(label.TileSet.TranslatedName, Constants.UIDefaultFont,
                new Vector2(label.Location.X, label.Location.Y + (int)ViewY), label.TileSet.Color ?? UISettings.ActiveSettings.AltColor);
        }

        SetTileRenderSettings();

        foreach (var tile in tilesInView)
        {
            var rectangle = new Rectangle(tile.Location.X, tile.Location.Y + (int)ViewY, tile.Size.X, tile.Size.Y);

            if (tile.TileImageToDisplay.SubTileCount == 0)
                continue;

            bool paletteTextureSet = false;

            foreach (MGSubTileImage image in tile.TileImageToDisplay.TMPImages)
            {
                if (image == null || image.TmpImage == null)
                    continue;

                if (!paletteTextureSet)
                {
                    palettedDrawEffect.Parameters["PaletteTexture"].SetValue(image.GetPaletteTexture());

                    palettedDrawEffect.Parameters["Lighting"].SetValue(map.Lighting.MapColorFromPreviewMode(editorState.LightingPreviewState).ToXNAVector4());

                    paletteTextureSet = true;
                }

                int subTileHeightOffset = image.TmpImage.Height * Constants.CellHeight;

                DrawTexture(image.Texture, image.SourceRectangle,
                    new Rectangle(tile.Location.X + image.TmpImage.X + tile.Offset.X,
                    (int)ViewY + tile.Location.Y + image.TmpImage.Y + tile.Offset.Y - subTileHeightOffset,
                    Constants.CellSizeX, Constants.CellSizeY), Color.White);

                if (image.TmpImage.HasExtraData())
                {
                    DrawTexture(image.ExtraTexture, image.ExtraSourceRectangle,
                        new Rectangle(tile.Location.X + image.TmpImage.XExtra + tile.Offset.X,
                        (int)ViewY + tile.Location.Y + image.TmpImage.YExtra + tile.Offset.Y - subTileHeightOffset,
                        image.ExtraSourceRectangle.Width, image.ExtraSourceRectangle.Height), Color.White);
                }
            }

            if (tile.TileImageToPlace == SelectedTile)
            {
                // We can't draw a red rectangle while the shader is active
                Renderer.PopSettings();
                DrawRectangle(rectangle, Color.Red, 2);
                SetTileRenderSettings();
            }
        }

        Renderer.PopSettings();

        DrawChildren(gameTime);
        DrawPanelBorders();
    }

    public void OnMarbleMadnessChanged(object sender, EventArgs e) => RefreshGraphics();

    public override void Kill()
    {
        editorState.MarbleMadnessChanged -= OnMarbleMadnessChanged;

        base.Kill();
    }
}
