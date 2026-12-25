using MapEditorLibrary.Misc;
using Microsoft.Xna.Framework;
using System.Globalization;

namespace MapEditorLibrary.CCEngine;

/// <summary>
/// The tiles of a single tile set that belong to a tile set group.
/// </summary>
public class TileSetGroupMember
{
    /// <summary>
    /// Creates a member that includes every tile of the tile set.
    /// </summary>
    public TileSetGroupMember(TileSet tileSet) : this(tileSet, Enumerable.Range(0, tileSet.TilesInSet))
    {
    }

    public TileSetGroupMember(TileSet tileSet, IEnumerable<int> tileIndices)
    {
        TileSet = tileSet;
        TileIndices = tileIndices.ToList();
    }

    public TileSet TileSet { get; }

    /// <summary>
    /// The indices of the included tiles within the tile set, in display order.
    /// </summary>
    public List<int> TileIndices { get; }
}

/// <summary>
/// A named group of tile sets that the user interface lists as a single entry.
/// Groups only affect how tile sets are displayed. A tile set can belong to any number of groups,
/// and a group can include only some of the tiles of a tile set.
/// </summary>
public class TileSetGroup
{
    /// <summary>
    /// Creates a group that represents a single tile set.
    /// </summary>
    public TileSetGroup(TileSet tileSet)
    {
        Name = tileSet.SetName;
        TranslatedName = tileSet.TranslatedName;
        Members = new List<TileSetGroupMember>() { new TileSetGroupMember(tileSet) };
    }

    public TileSetGroup(string name, string translatedName, List<TileSetGroupMember> members)
    {
        Name = name;
        TranslatedName = translatedName;
        Members = members;
    }

    public string Name { get; }
    public string TranslatedName { get; }
    public List<TileSetGroupMember> Members { get; }

    public Color? Color => Members.Count == 1 ? Members[0].TileSet.Color : null;

    /// <summary>
    /// Parses a group from a string in the format "Name,TileSet,TileSet,...", where each TileSet is a tile set index.
    /// The index can be followed by the number of a tile or a range of tiles to include only those, for example "85:3" or "85:1-4".
    /// Tile numbers start from 1, like in tile file names. A tile set can be repeated to include several ranges.
    /// </summary>
    public static TileSetGroup FromString(string value, Theater theater)
    {
        string[] parts = value.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length < 2 || string.IsNullOrEmpty(parts[0]))
            throw new INIConfigException($"Expected a name and tile set indices for tile set group \"{value}\" of theater {theater.UIName}.");

        var members = new List<TileSetGroupMember>();

        for (int i = 1; i < parts.Length; i++)
        {
            var newMember = ParseMember(parts[i], parts[0], theater);
            var existingMember = members.Find(member => member.TileSet == newMember.TileSet);

            if (existingMember == null)
            {
                members.Add(newMember);
                continue;
            }

            if (existingMember.TileIndices.Intersect(newMember.TileIndices).Any())
                throw new INIConfigException($"\"{parts[i]}\" repeats tiles that are already in tile set group \"{parts[0]}\" of theater {theater.UIName}.");

            existingMember.TileIndices.AddRange(newMember.TileIndices);
        }

        return new TileSetGroup(parts[0], Translate("TileSetGroup." + parts[0], parts[0]), members);
    }

    private static TileSetGroupMember ParseMember(string value, string groupName, Theater theater)
    {
        string[] parts = value.Split(':');

        if (parts.Length > 2 || !TryParseNumber(parts[0], out int tileSetIndex) || tileSetIndex >= theater.TileSets.Count)
            throw new INIConfigException($"Invalid tile set index \"{value}\" for tile set group \"{groupName}\" of theater {theater.UIName}.");

        TileSet tileSet = theater.TileSets[tileSetIndex];

        if (parts.Length == 1)
            return new TileSetGroupMember(tileSet);

        string[] range = parts[1].Split('-');

        if (range.Length > 2 || !TryParseNumber(range[0], out int firstTile) || !TryParseNumber(range[^1], out int lastTile) ||
            firstTile < 1 || lastTile < firstTile || lastTile > tileSet.TilesInSet)
        {
            throw new INIConfigException($"Invalid tiles \"{value}\" for tile set group \"{groupName}\" of theater {theater.UIName}. " +
                $"Tile set {tileSetIndex} has tiles from 1 to {tileSet.TilesInSet}.");
        }

        return new TileSetGroupMember(tileSet, Enumerable.Range(firstTile - 1, lastTile - firstTile + 1));
    }

    private static bool TryParseNumber(string value, out int number)
        => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
