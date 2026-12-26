using MapEditorLibrary;
using MapEditorLibrary.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rampastring.Tools;

namespace MapEditorMCP.Tests;

[TestClass]
public sealed class LinkedCopiesTests
{
    private const int Move = 3;
    private const int Patrol = 16;
    private const int Flash = 50;

    private static Script CreateScript(string id, params (int Action, int Argument)[] actions)
    {
        var script = new Script(id) { Name = "Script " + id };
        script.Actions.AddRange(actions.Select(action => new ScriptActionEntry(action.Action, action.Argument)));
        return script;
    }

    /// <summary>
    /// Creates a main script and linked copies that only have their own waypoints.
    /// </summary>
    private static List<Script> CreateLinkedScripts(params int[] copyWaypoints)
    {
        var scripts = new List<Script>() { CreateScript("MAIN", (Move, 1), (Flash, 10)) };

        foreach (int waypoint in copyWaypoints)
        {
            Script copy = ScriptLinks.CreateCopy(scripts[0], "COPY" + waypoint);
            scripts.Add(copy);
            ScriptLinks.SetArgument(scripts, copy, copy.Actions[0], waypoint);
        }

        return scripts;
    }

    private static void AssertActions(Script script, params (int Action, int Argument)[] expected) =>
        CollectionAssert.AreEqual(expected, script.Actions.Select(entry => (entry.Action, entry.Argument)).ToArray(), script.ININame);

    [TestMethod]
    public void ScriptCopiesFollowTheMainScriptButKeepTheirOwnParameters()
    {
        List<Script> scripts = CreateLinkedScripts(2, 3);
        ScriptLinks.SetArgument(scripts, scripts[0], scripts[0].Actions[1], 25);
        ScriptLinks.SetArgument(scripts, scripts[0], scripts[0].Actions[0], 9);

        AssertActions(scripts[0], (Move, 9), (Flash, 25));
        AssertActions(scripts[1], (Move, 2), (Flash, 25));
        AssertActions(scripts[2], (Move, 3), (Flash, 25));
    }

    [TestMethod]
    [DataRow("Move 57", 57, 58, "Move 58")]
    [DataRow("Move 57", 57, 60, "Move 60")]
    [DataRow("Attack 16 Return to 14", 14, 15, "Attack 16 Return to 15")]
    [DataRow("SEAL 2", 12, 13, "SEAL 3")]
    public void CloneNamesFollowTheWaypoint(string name, int oldWaypoint, int newWaypoint, string expected) =>
        Assert.AreEqual(expected, Helpers.GetNameForClone(name, oldWaypoint, newWaypoint));

    [TestMethod]
    public void OverrideSurvivesTheMainValuePassingThroughTheSameValue()
    {
        List<Script> scripts = CreateLinkedScripts(2);
        ScriptLinks.SetArgument(scripts, scripts[0], scripts[0].Actions[0], 2);
        ScriptLinks.SetArgument(scripts, scripts[0], scripts[0].Actions[0], 20);

        AssertActions(scripts[1], (Move, 2), (Flash, 10));
    }

    [TestMethod]
    public void InsertedMovedAndRemovedActionsKeepOverridesOnTheRightAction()
    {
        List<Script> scripts = CreateLinkedScripts(2);
        Script main = scripts[0];

        main.Actions.Insert(0, new ScriptActionEntry(Move, 7));
        ScriptLinks.SyncCopies(scripts, main);
        AssertActions(scripts[1], (Move, 7), (Move, 2), (Flash, 10));

        main.Actions.Reverse();
        ScriptLinks.SyncCopies(scripts, main);
        AssertActions(scripts[1], (Flash, 10), (Move, 2), (Move, 7));

        main.Actions.RemoveAt(1);
        ScriptLinks.SyncCopies(scripts, main);
        AssertActions(scripts[1], (Flash, 10), (Move, 7));
    }

