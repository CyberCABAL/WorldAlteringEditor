using MapEditorLibrary;
using Microsoft.Xna.Framework;
using Rampastring.XNAUI;
using System;
using System.Linq;
using TSMapEditor.UI.Controls;

namespace TSMapEditor.UI;

/// <summary>
/// Handles a text box for an R,G,B value, which can be empty for no color,
/// and a swatch that opens a color dialog when clicked.
/// </summary>
public class ColorInput
{
    public ColorInput(EditorTextBox textBox, ColorSwatchPanel swatch)
    {
        this.textBox = textBox;
        this.swatch = swatch;

        textBox.TextChanged += (s, e) => Refresh();
        swatch.LeftClick += Swatch_LeftClick;
    }

    /// <summary>
    /// Raised when the text has changed, including when it has become invalid.
    /// </summary>
    public event EventHandler Changed;

    private readonly EditorTextBox textBox;
    private readonly ColorSwatchPanel swatch;

    public void SetColor(Color? color)
    {
        textBox.Text = color == null ? string.Empty : Helpers.ColorToString(color.Value, false);
        Refresh();
    }

    /// <summary>
    /// Returns false if the text is not a valid color. An empty text is valid and gives a null color.
    /// </summary>
    public bool TryGetColor(out Color? color)
    {
        color = null;

        if (string.IsNullOrWhiteSpace(textBox.Text))
            return true;

        color = Helpers.TryParseColor(textBox.Text.Split(','));
        return color != null;
    }

    private void Refresh()
    {
        textBox.TextColor = TryGetColor(out _) ? UISettings.ActiveSettings.AltColor : Color.Red;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Swatch_LeftClick(object sender, EventArgs e)
    {
#if WINDOWS
        using (var colorDialog = new System.Windows.Forms.ColorDialog())
        {
            // A transparent swatch stands for no color
            Color color = swatch.SwatchColor.A == 0 ? Color.Gray : swatch.SwatchColor;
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
    // The user's own palette in the color dialog, shared by all color inputs while the editor is running
    private static int[] customColors = [];
#endif
}
