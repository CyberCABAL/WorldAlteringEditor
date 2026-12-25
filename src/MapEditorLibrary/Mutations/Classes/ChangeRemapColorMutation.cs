using MapEditorLibrary.Models;
using Microsoft.Xna.Framework;

namespace MapEditorLibrary.Mutations.Classes;

/// <summary>
/// A mutation that changes the custom color of an individual
/// building/vehicle/infantry/aircraft.
/// </summary>
public class ChangeRemapColorMutation : Mutation
{
    /// <param name="mutationTarget">The target of the mutation.</param>
    /// <param name="techno">The object to change the color of.</param>
    /// <param name="color">The new color, or null to remove the object's custom color.</param>
    public ChangeRemapColorMutation(IMutationTarget mutationTarget, TechnoBase techno, Color? color) : base(mutationTarget)
    {
        this.techno = techno;
        this.oldColor = techno.RemapColor;
        this.newColor = color;
    }

    private readonly TechnoBase techno;
    private readonly Color? oldColor;
    private readonly Color? newColor;

    public override string GetDisplayString()
    {
        return string.Format(Translate(this, "DisplayString",
            "Change color of {0} at {1}"),
                techno.GetObjectType().GetEditorDisplayName(), techno.Position);
    }

    public override void Perform()
    {
        techno.RemapColor = newColor;
        MutationTarget.AddRefreshPoint(techno.Position);
    }

    public override void Undo()
    {
        techno.RemapColor = oldColor;
        MutationTarget.AddRefreshPoint(techno.Position);
    }
}
