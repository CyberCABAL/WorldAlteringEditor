using MapEditorLibrary.CCEngine;
using MapEditorLibrary.CCEngine.TileData;
using MapEditorLibrary.GameMath;
using MapEditorLibrary.Misc;
using Microsoft.Xna.Framework;
using TerrainCell = MapEditorLibrary.Models.ConnectedTileConnectionFinder.TerrainCell;

namespace MapEditorLibrary.Models;

/// <summary>
/// Repairs roads that are cut when a tile, such as a junction, is placed over them.
/// The remains of the cut tiles are replaced with tiles that connect to the placed tile.
/// </summary>
public sealed class ConnectedTileAutoConnector
{
    /// <summary>
    /// How many tiles beyond a cut one can be replaced when the road doesn't line up with the placed tile.
    /// </summary>
    private const int MaxExtraReplacedTiles = 2;

    private const int SearchMargin = 2;
    private const float MaxDetourFactor = 1.25f;
    private const float MaxDetourLength = 1.5f;

    private const float RoadSampleStep = 0.05f;
    private const float RoadSampleSideOffset = 0.1f;
    private const float MinRoadLengthInCell = 0.4f;

    public readonly record struct CellChange(Point2D Cell, int TileIndex, byte SubTileIndex);

    private sealed record TileInfo(ConnectedTileType Type, ConnectedTile Tile, ITileImage Image, Point2D[] RoadCells);

    private readonly record struct Piece(TileInfo Info, Point2D Location)
    {
        public ConnectedTile Tile => Info.Tile;
        public TileConnectionPoint[] ConnectionPoints => Info.Tile.ConnectionPoints;
        public Point2D GetPointCoords(int index) => Location + ConnectionPoints[index].CoordinateOffset;
    }

    /// <summary>
    /// A place where a road has to be continued from, because the tiles leading to it are being replaced.
    /// </summary>
    private sealed record RoadEnd(Piece CutPiece, int CutPointIndex, Piece LastPiece, int PointIndex, Piece[] ReplacedPieces)
    {
        public Point2D Coords => LastPiece.GetPointCoords(PointIndex);
        public TileConnectionPoint Point => LastPiece.ConnectionPoints[PointIndex];
    }

    private readonly Dictionary<int, TileInfo> tileInfos = new();

    /// <summary>
    /// The undamaged variant of each tile.
    /// </summary>
    private readonly Dictionary<ConnectedTile, TileInfo> firstVariants = new();

    private readonly Func<Point2D, TerrainCell?> getTerrain;

    public ConnectedTileAutoConnector(IEnumerable<ConnectedTileType> types, Theater theater,
        Func<int, ITileImage> getTileImage, Func<Point2D, TerrainCell?> getTerrain)
    {
        this.getTerrain = getTerrain;

        foreach (ConnectedTileType type in types)
        {
            // Junctions with other types of roads are left alone, as only roads of a single type can be repaired
            foreach (ConnectedTile tile in type.Tiles.Where(tile => tile.ConnectionPoints.All(point => point.TypeName == type.IniName)))
            {
                TileSet tileSet = theater.TileSets.Find(tileSet => tileSet.SetName == tile.TileSetName && tileSet.AllowToPlace)
                    ?? throw new INIConfigException($"Tile Set {tile.TileSetName} not found for connected tiles.");

                foreach (int indexInSet in tile.IndicesInTileSet)
                {
                    if (indexInSet >= tileSet.LoadedTileCount)
                        continue;

                    int tileIndex = tileSet.StartTileIndex + indexInSet;
                    ITileImage image = getTileImage(tileIndex);
                    var info = new TileInfo(type, tile, image, GetRoadCells(tile, image));

                    tileInfos.TryAdd(tileIndex, info);
                    firstVariants.TryAdd(tile, info);
                }
            }
        }
    }