    [TestMethod]
    public void ChangedActionTypeKeepsOverridesOnlyIfAsked()
    {
        List<Script> scripts = CreateLinkedScripts(2);

        ScriptLinks.SetAction(scripts, scripts[0], scripts[0].Actions[0], Patrol, true);
        AssertActions(scripts[1], (Patrol, 2), (Flash, 10));

        ScriptLinks.SetAction(scripts, scripts[0], scripts[0].Actions[0], Flash, false);
        AssertActions(scripts[1], (Flash, 1), (Flash, 10));
    }

    [TestMethod]
    public void LinkingAddsMissingActionsAndKeepsOwnParameters()
    {
        Script main = CreateScript("MAIN", (Move, 1), (Flash, 10));
        Script other = CreateScript("OTHER", (Move, 5));
        ScriptLinks.Link(other, main);

        AssertActions(other, (Move, 5), (Flash, 10));
        Assert.IsTrue(other.Actions[0].IsArgumentOverridden);
        Assert.IsFalse(other.Actions[1].IsArgumentOverridden);
    }

    [TestMethod]
    public void ResettingAndApplyingParameters()
    {
        List<Script> scripts = CreateLinkedScripts(2, 3);

        ScriptLinks.SetArgument(scripts, scripts[1], scripts[1].Actions[1], 40);
        ScriptLinks.ApplyArgumentToMain(scripts, scripts[1], scripts[1].Actions[1]);
        ScriptLinks.ResetArgument(scripts[2].Actions[0]);

        AssertActions(scripts[0], (Move, 1), (Flash, 40));
        AssertActions(scripts[1], (Move, 2), (Flash, 40));
        AssertActions(scripts[2], (Move, 1), (Flash, 40));
    }

    [TestMethod]
    public void CopyOfACopyIsLinkedToTheSameMainScript()
    {
        List<Script> scripts = CreateLinkedScripts(2);
        Script second = ScriptLinks.CreateCopy(scripts[1], "SECOND");
        Script independent = scripts[1].Clone("INDEPENDENT");
        scripts.Add(second);
        scripts.Add(independent);
        ScriptLinks.SetArgument(scripts, scripts[0], scripts[0].Actions[0], 8);
        ScriptLinks.SetArgument(scripts, scripts[0], scripts[0].Actions[1], 30);

        Assert.AreSame(scripts[0], second.LinkedMain);
        AssertActions(second, (Move, 2), (Flash, 30));
        Assert.IsNull(independent.LinkedMain);
        AssertActions(independent, (Move, 2), (Flash, 10));
    }

    [TestMethod]
    public void FirstCopyReplacesARemovedMainScript()
    {
        List<Script> scripts = CreateLinkedScripts(2, 3, 4);
        ScriptLinks.ResetArgument(scripts[3].Actions[0]);
        Script removed = scripts[0];
        scripts.RemoveAt(0);
        ScriptLinks.HandleRemoved(scripts, removed);

        // The values of all scripts stay the same
        AssertActions(scripts[0], (Move, 2), (Flash, 10));
        AssertActions(scripts[1], (Move, 3), (Flash, 10));
        AssertActions(scripts[2], (Move, 1), (Flash, 10));

        ScriptLinks.SetArgument(scripts, scripts[0], scripts[0].Actions[1], 60);
        ScriptLinks.SetArgument(scripts, scripts[0], scripts[0].Actions[0], 90);
        AssertActions(scripts[1], (Move, 3), (Flash, 60));
        AssertActions(scripts[2], (Move, 1), (Flash, 60));
    }

    [TestMethod]
    public void LinkingAMainScriptTakesItsCopiesAlong()
    {
        List<Script> scripts = CreateLinkedScripts(2);
        Script newMain = CreateScript("NEW", (Move, 50), (Flash, 99));
        scripts.Add(newMain);
        ScriptLinks.LinkWithCopies(scripts, scripts[0], newMain);

        Assert.AreSame(newMain, scripts[0].LinkedMain);
        Assert.AreSame(newMain, scripts[1].LinkedMain);
        AssertActions(scripts[0], (Move, 1), (Flash, 10));
        AssertActions(scripts[1], (Move, 2), (Flash, 10));
    }

