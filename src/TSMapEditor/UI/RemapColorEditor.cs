using MapEditorLibrary;
using MapEditorLibrary.Models;
using MapEditorLibrary.Mutations.Classes;
using Microsoft.Xna.Framework;
using Rampastring.XNAUI;
using System;
using System.Linq;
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
        this.textBox = textBox;
        this.swatch = swatch;
        this.cursorActionTarget = cursorActionTarget;

        textBox.TextChanged += (s, e) => RefreshSwatch();
        swatch.LeftClick += Swatch_LeftClick;
    }

    private readonly EditorTextBox textBox;
    private readonly ColorSwatchPanel swatch;
    private readonly ICursorActionTarget cursorActionTarget;

    private TechnoBase techno;

    public void Open(TechnoBase techno)
    {
        this.techno = techno;
        SetColor(techno.RemapColor);
    }

    /// <summary>
    /// Applies the color to the object in a way that can be undone.
    /// An invalid value leaves the object's color unchanged.
    /// </summary>
    public void Apply()
    {
        if (TryGetColor(out Color? color) && color != techno.RemapColor)
            cursorActionTarget.MutationManager.PerformMutation(new ChangeRemapColorMutation(cursorActionTarget.MutationTarget, techno, color));
    }

    private void SetColor(Color? color)
    {
        textBox.Text = color == null ? string.Empty : Helpers.ColorToString(color.Value, false);
        RefreshSwatch();
    }

    private bool TryGetColor(out Color? color)
    {
        color = null;

        if (string.IsNullOrWhiteSpace(textBox.Text))
            return true;

        color = Helpers.TryParseColor(textBox.Text.Split(','));
        return color != null;
    }

    private void RefreshSwatch()
    {
        bool isValid = TryGetColor(out Color? color);
        textBox.TextColor = isValid ? UISettings.ActiveSettings.AltColor : Color.Red;

        if (techno != null)
            swatch.SwatchColor = techno.GetRemapColorWithCustomColor(isValid ? color : techno.RemapColor);
    }

    private void Swatch_LeftClick(object sender, EventArgs e)
    {
#if WINDOWS
        using (var colorDialog = new System.Windows.Forms.ColorDialog())
        {
            Color color = swatch.SwatchColor;
            colorDialog.Color = System.Drawing.Color.FromArgb(color.R, color.G, color.B);
            colorDialog.CustomColors = customColors;
            colorDialog.FullOpen = true;

            if (colorDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                SetColor(new Color(colorDialog.Color.R, colorDialog.Color.G, colorDialog.Color.B));

            customColors = colorDialog.CustomColors.ToArray();
        }
#endif
    }

#if WINDOWS
    // The user's own palette in the color dialog, shared by all windows while the editor is running
    private static int[] customColors = [];
#endif
}
