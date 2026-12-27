using MapEditorLibrary;
using MapEditorLibrary.CCEngine;
using MapEditorLibrary.GameMath;
using MapEditorLibrary.Misc;
using MapEditorLibrary.Models;
using MapEditorLibrary.Mutations.Classes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Rampastring.XNAUI;
using Rampastring.XNAUI.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using TSMapEditor.Rendering;
using TSMapEditor.Settings;
using TSMapEditor.UI.Windows;

namespace TSMapEditor.UI.CursorActions;

/// <summary>
/// Cursor action for drawing a path on the map and creating a script that sends its teams along the path.
/// </summary>
public class DrawScriptPathCursorAction : CursorAction
{
    public DrawScriptPathCursorAction(ICursorActionTarget cursorActionTarget, WindowController windowController) : base(cursorActionTarget)
    {
        this.windowController = windowController;
        moveActions = GetMoveActions(Map);
    }

    private readonly WindowController windowController;
    private readonly List<ScriptAction> moveActions;
    private readonly List<Point2D> path = new List<Point2D>();

    private int moveActionIndex;
    private bool isLoop;

    /// <summary>
    /// Returns the script actions that paths can be drawn with.
    /// </summary>
    public static List<ScriptAction> GetMoveActions(Map map) => map.EditorConfig.ScriptActions.Values.Where(action => action.UseForDrawnPaths).ToList();

    public override string GetName() => Translate("Name", "Draw Script Path");

    public override bool HandlesKeyboardInput => true;

    public override bool DrawCellCursor => true;

    private bool CanLoop => path.Distinct().Count() > 1;

    public override void OnActionEnter() => Clear();

    public override void OnActionExit() => Clear();

    private void Clear()
    {
        path.Clear();
        isLoop = false;
    }

    /// <summary>
    /// Returns the waypoint numbers of the given cells. Cells without a waypoint get the next available numbers.
    /// Cells are left out if no number is available for them.
    /// </summary>
    private Dictionary<Point2D, int> GetWaypointNumbers(IEnumerable<Point2D> cells)
    {
        var numbers = new Dictionary<Point2D, int>();
        var availableNumbers = new Queue<int>(Map.GetAvailableWaypointNumbers(UserSettings.Instance.DoNotSuggestMPStartingWaypoints));

        foreach (Point2D cell in cells.Distinct())
        {
            List<Waypoint> waypoints = Map.GetTileOrFail(cell).Waypoints;

            if (waypoints.Count > 0)
                numbers.Add(cell, waypoints[0].Identifier);
            else if (availableNumbers.TryDequeue(out int number))
                numbers.Add(cell, number);
        }

        return numbers;
    }

    public override void LeftClick(Point2D cellCoords)
    {
        if (isLoop || (path.Count > 0 && cellCoords == path[^1]))
            return;

        if (CanLoop && cellCoords == path[0])
        {
            isLoop = true;
            return;
        }

        if (!GetWaypointNumbers(path.Append(cellCoords)).ContainsKey(cellCoords))
        {
            EditorMessageBox.Show(CursorActionTarget.WindowManager,
                Translator.Translate("PlaceWaypointWindow.MaxWaypoints.Title", "Maximum waypoints reached"),
                Translator.Translate("PlaceWaypointWindow.MaxWaypoints.Description", "All valid waypoints on the map are already in use!"),
                MessageBoxButtons.OK);

            return;
        }

        path.Add(cellCoords);
    }

