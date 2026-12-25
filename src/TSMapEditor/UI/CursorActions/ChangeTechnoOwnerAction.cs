using MapEditorLibrary.Models;
using MapEditorLibrary.Mutations;
using MapEditorLibrary.Mutations.Classes;
using Microsoft.Xna.Framework;

namespace TSMapEditor.UI.CursorActions;

/// <summary>
/// A cursor action that allows changing the owner of a techno object.
/// </summary>
public class ChangeTechnoOwnerAction : TechnoPaintingAction
{
    public ChangeTechnoOwnerAction(ICursorActionTarget cursorActionTarget) : base(cursorActionTarget)
    {
    }

    public override string GetName() => Translate("Name", "Change Object Owner");

    protected override Color PreviewColor => MutationTarget.ObjectOwner.XNAColor;

    protected override string PreviewText => Translate("Text", "Change Owner");

    protected override bool CanPaint(TechnoBase techno) => techno.Owner != MutationTarget.ObjectOwner;

    protected override Mutation CreateMutation(TechnoBase techno)
        => new ChangeTechnoOwnerMutation(techno, MutationTarget.ObjectOwner, MutationTarget);
}
