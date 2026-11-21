using MapEditorLibrary.GameMath;
using MapEditorLibrary.Misc;
using Rampastring.Tools;

namespace MapEditorLibrary.Models.ArtConfig;

/// <summary>
/// Represents a building foundation and contains its outline edges.
/// </summary>
public class Foundation
{
    /// <summary>
    /// Ares Foundation.N entries, list of cell grid coordinates starting at 0,0 (top left).
    /// </summary>
    public Point2D[] FoundationCells { get; set; } = Array.Empty<Point2D>();

    /// <summary>
    /// Generated list of edges defining foundation outline.
    /// </summary>
    public Point2D[][] Edges { get; set; } = new Point2D[][] { Array.Empty<Point2D>() };

    public int Width { get; set; }
    public int Height { get; set; }

    public Point2D SizeToPoint() => new Point2D(Width, Height);

    public void ReadFromIniSection(IniSection iniSection)
    {
        string foundationString = iniSection.GetStringValue("Foundation", string.Empty);
        if (string.IsNullOrWhiteSpace(foundationString))
            return;

        if (foundationString == "Custom")
        {
            Width = iniSection.GetIntValue("Foundation.X", -1);
            Height = iniSection.GetIntValue("Foundation.Y", -1);

            if (Width < 0 || Height < 0)
                throw new InvalidOperationException("Invalid custom Foundation specified in Art.ini section " + iniSection.SectionName);

            CellsFromINI(iniSection);
            Edges = Helpers.CreateEdges(Width, Height, FoundationCells);
        }
        else
        {
            string[] foundationParts = foundationString.ToLower().Split('x');
            if (foundationParts.Length != 2)
                throw new InvalidOperationException("Invalid Foundation= specified in Art.ini section " + iniSection.SectionName);

            Width = Conversions.IntFromString(foundationParts[0], 0);
            Height = Conversions.IntFromString(foundationParts[1], 0);

            if (Width != 0 && Height != 0)
            {
                CellsFromXY(Width, Height);
                CreateRectangleEdges(Width, Height);
            }
        }
    }

    /// <summary>
    /// Populates foundation cells for a typical scenario - foundation is a rectangle.
    /// </summary>
    public void CellsFromXY(int width, int height)
    {
        var foundationCells = new List<Point2D>();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                foundationCells.Add(new Point2D(x, y));
            }
        }

        FoundationCells = foundationCells.ToArray();
    }

    /// <summary>
    /// Reads foundation cells from an INI section.
    /// </summary>
    public void CellsFromINI(IniSection iniSection)
    {
        var foundationCells = new List<Point2D>();

        int i = 0;
        while (true)
        {
            // The dot is intentional, Ares expects Foundation.N=X,Y syntax
            string value = iniSection.GetStringValue("Foundation." + i, null);
            if (string.IsNullOrEmpty(value))
                break;

            string[] parts = value.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2)
                throw new INIConfigException($"Building type \"{iniSection.SectionName}\" has invalid custom \"{"Foundation." + i}\"");

            foundationCells.Add(new Point2D(Conversions.IntFromString(parts[0], -1), Conversions.IntFromString(parts[1], -1)));
            i++;
        }

        FoundationCells = foundationCells.ToArray();
    }

    /// <summary>
    /// Generates outline edges for a typical rectangle foundation.
    /// </summary>
    public void CreateRectangleEdges(int width, int height)
    {
        Edges = new Point2D[][] {
            new Point2D[] { new Point2D(0, 0), new Point2D(width, 0) },
            new Point2D[] { new Point2D(0, 0), new Point2D(0, height) },
            new Point2D[] { new Point2D(width, 0), new Point2D(width, height) },
            new Point2D[] { new Point2D(0, height), new Point2D(width, height) }
        };
    }
}

public class BuildingAnimArtConfig
{
    public void ReadFromIniSection(IniSection iniSection, string name)
    {
        ININame = iniSection.GetStringValue(name, ININame);
        X = iniSection.GetIntValue($"{name}X", X);
        Y = iniSection.GetIntValue($"{name}Y", Y);
        YSort = iniSection.GetIntValue($"{name}YSort", YSort);
        ZAdjust = iniSection.GetIntValue($"{name}ZAdjust", ZAdjust);
    }

    public string ININame { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int YSort { get; set; }
    public int ZAdjust { get; set; }
}

public class PowerUpAnimArtConfig
{
    public void ReadFromIniSection(IniSection iniSection, int i)
    {
        ININame = iniSection.GetStringValue($"PowerUp{i}Anim", ININame);
        LocXX = iniSection.GetIntValue($"PowerUp{i}LocXX", LocXX);
        LocYY = iniSection.GetIntValue($"PowerUp{i}LocYY", LocYY);
        LocZZ = iniSection.GetIntValue($"PowerUp{i}LocZZ", LocZZ);
        YSort = iniSection.GetIntValue($"PowerUp{i}LocXX", YSort);
    }

    public string ININame { get; set; }
    public int LocXX { get; set; }
    public int LocYY { get; set; }
    public int LocZZ { get; set; }
    public int YSort { get; set; }
}

/// <summary>
/// The image settings of one Phobos Art.Facings entry, read from its own art section.
/// Only the image comes from this section, everything else from the building type's art section.
/// </summary>
public class BuildingArtFacing
{
    public BuildingArtFacing(string artSection)
    {
        ArtSection = artSection;
    }

    public string ArtSection { get; }

    /// <summary>
    /// Image= of the art section, or null if it is not set.
    /// </summary>
    public string Image { get; private set; }

    /// <summary>
    /// Theater= of the art section, or null to use the building type's value.
    /// </summary>
    public bool? Theater { get; private set; }

