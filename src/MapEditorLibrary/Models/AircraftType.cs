using MapEditorLibrary.Models.ArtConfig;
using MapEditorLibrary.Models.Enums;

namespace MapEditorLibrary.Models;

public class AircraftType : TechnoType, IArtConfigContainer
{
    public AircraftType(string iniName) : base(iniName)
    {
    }

    /// <summary>
    /// How many passengers the aircraft can carry.
    /// </summary>
    public int Passengers { get; set; }

    public AircraftArtConfig ArtConfig { get; private set; } = new AircraftArtConfig();
    public IArtConfig GetArtConfig() => ArtConfig;

    public override RTTIType WhatAmI() => RTTIType.AircraftType;
}
