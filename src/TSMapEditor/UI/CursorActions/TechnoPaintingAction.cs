using MapEditorLibrary;
using MapEditorLibrary.GameMath;
using MapEditorLibrary.Models;
using MapEditorLibrary.Mutations;
using Microsoft.Xna.Framework;
using Rampastring.XNAUI;

namespace TSMapEditor.UI.CursorActions;

/// <summary>
/// A base class for cursor actions that change a property of the techno object that is clicked on.
/// </summary>
public abstract class TechnoPaintingAction : CursorAction
{
    protected TechnoPaintingAction(ICursorActionTarget cursorActionTarget) : base(cursorActionTarget)
    {
    }

    protected abstract Color PreviewColor { get; }

    /// <summary>
    /// The text that is displayed on a cell with an object that the action can change.
    /// </summary>
    protected abstract string PreviewText { get; }

    /// <summary>
    /// Returns whether clicking on the object would change it.
    /// </summary>
    protected abstract bool CanPaint(TechnoBase techno);

    protected abstract Mutation CreateMutation(TechnoBase techno);

    public override void DrawPreview(Point2D cellCoords, Point2D cameraTopLeftPoint)
    {
        MapTile tile = CursorActionTarget.Map.GetTile(cellCoords);
        Point2D cellTopLeftPoint = CellMath.CellTopLeftPointFromCellCoords(cellCoords, CursorActionTarget.Map) - cameraTopLeftPoint;

        if (!Is2DMode)
            cellTopLeftPoint.Y -= tile.Level * Constants.CellHeight;

        cellTopLeftPoint = cellTopLeftPoint.ScaleBy(CursorActionTarget.Camera.ZoomLevel);

        Renderer.DrawTexture(
            CursorActionTarget.EditorGraphics.GenericTileTexture,
            new Rectangle(cellTopLeftPoint.X, cellTopLeftPoint.Y,
            CursorActionTarget.Camera.ScaleIntWithZoom(Constants.CellSizeX),
            CursorActionTarget.Camera.ScaleIntWithZoom(Constants.CellSizeY)),
            PreviewColor * 0.5f);

        if (tile.HasTechnoThatPassesCheck(CanPaint))
        {
            string text = PreviewText;
            var textDimensions = Renderer.GetTextDimensions(text, Constants.UIBoldFont);
            int x = cellTopLeftPoint.X - (int)(textDimensions.X - Constants.CellSizeX) / 2;

            Renderer.DrawStringWithShadow(text,
                Constants.UIBoldFont,
                new Vector2(x, cellTopLeftPoint.Y),
                PreviewColor);
        }
    }

    public override void LeftClick(Point2D cellCoords)
    {
        TechnoBase targetObject = CursorActionTarget.Map.GetTile(cellCoords).GetFirstTechnoThatPassesCheck(CanPaint);
        if (targetObject != null)
            PerformMutation(CreateMutation(targetObject));
    }
}
