using MapEditorLibrary.GameMath;
using MapEditorLibrary.Models;
using MapEditorLibrary.Models.Enums;

namespace MapEditorLibrary.Mutations.Classes;

/// <summary>
/// A mutation that moves a game object on the map.
/// </summary>
public class MoveObjectMutation : Mutation
{
    public MoveObjectMutation(IMutationTarget mutationTarget, IMovable movable, Point2D newPosition) : base(mutationTarget)
    {
        this.movable = movable;
        oldPosition = movable.Position;
        this.newPosition = newPosition;

        if (movable is Infantry infantry)
            oldSubCell = infantry.SubCell;
    }

    private IMovable movable;
    private Point2D oldPosition;
    private Point2D newPosition;
    private SubCell oldSubCell = SubCell.None;

    private void MoveObject(Point2D position)
    {
        switch (movable.WhatAmI())
        {
            case RTTIType.Aircraft:
                MutationTarget.Map.MoveAircraft((Aircraft)movable, position);
                break;
            case RTTIType.Building:
                MutationTarget.Map.MoveBuilding((Structure)movable, position);
                break;
            case RTTIType.Unit:
                MutationTarget.Map.MoveUnit((Unit)movable, position);
                break;
            case RTTIType.Infantry:
                MutationTarget.Map.MoveInfantry((Infantry)movable, position, oldSubCell);
                break;
            case RTTIType.Terrain:
                MutationTarget.Map.MoveTerrainObject((TerrainObject)movable, position);
                break;
            case RTTIType.Waypoint:
                MutationTarget.Map.MoveWaypoint((Waypoint)movable, position);
                break;
            case RTTIType.CellTag:
                MutationTarget.Map.MoveCellTag((CellTag)movable, position);
                break;
        }

        MutationTarget.AddRefreshPoint(newPosition);
        MutationTarget.AddRefreshPoint(oldPosition);
    }

    public override string GetDisplayString()
    {
        return string.Format(Translate(this, "DisplayString", "Move {0} from {1} to {2}"),
            movable.WhatAmI(), oldPosition, newPosition);
    }

    public override void Perform()
    {
        MoveObject(newPosition);
    }

    public override void Undo()
    {
        MoveObject(oldPosition);
    }
}
