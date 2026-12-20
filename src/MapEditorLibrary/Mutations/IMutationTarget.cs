using MapEditorLibrary.Configuration;
using MapEditorLibrary.GameMath;
using MapEditorLibrary.Models;
using MapEditorLibrary.Models.Enums;

namespace MapEditorLibrary.Mutations;

/// <summary>
/// An interface for an object that mutations use to interact with the map.
/// </summary>
public interface IMutationTarget
{
    Map Map { get; }
    ITheater TheaterGraphicsData { get; }

    /// <summary>
    /// Schedules the map to be re-rendered after the given cell has changed.
    /// </summary>
    void AddRefreshPoint(Point2D point, int size = 10);

    /// <summary>
    /// Schedules the map to be re-rendered after a change anywhere on the map.
    /// Because the changed cells are not known, this also refreshes the whole minimap,
    /// so prefer <see cref="AddRefreshPoint"/> when the changed cells are known.
    /// </summary>
    void InvalidateMap();

    House ObjectOwner { get; }
    BrushSize BrushSize { get; }
    Randomizer Randomizer { get; }
    bool AutoLATEnabled { get; }
    LightingPreviewMode LightingPreviewState { get; }
    bool LightDisabledLightSources { get; }
    bool OnlyPaintOnClearGround { get; }
}
