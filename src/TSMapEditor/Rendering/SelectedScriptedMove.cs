using MapEditorLibrary.Models;

namespace TSMapEditor.Rendering;

/// <summary>
/// A scripted move that the user has selected by clicking on its arrow, and the script that makes it.
/// </summary>
/// <param name="ClickPosition">The clicked position on the arrow, from 0 (start) to 1 (end).</param>
/// <param name="Number">The number of the script among all scripts under the cursor, starting at 1.</param>
/// <param name="Count">The number of scripts under the cursor.</param>
public readonly record struct SelectedScriptedMove(ScriptedMove Move, Script Script, float ClickPosition, int Number, int Count);