    [TestMethod]
    public void ReplacedMainScriptPassesItsContentsOn()
    {
        List<Script> scripts = CreateLinkedScripts(2);
        scripts[0].Actions.Clear();
        scripts[0].Actions.AddRange([new ScriptActionEntry(Move, 6), new ScriptActionEntry(11, 5), new ScriptActionEntry(Flash, 70)]);
        ScriptLinks.HandleReplaced(scripts, [scripts[0]]);

        AssertActions(scripts[1], (Move, 2), (11, 5), (Flash, 70));
    }

    [TestMethod]
    public void ReplacedCopyKeepsItsContents()
    {
        List<Script> scripts = CreateLinkedScripts(2, 3);

        scripts[1].Actions.Clear();
        scripts[1].Actions.AddRange([new ScriptActionEntry(Move, 1), new ScriptActionEntry(Flash, 70)]);
        scripts[2].Actions.Clear();
        scripts[2].Actions.Add(new ScriptActionEntry(Patrol, 3));
        ScriptLinks.HandleReplaced(scripts, [scripts[1], scripts[2]]);

        AssertActions(scripts[1], (Move, 1), (Flash, 70));
        Assert.IsTrue(scripts[1].Actions[1].IsArgumentOverridden);
        AssertActions(scripts[2], (Patrol, 3));
        Assert.IsNull(scripts[2].LinkedMain);
    }

    [TestMethod]
    public void ScriptLinksSurviveSavingAndLoading()
    {
        List<Script> scripts = CreateLinkedScripts(2, 3);

        // An override with the same value as in the main script
        ScriptLinks.SetArgument(scripts, scripts[2], scripts[2].Actions[0], 1);

        List<Script> loaded = SaveAndLoad(scripts, null);
        AssertActions(loaded[1], (Move, 2), (Flash, 10));
        Assert.AreSame(loaded[0], loaded[1].LinkedMain);

        ScriptLinks.SetArgument(loaded, loaded[0], loaded[0].Actions[0], 33);
        ScriptLinks.SetArgument(loaded, loaded[0], loaded[0].Actions[1], 44);
        AssertActions(loaded[1], (Move, 2), (Flash, 44));
        AssertActions(loaded[2], (Move, 1), (Flash, 44));
    }

    [TestMethod]
    public void ScriptDataTakesPriorityOverLinksWhenLoading()
    {
        List<Script> loaded = SaveAndLoad(CreateLinkedScripts(2, 3), iniFile =>
        {
            iniFile.SetStringValue("COPY2", "1", "50,77");
            iniFile.SetStringValue("COPY3", "2", "11,0");
        });

        AssertActions(loaded[1], (Move, 2), (Flash, 77));
        Assert.AreSame(loaded[0], loaded[1].LinkedMain);
        AssertActions(loaded[2], (Move, 3), (Flash, 10), (11, 0));
        Assert.IsNull(loaded[2].LinkedMain);

        ScriptLinks.SetArgument(loaded, loaded[0], loaded[0].Actions[1], 5);
        AssertActions(loaded[1], (Move, 2), (Flash, 77));
    }

    private static List<Script> SaveAndLoad(List<Script> scripts, Action<IniFile> edit)
    {
        var iniFile = new IniFile();
        MapEditorLibrary.Initialization.MapWriter.WriteScripts(scripts, iniFile);
        edit?.Invoke(iniFile);

        var section = iniFile.GetSection("ScriptTypes");
        List<Script> loaded = section.Keys.Select(kvp => Script.ParseScript(kvp.Value, iniFile.GetSection(kvp.Value))).ToList();
        ScriptLinks.ReadLinks(loaded, iniFile);
        return loaded;
    }

    private static List<TeamType> CreateLinkedTeamTypes()
    {
        var main = new TeamType("MAIN") { Name = "Rhino 1", Max = 5, Waypoint = "A" };
        main.EnableFlag("Full");

        var teamTypes = new List<TeamType>() { main, TeamTypeLinks.CreateCopy(main, "COPY1"), TeamTypeLinks.CreateCopy(main, "COPY2") };
        SetWaypoint(teamTypes, teamTypes[1], "B");
        SetWaypoint(teamTypes, teamTypes[2], "C");
        return teamTypes;
    }

