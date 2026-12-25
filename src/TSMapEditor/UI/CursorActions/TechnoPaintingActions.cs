namespace TSMapEditor.UI.CursorActions;

/// <summary>
/// The painting actions that are shared by the sidebar's object lists.
/// </summary>
public class TechnoPaintingActions
{
    public TechnoPaintingActions(ICursorActionTarget cursorActionTarget)
    {
        ChangeOwner = new ChangeTechnoOwnerAction(cursorActionTarget);
        ChangeRemapColor = new ChangeRemapColorAction(cursorActionTarget);
    }

    public ChangeTechnoOwnerAction ChangeOwner { get; }
    public ChangeRemapColorAction ChangeRemapColor { get; }
}
