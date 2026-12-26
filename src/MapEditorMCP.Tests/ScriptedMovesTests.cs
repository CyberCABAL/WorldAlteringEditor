using MapEditorLibrary.GameMath;
using MapEditorLibrary.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MapEditorMCP.Tests;

[TestClass]
public sealed class ScriptedMovesTests
{
    private const int Move = 3;
    private const int Guard = 5;
    private const int Jump = 6;

    private static void AssertDestinations(int[] expected, params (int Action, int Argument)[] actions)
    {
        var script = new Script("SCRIPT");
        script.Actions.AddRange(actions.Select(action => new ScriptActionEntry(action.Action, action.Argument)));

        List<Point2D> destinations = ScriptedMoves.GetDestinations(script, entry => entry.Action == Move ? new Point2D(entry.Argument, 0) : null);
        CollectionAssert.AreEqual(expected, destinations.Select(cell => cell.X).ToArray());
    }

    [TestMethod]
    public void DestinationsFollowTheOrderOfTheScript() =>
        AssertDestinations([4, 2, 4], (Move, 4), (Guard, 7), (Move, 2), (Move, 4));

    [TestMethod]
    public void LoopsAreClosed() =>
        AssertDestinations([1, 2, 3, 2], (Move, 1), (Move, 2), (Move, 3), (Jump, 2));

    [TestMethod]
    public void SkippedLinesAreNoDestinations() =>
        AssertDestinations([1, 3], (Move, 1), (Jump, 4), (Move, 2), (Move, 3));

    [TestMethod]
    public void JumpsWithoutDestinationsEnd()
    {
        AssertDestinations([], (Guard, 1), (Jump, 1));
        AssertDestinations([1], (Move, 1), (Jump, 0));
        AssertDestinations([1], (Move, 1), (Jump, 9));
        AssertDestinations([], (Jump, 1));
    }
}