    /// <summary>
    /// The SHP file name without its extension: Image= if set, otherwise the art section's name.
    /// </summary>
    public string ImageName => string.IsNullOrWhiteSpace(Image) ? ArtSection : Image;

    public void ReadFromIniSection(IniSection iniSection)
    {
        Image = iniSection.GetStringValue(nameof(Image), Image);

        if (iniSection.KeyExists(nameof(Theater)))
            Theater = iniSection.GetBooleanValue(nameof(Theater), false);
    }
}

public class BuildingArtConfig : IArtConfig
{
    public BuildingArtConfig() { }

    public Foundation Foundation { get; set; } = new();
    public int Height { get; set; }
    public bool Remapable => !TerrainPalette;
    public bool NewTheater { get; set; }
    public bool TerrainPalette { get; set; }
    public bool Theater { get; set; }
    public string Image { get; set; }
    public string BibShape { get; set; }
    public List<BuildingAnimArtConfig> BuildingAnimConfigs { get; set; } = new();
    public List<PowerUpAnimArtConfig> PowerUpAnimConfigs { get; set; } = new();
    public AnimType[] Anims { get; set; } = Array.Empty<AnimType>();
    public AnimType[] PowerUpAnims { get; set; } = Array.Empty<AnimType>();
    public AnimType TurretAnim { get; set; }

    /// <summary>
    /// Palette override introduced in Red Alert 2.
    /// </summary>
    public string Palette { get; set; }

    /// <summary>
    /// Image settings of the building type's Phobos Art.Facings entries, in the same order.
    /// </summary>
    public BuildingArtFacing[] ArtFacings { get; set; } = Array.Empty<BuildingArtFacing>();

    private static readonly List<(string Name, string[] Suffixes)> BuildingAnimClasses = new()
    {
        ("ActiveAnim", new [] { "", "Two", "Three", "Four" }),
        ("IdleAnim", new [] { "", "Two" }),
        ("SuperAnim", new [] { "" })
    };

    public void ReadFromIniSection(IniSection iniSection)
    {
        if (iniSection == null)
            return;

        Foundation.ReadFromIniSection(iniSection);
        Height = iniSection.GetIntValue(nameof(Height), Height);
        NewTheater = iniSection.GetBooleanValue(nameof(NewTheater), NewTheater);
        TerrainPalette = iniSection.GetBooleanValue(nameof(TerrainPalette), TerrainPalette);
        Theater = iniSection.GetBooleanValue(nameof(Theater), Theater);
        Image = iniSection.GetStringValue(nameof(Image), Image);
        BibShape = iniSection.GetStringValue(nameof(BibShape), BibShape);
        Palette = iniSection.GetStringValue(nameof(Palette), Palette);

        var anims = new List<BuildingAnimArtConfig>();

        foreach (var animClass in BuildingAnimClasses)
        {
            foreach (var suffix in animClass.Suffixes)
            {
                string animTypeName = iniSection.GetStringValue(animClass.Name + suffix, null);
                if (string.IsNullOrEmpty(animTypeName))
                    continue;

                var animConfig = new BuildingAnimArtConfig();
                animConfig.ReadFromIniSection(iniSection, animClass.Name + suffix);
                anims.Add(animConfig);
            }
        }

        BuildingAnimConfigs = anims;
    }

    public void ReadUpgradeAnims(int upgradeCount, IniSection iniSection)
    {
        if (upgradeCount > PowerUpAnimConfigs.Count)
        {
            for (int i = PowerUpAnimConfigs.Count; i < upgradeCount; i++)
                PowerUpAnimConfigs.Add(new PowerUpAnimArtConfig());
        }

        for (int i = 0; i < upgradeCount; i++)
        {
            PowerUpAnimConfigs[i].ReadFromIniSection(iniSection, i + 1);
        }
    }

    /// <summary>
    /// Reads the image settings of the building type's Phobos Art.Facings entries from an art INI.
    /// An entry keeps the settings an earlier art INI gave its section, so later INIs only override.
    /// </summary>
    public void ReadArtFacings(List<string> artSections, IniFile artIni)
    {
        // Like Phobos, ignore whitespace around the entries and skip empty ones
        var artSectionNames = artSections.Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
        var artFacings = new BuildingArtFacing[artSectionNames.Length];

        for (int i = 0; i < artSectionNames.Length; i++)
        {
            string artSectionName = artSectionNames[i];
            var artFacing = Array.Find(ArtFacings, af => af.ArtSection == artSectionName) ?? new BuildingArtFacing(artSectionName);

            // A missing art section is fine, Phobos then uses the section name as the image name
            var artSection = artIni.GetSection(artSectionName);
            if (artSection != null)
                artFacing.ReadFromIniSection(artSection);

            artFacings[i] = artFacing;
        }

        ArtFacings = artFacings;
    }

    /// <summary>
    /// Performs an action for all cells of the building's foundation.
    /// Does NOT do anything for buildings with 0x0 foundations.
    /// If the action is also desired for them, call
    /// <see cref="DoForFoundationCoordsOrOrigin(Action{Point2D})"/> instead.
    /// </summary>
    public void DoForFoundationCoords(Action<Point2D> action)
    {
        if (Foundation.FoundationCells == null)
            return;

        foreach (var cell in Foundation.FoundationCells)
            action(cell);
    }

    /// <summary>
    /// Performs an action for all cells of the building's foundation.
    /// If the building's foundation is 0x0, then performs the action
    /// for the building's origin cell (offet 0,0) only.
    /// </summary>
    public void DoForFoundationCoordsOrOrigin(Action<Point2D> action)
    {
        if (Foundation.Width == 0 || Foundation.Height == 0)
            action(new Point2D(0, 0));
        else
            DoForFoundationCoords(action);
    }
}
