using MapEditorLibrary.Models.ArtConfig;
using MapEditorLibrary.Models.Enums;
using Microsoft.Xna.Framework;

namespace MapEditorLibrary.Models;

public class BuildingType : TechnoType, IArtConfigContainer
{
    public BuildingType(string iniName) : base(iniName)
    {
    }

    public int Power { get; set; }
    public int Upgrades { get; set; } = 1;
    public string PowersUpBuilding { get; set; }
    public bool HasSpotlight { get; set; }
    public bool FirestormWall { get; set; }
    public bool Turret { get; set; }
    public string TurretAnim { get; set; }
    public bool TurretAnimIsVoxel { get; set; }
    public int TurretAnimX { get; set; }
    public int TurretAnimY { get; set; }
    public int TurretAnimYSort { get; set; }
    public int TurretAnimZAdjust { get; set; }
    public string VoxelBarrelFile { get; set; }
    public bool BarrelAnimIsVoxel { get; set; }
    public bool CloakGenerator { get; set; }
    public bool SensorArray { get; set; }
    public Color? RadialColor { get; set; }
    public int CloakRadiusInCells { get; set; }
    public double LightIntensity { get; set; }
    public int LightVisibility { get; set; }
    public double LightRedTint { get; set; }
    public double LightGreenTint { get; set; }
    public double LightBlueTint { get; set; }
    public int EditorZAdjust { get; set; }
    public bool Repairable { get; set; } = true;
    public bool CanBeOccupied { get; set; }
    public int TechLevel { get; set; } = 255;

    /// <summary>
    /// If set, a destroyed building of this type leaves rubble behind,
    /// provided that its image has a rubble frame. See <see cref="HasRubbleFrame(int)"/>.
    /// </summary>
    public bool LeaveRubble { get; set; }

    /// <summary>
    /// A building of this type uses its damaged frame when its health is at or below this value.
    /// </summary>
    [INI(false)]
    public int DamagedFrameHealth { get; set; }

    /// <summary>
    /// The animations of a building of this type use their damaged frames
    /// when the building's health is at or below this value.
    /// </summary>
    [INI(false)]
    public int DamagedAnimHealth { get; set; }

    /// <summary>
    /// Phobos Art.Facings: art sections that give a building of this type its image
    /// based on the facing it is placed with. The first entry is for facing 0
    /// (north, top-right on screen), the next ones go clockwise.
    /// Their image settings are in <see cref="BuildingArtConfig.ArtFacings"/>.
    /// </summary>
    [INIKey("Art.Facings")]
    public List<string> ArtFacings { get; set; } = new List<string>();

    public BuildingArtConfig ArtConfig { get; set; } = new BuildingArtConfig();
    public IArtConfig GetArtConfig() => ArtConfig;

    /// <summary>
    /// Returns which of a type's Art.Facings entries a building with the given facing uses.
    /// Like in Phobos, each entry covers the facings closest to it.
    /// </summary>
    public static int GetArtFacingIndex(byte facing, int entryCount)
    {
        return ((facing * entryCount + 128) / 256) % entryCount;
    }

    /// <summary>
    /// The frame of a building's image that shows its rubble.
    /// </summary>
    public const int RubbleFrameIndex = 3;

    /// <summary>
    /// Returns whether an image with the given frame count, including shadow frames, has a rubble frame.
    /// </summary>
    public static bool HasRubbleFrame(int frameCount) => frameCount / 2 > RubbleFrameIndex;

    public override RTTIType WhatAmI() => RTTIType.BuildingType;
}
