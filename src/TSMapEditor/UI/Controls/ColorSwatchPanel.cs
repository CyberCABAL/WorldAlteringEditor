using Microsoft.Xna.Framework;
using Rampastring.XNAUI;
using Rampastring.XNAUI.XNAControls;

namespace TSMapEditor.UI.Controls;

/// <summary>
/// A clickable panel that is filled with a color.
/// </summary>
public class ColorSwatchPanel : XNAPanel
{
    public ColorSwatchPanel(WindowManager windowManager) : base(windowManager)
    {
        BackgroundTexture = AssetLoader.GetSolidUITexture(Color.White);
        PanelBackgroundDrawMode = PanelBackgroundImageDrawMode.STRETCHED;
    }

    public Color SwatchColor
    {
        get => RemapColor;
        set => RemapColor = value;
    }

    public override void OnLeftClick(InputEventArgs inputEventArgs)
    {
        inputEventArgs.Handled = true;
        base.OnLeftClick(inputEventArgs);
    }
}
