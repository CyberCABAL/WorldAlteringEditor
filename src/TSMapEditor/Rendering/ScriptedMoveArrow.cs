using MapEditorLibrary;
using Microsoft.Xna.Framework;
using System;

namespace TSMapEditor.Rendering;

/// <summary>
/// An arrow that shows a move that a script orders.
/// The arrow is in view coordinates to keep it readable on all zoom levels.
/// </summary>
public readonly record struct ScriptedMoveArrow(Vector2 Start, Vector2 End)
{
    public const int HeadLength = 14;
    private const float HeadAngle = 0.4f;

    // Tunnels use green and orange arrows
    public static readonly Color Color = new Color(0, 225, 255);
    public static readonly Color HighlightColor = new Color(225, 255, 255);
    public static readonly Color OutlineColor = Color.Black * 0.8f;

    /// <summary>
    /// Creates an arrow between two different cells.
    /// </summary>
    /// <param name="startCenter">The center of the first cell in the view.</param>
    /// <param name="endCenter">The center of the second cell in the view.</param>
    public static ScriptedMoveArrow Between(Vector2 startCenter, Vector2 endCenter, double zoomLevel)
    {
        // Start and end close to the edges of the cells to keep the numbers of waypoints readable.
        // The edges are where the line has crossed half a cell, counted on both axes together.
        Vector2 line = endCenter - startCenter;
        float lengthInCells = (Math.Abs(line.X) / Constants.CellSizeX + Math.Abs(line.Y) / Constants.CellSizeY) / (float)zoomLevel;
        Vector2 margin = line * (0.4f / lengthInCells);

        return new ScriptedMoveArrow(startCenter + margin, endCenter - margin);
    }

    /// <summary>
    /// Draws the outline. Draw the outlines of all arrows first so that they do not cover other arrows.
    /// </summary>
    public void DrawOutline() => RendererExtensions.DrawArrow(Start, End, OutlineColor, HeadAngle, HeadLength, 4);

    public void Draw(Color color) => RendererExtensions.DrawArrow(Start, End, color, HeadAngle, HeadLength, 2);
}
