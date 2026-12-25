using MapEditorLibrary.Models;
using MapEditorLibrary.Mutations.Classes;
using Microsoft.Xna.Framework;
using TSMapEditor.UI.Controls;

namespace TSMapEditor.UI;

/// <summary>
/// Handles the controls for editing the custom color of an individual object:
/// a text box for the R,G,B value, which is empty if the object has no color of its own,
/// and a swatch that shows the resulting color and opens a color dialog when clicked.
/// </summary>
public class RemapColorEditor
{
    public RemapColorEditor(EditorTextBox textBox, ColorSwatchPanel swatch, ICursorActionTarget cursorActionTarget)
    {
        this.swatch = swatch;
        this.cursorActionTarget = cursorActionTarget;

        colorInput = new ColorInput(textBox, swatch);
        colorInput.Changed += (s, e) => RefreshSwatch();
    }

    private readonly ColorInput colorInput;
    private readonly ColorSwatchPanel swatch;
    private readonly ICursorActionTarget cursorActionTarget;

    private TechnoBase techno;

    public void Open(TechnoBase techno)
    {
        this.techno = techno;
        colorInput.SetColor(techno.RemapColor);
    }

    /// <summary>
    /// Applies the color to the object in a way that can be undone.
    /// An invalid value leaves the object's color unchanged.
    /// </summary>
    public void Apply()
    {
        if (colorInput.TryGetColor(out Color? color) && color != techno.RemapColor)
            cursorActionTarget.MutationManager.PerformMutation(new ChangeRemapColorMutation(cursorActionTarget.MutationTarget, techno, color));
    }

    private void RefreshSwatch()
    {
        if (techno != null)
            swatch.SwatchColor = techno.GetRemapColorWithCustomColor(colorInput.TryGetColor(out Color? color) ? color : techno.RemapColor);
    }
}
