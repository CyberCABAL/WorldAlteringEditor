using System.Reflection;
using MapEditorLibrary.Initialization;
using MapEditorLibrary.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rampastring.Tools;

namespace MapEditorMCP.Tests;

/// <summary>
/// RC-Phobos: an AITrigger can have the name of a team group in place of its primary team.
/// </summary>
[TestClass]
public sealed class AITeamGroupTests
{
    public class MapProxy : DispatchProxy
    {
        public Dictionary<string, object> Values { get; } = new();

        protected override object Invoke(MethodInfo targetMethod, object[] args) =>
            Values.TryGetValue(targetMethod.Name, out object value) ? value : throw new NotSupportedException(targetMethod.Name);
    }

    private static string GetLine(string team) =>
        $"Test,{team},<all>,1,-1,<none>,{new string('0', 64)},50,10,70,1,0,0,0,<none>,1,1,1";

    private static List<AITriggerType> Read(IniFile mapIni, params string[] groupsOfTheAIFile)
    {
        var rules = new Rules();
        rules.AITeamGroups.AddRange(groupsOfTheAIFile);
        var triggers = new List<AITriggerType>();
        IMap map = DispatchProxy.Create<IMap, MapProxy>();
        var values = ((MapProxy)(object)map).Values;
        values["get_Rules"] = rules;
        values["get_TeamTypes"] = new List<TeamType>() { new TeamType("TEAM") };
        values["get_AITriggerTypes"] = triggers;
        MapLoader.ReadAITriggerTypes(map, mapIni);
        return triggers;
    }

    private static string Write(AITriggerType trigger)
    {
        var section = new IniSection("AITriggerTypes");
        trigger.WriteToIniSection(section);
        return section.GetStringValue(trigger.ININame, string.Empty).Split(',')[1];
    }

    [TestMethod]
    public void GroupNamesSurviveLoadingAndSaving()
    {
        var mapIni = new IniFile();
        mapIni.SetStringValue("AITeamGroups", "0", "MapGroup");
        foreach (string team in new[] { "TEAM", "MapGroup", "GlobalGroup", "Missing" })
            mapIni.SetStringValue("AITriggerTypes", "T" + team, GetLine(team));

        List<AITriggerType> triggers = Read(mapIni, "GlobalGroup");

        CollectionAssert.AreEqual(new[] { "TEAM", "MapGroup", "GlobalGroup", "<none>" }, triggers.Select(Write).ToArray());
        Assert.AreEqual("MapGroup", Write(triggers[1].Clone("CLONE")));
    }

    [TestMethod]
    public void SelectingATeamRemovesTheGroup()
    {
        var trigger = new AITriggerType("T") { TeamGroupName = "Group" };
        trigger.PrimaryTeam = new TeamType("TEAM");
        Assert.IsNull(trigger.TeamGroupName);
        trigger.PrimaryTeam = null;
        Assert.IsNull(trigger.TeamGroupName);
    }
}