    private static void SetWaypoint(List<TeamType> teamTypes, TeamType teamType, string waypoint)
    {
        teamType.Waypoint = waypoint;
        TeamTypeLinks.HandleValueChanged(teamTypes, teamType, nameof(TeamType.Waypoint));
    }

    [TestMethod]
    public void TeamTypeCopiesFollowTheMainTeamTypeButKeepOverrides()
    {
        List<TeamType> teamTypes = CreateLinkedTeamTypes();
        TeamType main = teamTypes[0];
        var script = new Script("SCRIPT");

        teamTypes[1].EnableFlag("Aggressive");
        TeamTypeLinks.HandleValueChanged(teamTypes, teamTypes[1], "Aggressive");

        main.Script = script;
        main.Max = 1;
        main.Waypoint = "Z";
        main.DisableFlag("Full");
        main.EnableFlag("Suicide");
        TeamTypeLinks.SyncCopies(teamTypes, main);

        foreach (TeamType copy in teamTypes.Skip(1))
        {
            Assert.AreSame(script, copy.Script);
            Assert.AreEqual(1, copy.Max);
            Assert.IsFalse(copy.IsFlagEnabled("Full"));
            Assert.IsTrue(copy.IsFlagEnabled("Suicide"));
        }

        Assert.AreEqual("B", teamTypes[1].Waypoint);
        Assert.AreEqual("C", teamTypes[2].Waypoint);
        Assert.IsTrue(teamTypes[1].IsFlagEnabled("Aggressive"));
        Assert.IsFalse(teamTypes[2].IsFlagEnabled("Aggressive"));
        Assert.AreEqual("Rhino 2", teamTypes[1].Name);
    }

    [TestMethod]
    public void ResettingAndApplyingTeamTypeValues()
    {
        List<TeamType> teamTypes = CreateLinkedTeamTypes();
        TeamTypeLinks.ResetValue(teamTypes[2], nameof(TeamType.Waypoint));
        Assert.AreEqual("A", teamTypes[2].Waypoint);

        TeamTypeLinks.ApplyValueToMain(teamTypes, teamTypes[1], nameof(TeamType.Waypoint));
        Assert.AreEqual("B", teamTypes[0].Waypoint);
        Assert.AreEqual("B", teamTypes[2].Waypoint);
    }

    [TestMethod]
    public void FirstCopyReplacesARemovedMainTeamType()
    {
        List<TeamType> teamTypes = CreateLinkedTeamTypes();
        TeamType removed = teamTypes[0];
        teamTypes.RemoveAt(0);
        TeamTypeLinks.HandleRemoved(teamTypes, removed);

        teamTypes[0].Max = 9;
        TeamTypeLinks.SyncCopies(teamTypes, teamTypes[0]);

        Assert.IsNull(teamTypes[0].LinkedMain);
        Assert.AreEqual(9, teamTypes[1].Max);
        Assert.AreEqual("C", teamTypes[1].Waypoint);
    }

    [TestMethod]
    public void TeamTypeLinksSurviveSavingAndLoading()
    {
        List<TeamType> teamTypes = CreateLinkedTeamTypes();
        teamTypes[1].OverriddenValues.Add(nameof(TeamType.Max));
        teamTypes[1].OverriddenValues.Add("Full");

        var iniFile = new IniFile();
        TeamTypeLinks.WriteLinks(teamTypes, iniFile);
        teamTypes.ForEach(TeamTypeLinks.Unlink);
        TeamTypeLinks.ReadLinks(teamTypes, iniFile);

        teamTypes[0].Max = 20;
        teamTypes[0].Waypoint = "Z";
        teamTypes[0].DisableFlag("Full");
        TeamTypeLinks.SyncCopies(teamTypes, teamTypes[0]);

        Assert.AreEqual(5, teamTypes[1].Max);
        Assert.IsTrue(teamTypes[1].IsFlagEnabled("Full"));
        Assert.AreEqual("B", teamTypes[1].Waypoint);
        Assert.AreEqual(20, teamTypes[2].Max);
        Assert.IsFalse(teamTypes[2].IsFlagEnabled("Full"));
    }
}