    public static IEnumerable<ConnectedTileType> GetSupportedTypes(Map map)
    {
        return map.EditorConfig.ConnectedTileTypes.Where(type => type.AutoConnect && type.IsLegal &&
            type.AllowedTheaters.Exists(theaterName => theaterName.Equals(map.TheaterName, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Returns the terrain changes that reconnect the roads cut by placing a tile.
    /// Doesn't include the placed tile, and has to be called before the tile is placed.
    /// </summary>
    public IReadOnlyCollection<CellChange> GetChanges(Point2D location, int tileIndex, int level)
    {
        if (!tileInfos.TryGetValue(tileIndex, out TileInfo placedInfo))
            return Array.Empty<CellChange>();

        return new Repair(this, new Piece(placedInfo, location), level).Run();
    }

    /// <summary>
    /// Finds the cells that the road itself passes through, leaving out the corners that only have ground.
    /// </summary>
    private static Point2D[] GetRoadCells(ConnectedTile tile, ITileImage image)
    {
        Vector2[] edges = tile.ConnectionPoints.Select(GetRoadEdge).ToArray();

        Vector2 center;
        if (edges.Length == 1)
        {
            center = edges[0] - GetDirection(tile.ConnectionPoints[0]).ToXNAVector();
        }
        else
        {
            center = edges.Aggregate(Vector2.Zero, (sum, edge) => sum + edge) / edges.Length;
        }

        var roadLengths = new Dictionary<(Point2D Cell, int Side), float>();

        foreach (Vector2 edge in edges)
        {
            Vector2 line = center - edge;
            float length = line.Length();
            if (length < RoadSampleStep)
                continue;

            Vector2 direction = line / length;
            Vector2 sideOffset = new Vector2(-direction.Y, direction.X) * RoadSampleSideOffset;

            for (float distance = RoadSampleStep / 2; distance < length; distance += RoadSampleStep)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 sample = edge + direction * distance + sideOffset * side;
                    var key = (new Point2D((int)MathF.Floor(sample.X), (int)MathF.Floor(sample.Y)), side);
                    roadLengths[key] = roadLengths.GetValueOrDefault(key) + RoadSampleStep;
                }
            }
        }

        var tileCells = GetCells(image).Select(cell => cell.Offset).ToHashSet();

        return roadLengths.Where(pair => pair.Value >= MinRoadLengthInCell).Select(pair => pair.Key.Cell)
            .Distinct().Where(tileCells.Contains).ToArray();
    }

    /// <summary>
    /// Returns the position where the middle of the road crosses the edge of the tile.
    /// </summary>
    private static Vector2 GetRoadEdge(TileConnectionPoint point)
    {
        Point2D direction = GetDirection(point);
        int x = point.CoordinateOffset.X;
        int y = point.CoordinateOffset.Y;

        if (direction.X == 0)
            return new Vector2(x + 1, direction.Y > 0 ? y + 1 : y);

        if (direction.Y == 0)
            return new Vector2(direction.X > 0 ? x + 1 : x, y);

        return new Vector2(direction.X > 0 ? x + 1 : x, direction.Y > 0 ? y + 1 : y);
    }

    private static Point2D GetDirection(TileConnectionPoint point)
        => Helpers.VisualDirectionToPoint(Helpers.GetDirectionsInMask(point.ConnectionMask)[0]);

    private static IEnumerable<(Point2D Offset, byte SubTileIndex)> GetCells(ITileImage image)
    {
        for (int i = 0; i < image.SubTileCount; i++)
        {
            if (image.GetSubTileCoordOffset(i) is Point2D offset)
                yield return (offset, (byte)i);
        }
    }

    private static int Dot(Point2D first, Point2D second) => first.X * second.X + first.Y * second.Y;

    private static float Distance(Point2D first, Point2D second)
        => Vector2.Distance(first.ToXNAVector(), second.ToXNAVector());

    /// <summary>
    /// Repairs the roads around a single placed tile.
    /// </summary>
    private sealed class Repair
    {
        public Repair(ConnectedTileAutoConnector owner, Piece placedPiece, int level)
        {
            this.owner = owner;
            this.placedPiece = placedPiece;
            this.level = level;

            type = placedPiece.Info.Type;
            placedCells = GetCells(placedPiece.Info.Image).Select(cell => placedPiece.Location + cell.Offset).ToHashSet();
        }

        private readonly ConnectedTileAutoConnector owner;
        private readonly Piece placedPiece;
        private readonly int level;
        private readonly ConnectedTileType type;
        private readonly HashSet<Point2D> placedCells;

        private readonly Dictionary<Point2D, CellChange> changes = new();
        private readonly List<int> openArms = new();
        private readonly List<RoadEnd> openEnds = new();
        private readonly HashSet<(Piece CutPiece, int CutPointIndex)> reroutedPoints = new();

        public IReadOnlyCollection<CellChange> Run()
        {
            List<Piece> cutPieces = placedCells.Select(GetPiece).Where(piece => piece.HasValue).Select(piece => piece.Value)
                .Distinct().Where(IsCut).ToList();

            if (cutPieces.Count == 0)
                return Array.Empty<CellChange>();

            FindOpenEnds(cutPieces);
            FindOpenArms(cutPieces);

            for (int extraTiles = 0; extraTiles <= MaxExtraReplacedTiles; extraTiles++)
            {
                if (extraTiles > 0)
                    ExtendOpenEnds();

                ConnectArmsToEnds(extraTiles);
            }

            foreach (Piece cutPiece in cutPieces)
            {
                if (cutPiece.Tile.IsEndingPiece && (openEnds.Exists(end => end.CutPiece == cutPiece) || !TryCapRoad(cutPiece)))
                    continue;

                ClearRemains(cutPiece);
            }

            return changes.Values;
        }

        private bool IsCut(Piece piece) => piece.Info.RoadCells.Any(offset => placedCells.Contains(piece.Location + offset));

        /// <summary>
        /// Returns the tile that a cell belongs to, or null if it isn't part of a road on the level of the placed tile.
        /// </summary>
        private Piece? GetPiece(Point2D cell)
        {
            if (changes.ContainsKey(cell) || owner.getTerrain(cell) is not TerrainCell terrain || terrain.Level != level)
                return null;

            if (!owner.tileInfos.TryGetValue(terrain.TileIndex, out TileInfo info) || info.Type != type)
                return null;

            if (info.Image.GetSubTileCoordOffset(terrain.SubTileIndex) is not Point2D offset)
                return null;

            return new Piece(info, cell - offset);
        }

        private void FindOpenEnds(List<Piece> cutPieces)
        {
            foreach (Piece piece in cutPieces)
            {
                for (int i = 0; i < piece.ConnectionPoints.Length; i++)
                {
                    if (!cutPieces.Exists(other => other != piece && FindMeetingPoint(piece, i, other) >= 0))
                        openEnds.Add(new RoadEnd(piece, i, piece, i, new[] { piece }));
                }
            }
        }

        private void FindOpenArms(List<Piece> cutPieces)
        {
            for (int i = 0; i < placedPiece.ConnectionPoints.Length; i++)
            {
                Point2D coords = placedPiece.GetPointCoords(i);
                byte mask = placedPiece.ConnectionPoints[i].ConnectionMask;

                // The arm can end exactly where a cut tile did
                int endIndex = openEnds.FindIndex(end => end.Coords == coords && (end.Point.ConnectionMask & mask) != 0);
                if (endIndex >= 0)
                {
                    openEnds.RemoveAt(endIndex);
                    continue;
                }

                if (FindNeighbor(placedPiece, i, cutPieces) == null)
                    openArms.Add(i);
            }
        }

        private static int FindMeetingPoint(Piece piece, int pointIndex, Piece other)
        {
            for (int i = 0; i < other.ConnectionPoints.Length; i++)
            {
                if (ConnectedTilePlanner.ConnectionPointsMeet(piece.GetPointCoords(pointIndex), piece.ConnectionPoints[pointIndex],
                    other.GetPointCoords(i), other.ConnectionPoints[i]))
                {
                    return i;
                }
            }

            return -1;
        }

        private (Piece Piece, int PointIndex)? FindNeighbor(Piece piece, int pointIndex, IReadOnlyCollection<Piece> ignoredPieces)
        {
            Point2D neighborCell = piece.GetPointCoords(pointIndex) + GetDirection(piece.ConnectionPoints[pointIndex]);

            // The connection point itself can be on an empty cell of the neighbor
            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    if (GetPiece(neighborCell + new Point2D(x, y)) is not Piece neighbor || ignoredPieces.Contains(neighbor))
                        continue;

                    int neighborPointIndex = FindMeetingPoint(piece, pointIndex, neighbor);
                    if (neighborPointIndex >= 0)
                        return (neighbor, neighborPointIndex);
                }
            }

            return null;
        }

        /// <summary>
        /// Gives up one more tile of each road that couldn't be connected yet.
        /// </summary>
        private void ExtendOpenEnds()
        {
            for (int i = 0; i < openEnds.Count; i++)
            {
                RoadEnd end = openEnds[i];

                if (FindNeighbor(end.LastPiece, end.PointIndex, end.ReplacedPieces) is not (Piece neighbor, int pointIndex) ||
                    !neighbor.Tile.IsLinear || IsCut(neighbor))
                {
                    continue;
                }

                openEnds[i] = new RoadEnd(end.CutPiece, end.CutPointIndex, neighbor, 1 - pointIndex, end.ReplacedPieces.Append(neighbor).ToArray());
            }
        }

        private void ConnectArmsToEnds(int extraTiles)
        {
            // Roads that couldn't be extended any further have already been tried
            var ends = openEnds.Where(end => end.ReplacedPieces.Length == extraTiles + 1).ToList();
            var candidates = openArms.SelectMany(arm => ends.Select(end => (Arm: arm, End: end)))
                .Where(candidate => IsFacing(candidate.Arm, candidate.End))
                .OrderBy(candidate => Distance(placedPiece.GetPointCoords(candidate.Arm), candidate.End.Coords)).ToList();

            foreach (var (arm, end) in candidates)
            {
                if (openArms.Contains(arm) && openEnds.Contains(end) && TryConnect(arm, end))
                {
                    openArms.Remove(arm);
                    openEnds.Remove(end);

                    if (extraTiles > 0)
                        reroutedPoints.Add((end.CutPiece, end.CutPointIndex));
                }
            }
        }

        private bool IsFacing(int arm, RoadEnd end)
        {
            Point2D offset = end.Coords - placedPiece.GetPointCoords(arm);

            return Dot(offset, GetDirection(placedPiece.ConnectionPoints[arm])) > 0 && Dot(offset, GetDirection(end.Point)) > 0;
        }

        private bool TryConnect(int arm, RoadEnd end)
        {
            Point2D start = placedPiece.GetPointCoords(arm);
            HashSet<Point2D> freeCells = end.ReplacedPieces.SelectMany(GetRemainingCells).ToHashSet();

            // The corners of the old tiles might have been covered by other terrain, which is then left as it is
            HashSet<Point2D> replacedCells = end.ReplacedPieces.SelectMany(piece => GetCells(piece.Info.Image).Select(cell => piece.Location + cell.Offset))
                .Where(cell => !placedCells.Contains(cell) && !changes.ContainsKey(cell)).ToHashSet();

            int minX = Math.Min(start.X, end.Coords.X) - SearchMargin;
            int maxX = Math.Max(start.X, end.Coords.X) + SearchMargin;
            int minY = Math.Min(start.Y, end.Coords.Y) - SearchMargin;
            int maxY = Math.Max(start.Y, end.Coords.Y) + SearchMargin;

            bool CanPlaceOnCell(Point2D cell) => cell.X >= minX && cell.X <= maxX && cell.Y >= minY && cell.Y <= maxY &&
                (replacedCells.Contains(cell) || CanReplaceCell(cell, freeCells));

            ConnectedTilePlanResult result = ConnectedTilePlanner.Plan(type, new[] { start, end.Coords + GetDirection(end.Point) },
                ConnectedTileSide.Front, 0, false, false, _ => true, null,
                new ConnectedTileAnchor(placedPiece.Tile, placedPiece.Location, arm, level), GetAnchorBeyondEnd(end), CanPlaceOnCell);

            if (!result.IsSuccess || IsDetour(result.Plan, start, end.Coords))
                return false;

            Piece[] newPieces = result.Plan.Placements.Select(placement => new Piece(owner.firstVariants[placement.Tile], placement.Location)).ToArray();

            if (!newPieces.All(piece => piece.Info.RoadCells.All(offset => CanReplaceCell(piece.Location + offset, freeCells))))
                return false;

            CellChange[] newCells = newPieces.SelectMany(GetCellChanges).Where(change => CanReplaceCell(change.Cell, freeCells)).ToArray();

            foreach (Piece extraPiece in end.ReplacedPieces.Where(piece => piece != end.CutPiece))
                ClearRemains(extraPiece);

            foreach (CellChange change in newCells)
                changes[change.Cell] = change;

            return true;
        }

        /// <summary>
        /// Makes up a tile that continues the road from its end, so that the end doesn't depend on
        /// what is there on the map. It could be a slope, or nothing at all.
        /// </summary>
        private ConnectedTileAnchor GetAnchorBeyondEnd(RoadEnd end)
        {
            Point2D coords = end.Coords + GetDirection(end.Point);

            return type.Tiles.Where(tile => tile.IsLinear)
                .SelectMany(tile => tile.ConnectionPoints.Select(point => new ConnectedTileAnchor(tile, coords - point.CoordinateOffset, point.Index, level)))
                .Where(anchor => (anchor.ConnectionPoint.ReversedConnectionMask & end.Point.ConnectionMask) != 0)
                .OrderByDescending(anchor => (anchor.Tile.ConnectionPoints[0].ReversedConnectionMask & anchor.Tile.ConnectionPoints[1].ConnectionMask) != 0)
                .ThenBy(anchor => anchor.Tile.Foundation.Count).First();
        }

        private static bool IsDetour(ConnectedTilePlan plan, Point2D start, Point2D end)
        {
            float length = 0f;
            Point2D previous = start;

            foreach (ConnectedTilePlacement placement in plan.Placements)
            {
                length += Distance(previous, placement.EntryCoordinates.Value) +
                    Distance(placement.EntryCoordinates.Value, placement.ExitCoordinates.Value);

                previous = placement.ExitCoordinates.Value;
            }

            return length > Distance(start, end) * MaxDetourFactor + MaxDetourLength;
        }

        /// <summary>
        /// Handles a road that ended in the tile that was cut. If an arm of the placed tile points towards the end,
        /// a shorter ending is added to it. Returns false if none fits, in which case the old remains should be left alone.
        /// </summary>
        private bool TryCapRoad(Piece cutEnding)
        {
            byte endingMask = cutEnding.ConnectionPoints[0].ReversedConnectionMask;
            int arm = openArms.FindIndex(arm => (placedPiece.ConnectionPoints[arm].ConnectionMask & endingMask) != 0);
            if (arm < 0)
                return true;

            TileConnectionPoint armPoint = placedPiece.ConnectionPoints[openArms[arm]];
            Point2D coords = placedPiece.GetPointCoords(openArms[arm]) + GetDirection(armPoint);
            HashSet<Point2D> freeCells = GetRemainingCells(cutEnding).ToHashSet();

            Piece? ending = owner.tileInfos.Values
                .Where(info => info.Type == type && info.Tile.IsEndingPiece && !info.Tile.RecognizeOnly &&
                    (info.Tile.ConnectionPoints[0].ReversedConnectionMask & armPoint.ConnectionMask) != 0)
                .Select(info => new Piece(info, coords - info.Tile.ConnectionPoints[0].CoordinateOffset))
                .Where(piece => GetCells(piece.Info.Image).All(cell => CanReplaceCell(piece.Location + cell.Offset, freeCells)))
                .OrderByDescending(piece => GetCells(piece.Info.Image).Count())
                .Select(piece => (Piece?)piece).FirstOrDefault();

            if (!ending.HasValue)
                return false;

            openArms.RemoveAt(arm);

            foreach (CellChange change in GetCellChanges(ending.Value))
                changes[change.Cell] = change;

            return true;
        }

        private bool CanReplaceCell(Point2D cell, HashSet<Point2D> freeCells)
        {
            if (placedCells.Contains(cell) || changes.ContainsKey(cell))
                return false;

            return freeCells.Contains(cell) ||
                (owner.getTerrain(cell) is TerrainCell terrain && terrain.TileIndex == 0 && terrain.Level == level);
        }

        /// <summary>
        /// Returns the cells of a tile that haven't been covered by other tiles.
        /// </summary>
        private IEnumerable<Point2D> GetRemainingCells(Piece piece)
        {
            return GetCells(piece.Info.Image).Select(cell => piece.Location + cell.Offset)
                .Where(cell => !placedCells.Contains(cell) && GetPiece(cell) == piece);
        }

        /// <summary>
        /// Clears what is left of a tile. If one of its road ends couldn't be connected, only clears
        /// the parts of the road that now take another route, so that the rest stays visible.
        /// </summary>
        private void ClearRemains(Piece piece)
        {
            bool hasOpenEnds = openEnds.Exists(end => end.CutPiece == piece);

            foreach (Point2D cell in GetRemainingCells(piece).ToList())
            {
                int nearestPointIndex = Enumerable.Range(0, piece.ConnectionPoints.Length).MinBy(i => Distance(piece.GetPointCoords(i), cell));

                if (!hasOpenEnds || reroutedPoints.Contains((piece, nearestPointIndex)))
                    changes[cell] = new CellChange(cell, 0, 0);
            }
        }

        private static IEnumerable<CellChange> GetCellChanges(Piece piece)
        {
            return GetCells(piece.Info.Image).Select(cell => new CellChange(piece.Location + cell.Offset, piece.Info.Image.TileID, cell.SubTileIndex));
        }
    }
}