    public override void OnKeyPressed(KeyPressEventArgs e, Point2D cellCoords)
    {
        switch (e.PressedKey)
        {
            case Keys.Escape:
                ExitAction();
                break;
            case Keys.Tab:
                moveActionIndex = (moveActionIndex + 1) % moveActions.Count;
                break;
            case Keys.Back:
                if (isLoop)
                    isLoop = false;
                else if (path.Count > 0)
                    path.RemoveAt(path.Count - 1);

                break;
            case Keys.Enter:
                if (path.Count > 0)
                    CreateScript();

                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void CreateScript()
    {
        Dictionary<Point2D, int> waypointNumbers = GetWaypointNumbers(path);
        var mutation = new DrawScriptPathMutation(MutationTarget, path.ConvertAll(cell => (cell, waypointNumbers[cell])), isLoop, moveActions[moveActionIndex]);
        PerformMutation(mutation);

        ExitAction();
        windowController.OpenNewScript(mutation.Script);
    }

    public override void DrawPreview(Point2D cellCoords, Point2D cameraTopLeftPoint)
    {
        DrawArrows(cellCoords, cameraTopLeftPoint);
        DrawNewWaypoints(cameraTopLeftPoint);
        DrawInstructions(cellCoords, cameraTopLeftPoint);
    }

    private void DrawArrows(Point2D cellCoords, Point2D cameraTopLeftPoint)
    {
        if (path.Count == 0)
            return;

        Func<Point2D, Map, Point2D> getCellCenterPoint = Is2DMode ? CellMath.CellCenterPointFromCellCoords : CellMath.CellCenterPointFromCellCoords_3D;
        double zoomLevel = CursorActionTarget.Camera.ZoomLevel;

        ScriptedMoveArrow GetArrow(Point2D start, Point2D end) => ScriptedMoveArrow.Between(ToView(start), ToView(end), zoomLevel);
        Vector2 ToView(Point2D cell) => (getCellCenterPoint(cell, Map) - cameraTopLeftPoint).ToXNAVector() * (float)zoomLevel;

        List<ScriptedMoveArrow> arrows = path.Zip(path.Skip(1), GetArrow).ToList();
        if (isLoop)
            arrows.Add(GetArrow(path[^1], path[0]));

        arrows.ForEach(arrow => arrow.DrawOutline());
        arrows.ForEach(arrow => arrow.Draw(ScriptedMoveArrow.HighlightColor));

        // Show where a click would continue the path
        if (!isLoop && cellCoords != path[^1])
            GetArrow(path[^1], cellCoords).Draw(ScriptedMoveArrow.HighlightColor * 0.6f);
    }

    private void DrawNewWaypoints(Point2D cameraTopLeftPoint)
    {
        Func<Point2D, Map, Point2D> getCellTopLeftPoint = Is2DMode ? CellMath.CellTopLeftPointFromCellCoords : CellMath.CellTopLeftPointFromCellCoords_3D;
        Camera camera = CursorActionTarget.Camera;
        int width = camera.ScaleIntWithZoom(Constants.CellSizeX);
        int height = camera.ScaleIntWithZoom(Constants.CellSizeY);

        foreach ((Point2D cell, int waypointNumber) in GetWaypointNumbers(path))
        {
            if (Map.GetTileOrFail(cell).Waypoints.Count > 0)
                continue;

            Point2D topLeftPoint = (getCellTopLeftPoint(cell, Map) - cameraTopLeftPoint).ScaleBy(camera.ZoomLevel);
            Renderer.DrawTexture(CursorActionTarget.EditorGraphics.GenericTileWithBorderTexture,
                new Rectangle(topLeftPoint.X, topLeftPoint.Y, width, height), Color.LimeGreen * 0.5f);

            string text = waypointNumber.ToString();
            Vector2 textSize = Renderer.GetTextDimensions(text, Constants.UIBoldFont);
            Renderer.DrawStringWithShadow(text, Constants.UIBoldFont,
                new Vector2(topLeftPoint.X + (int)(width - textSize.X) / 2, topLeftPoint.Y + (int)(height - textSize.Y) / 2), Color.White);
        }
    }

    private void DrawInstructions(Point2D cellCoords, Point2D cameraTopLeftPoint)
    {
        var lines = new List<string>();

        if (isLoop)
        {
            lines.Add(Translate("LoopText", "The script repeats the path."));
        }
        else
        {
            lines.Add(Translate("ClickText", "Click on cells to add them to the path."));

            if (CanLoop)
                lines.Add(Translate("CloseLoopText", "Click on the first cell to repeat the path."));
        }

        lines.Add(string.Empty);
        lines.Add(string.Format(Translate("MoveActionText", "Action: {0}"), moveActions[moveActionIndex].Name));

        if (moveActions.Count > 1)
            lines.Add(Translate("TabText", "TAB to change the action"));

        if (path.Count > 0)
        {
            lines.Add(Translate("EnterText", "ENTER to create the script"));
            lines.Add(Translate("BackspaceText", "Backspace to go back one step"));
        }

        lines.Add(Translate("ExitText", "Right-click or ESC to exit"));

        string text = string.Join(Environment.NewLine, lines);
        int textHeight = (int)Renderer.MeasureString(text, Constants.UIBoldFont).Y;
        DrawText(cellCoords, cameraTopLeftPoint, 60, -textHeight - 50, text, Color.Yellow);
    }
}
