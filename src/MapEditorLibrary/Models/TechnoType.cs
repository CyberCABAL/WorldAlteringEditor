using Microsoft.Xna.Framework;
using Rampastring.Tools;

namespace MapEditorLibrary.Models;

public abstract class TechnoType : GameObjectType
{
    public TechnoType(string iniName) : base(iniName)
    {
    }

    public string Image { get; set; }
    public string Owner { get; set; }
    public bool NoShadow { get; set; }

    public int Strength { get; set; }
    public int Cost { get; set; }

    public Weapon Primary { get; set; }
    public Weapon Secondary { get; set; }
    public Weapon ElitePrimary { get; set; }
    public Weapon EliteSecondary { get; set; }
    public int WeaponCount { get; set; }

    public double GuardRange { get; set; }

    public int GapRadiusInCells { get; set; }

    /// <summary>
    /// The color that objects of this type use for their remappable pixels instead of their owner's color. Phobos feature.
    /// </summary>
    [INI(false)]
    public Color? RemapColor { get; set; }

    /// <summary>
    /// Whether the custom colors of this type and its objects are only used under civilian houses. Phobos feature.
    /// </summary>
    [INIKey("RemapColor.CivilianOnly")]
    public bool? RemapColorCivilianOnly { get; set; }

    /// <summary>
    /// The value of <see cref="RemapColorCivilianOnly"/> for types that do not define it.
    /// </summary>
    [INI(false)]
    public bool RemapColorCivilianOnlyDefault { get; set; }

    public override void ReadPropertiesFromIniSection(IniSection iniSection)
    {
        base.ReadPropertiesFromIniSection(iniSection);

        RemapColor = Helpers.TryParseColor(iniSection.GetStringValue(nameof(RemapColor), string.Empty).Split(',')) ?? RemapColor;
    }

    /// <summary>
    /// Returns the custom color of an object of this type, or null if the object uses its owner's color.
    /// </summary>
    /// <param name="objectColor">The color that has been given to the individual object, if any.</param>
    /// <param name="owner">The owner of the object.</param>
    public Color? GetCustomRemapColor(Color? objectColor, House owner)
    {
        bool civilianOnly = RemapColorCivilianOnly ?? RemapColorCivilianOnlyDefault;

        if (civilianOnly && owner?.HouseType?.MultiplayPassive != true)
            return null;

        return objectColor ?? RemapColor;
    }

    public double GetWeaponRange()
    {
        double primaryRange = Primary?.Range ?? 0.0;
        double secondaryRange = Secondary?.Range ?? 0.0;

        return Math.Max(primaryRange, secondaryRange);
    }
}
