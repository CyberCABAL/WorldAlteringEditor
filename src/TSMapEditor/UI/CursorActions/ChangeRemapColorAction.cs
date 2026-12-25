using MapEditorLibrary.Models;
using MapEditorLibrary.Mutations;
using MapEditorLibrary.Mutations.Classes;
using Microsoft.Xna.Framework;
using System;

namespace TSMapEditor.UI.CursorActions;

/// <summary>
/// A cursor action that allows changing the custom color of a techno object.
/// </summary>
public class ChangeRemapColorAction : TechnoPaintingAction
{
    public ChangeRemapColorAction(ICursorActionTarget cursorActionTarget) : base(cursorActionTarget)
    {
    }

    public event EventHandler RemapColorChanged;

    /// <summary>
    /// The color to give to objects. If null, the action removes the custom colors of objects.
    /// </summary>
    public Color? RemapColor
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                RemapColorChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    } = Color.Red;

    public override string GetName() => Translate("Name", "Change Object Color");

    protected override Color PreviewColor => RemapColor ?? Color.White;

    protected override string PreviewText => RemapColor == null ? Translate("RemoveText", "Remove Color") : Translate("Text", "Change Color");

    protected override bool CanPaint(TechnoBase techno)
    {
        if (techno.RemapColor == RemapColor)
            return false;

        // Skip objects that would not show the color
        return RemapColor == null ||
            (techno.Remapable() && ((TechnoType)techno.GetObjectType()).GetCustomRemapColor(RemapColor, techno.Owner) == RemapColor);
    }

    protected override Mutation CreateMutation(TechnoBase techno)
        => new ChangeRemapColorMutation(MutationTarget, techno, RemapColor);
}
