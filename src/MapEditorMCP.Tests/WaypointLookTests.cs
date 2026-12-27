using System.Reflection;
using MapEditorLibrary;
using MapEditorLibrary.CCEngine;
using MapEditorLibrary.Initialization;
using MapEditorLibrary.Models;
using MapEditorLibrary.Models.Enums;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using Rampastring.Tools;

namespace MapEditorMCP.Tests;

[TestClass]
public sealed class WaypointLookTests
{
    private const int Move = 3;
    private const int WaypointNumber = 27;
    private const string WaypointLetters = "AB";
    private const int StartingWaypoint = 7;
    private const int Sound = 2;
    private const int RandomSound = 3;
    private const int Reveal = 4;

    private static readonly HouseType Soviets = new("Soviets") { XNAColor = Color.Red };
    private static readonly HouseType Allies = new("Allies") { XNAColor = Color.Blue };

    private readonly List<Trigger> triggers = [];
    private readonly List<Script> scripts = [];
    private readonly List<TeamType> teamTypes = [];
    private readonly BasicSection basic = new();
    private readonly List<int> waypointNumbers = [WaypointNumber, WaypointNumber + 1, StartingWaypoint];
    private readonly Rules rules = new();
    private bool isMultiplayer;

    private void AddTrigger(HouseType houseType, string color = null, int action = 0, int parameter = 6, string value = WaypointLetters)
    {
        var trigger = new Trigger("TRIGGER") { HouseType = houseType, EditorColor = color };
        var triggerAction = new TriggerAction() { ActionIndex = action };
        triggerAction.Parameters[parameter] = value;
        trigger.Actions.Add(triggerAction);
        triggers.Add(trigger);
    }

    private Script AddScript(string color = null)
    {
        var script = new Script("SCRIPT") { EditorColor = color };
        script.Actions.Add(new ScriptActionEntry(Move, WaypointNumber));
        scripts.Add(script);
        return script;
    }

    private void AddTeamType(HouseType houseType, string color = null, Script script = null, string waypoint = WaypointLetters) =>
        teamTypes.Add(new TeamType("TEAM") { HouseType = houseType, EditorColor = color, Script = script, Waypoint = waypoint });

    private void AssertColor(Color? expected)
    {
        Dictionary<int, WaypointLook> looks = GetLooks();
        Assert.AreEqual(expected, looks[WaypointNumber].InheritedColor);
        Assert.IsNull(looks[WaypointNumber + 1].InheritedColor);
    }

    private void AssertUsage(WaypointUsage expected, WaypointUsage expectedOfOthers = WaypointUsage.Unused)
    {
        Dictionary<int, WaypointLook> looks = GetLooks();
        Assert.AreEqual(expected, looks[WaypointNumber].Usage);
        Assert.AreEqual(expectedOfOthers, looks[WaypointNumber + 1].Usage);
    }

    private Dictionary<int, WaypointLook> GetLooks()
    {
        var actionsIni = new IniFile();
        actionsIni.SetStringValue("Letters", "P7Type", "WaypointZZ");
        actionsIni.SetStringValue("Number", "P2Type", "Waypoint");
        actionsIni.SetStringValue("Sound", "P7Type", "WaypointZZ");
        actionsIni.SetStringValue("Sound", "WaypointUsage", "Sound");
        actionsIni.SetStringValue("RandomSound", "WaypointUsage", "Sound");
        actionsIni.SetStringValue("Reveal", "P7Type", "WaypointZZ");
        actionsIni.SetStringValue("Reveal", "WaypointUsage", "Reveal");
        string[] actionNames = ["Letters", "Number", "Sound", "RandomSound", "Reveal"];

        var editorConfig = new EditorConfig();

        for (int i = 0; i < actionNames.Length; i++)
        {
            var actionType = new TriggerActionType(i);
            actionType.ReadPropertiesFromIniSection(actionsIni.GetSection(actionNames[i]));
            editorConfig.TriggerActionTypes.Add(i, actionType);
        }

        var scriptIni = new IniFile();
        scriptIni.SetStringValue("Move", "ParamType", "Waypoint");
        var scriptAction = new ScriptAction(Move);
        scriptAction.ReadIniSection(scriptIni, "Move");
        editorConfig.ScriptActions.Add(Move, scriptAction);

        IMap map = DispatchProxy.Create<IMap, AITeamGroupTests.MapProxy>();
        var values = ((AITeamGroupTests.MapProxy)(object)map).Values;
        values["get_EditorConfig"] = editorConfig;
        values["get_Waypoints"] = waypointNumbers.ConvertAll(number => new Waypoint() { Identifier = number });
        values["get_Basic"] = basic;
        values["get_Rules"] = rules;
        values["IsLikelyMultiplayer"] = isMultiplayer;
        values["get_Triggers"] = triggers;
        values["get_Scripts"] = scripts;
        values["get_TeamTypes"] = teamTypes;

        return WaypointLooks.GetLooks(map);
    }

    private static Color GetNamedColor(string name) => Waypoint.SupportedColors.First(color => color.Name == name).Value;

    [TestMethod]
    public void NoneIsSavedAndAutomaticIsNot()
    {
        foreach (string color in new[] { "None", "Teal", null })
        {
            var mapIni = new IniFile();
            new Waypoint() { Identifier = WaypointNumber, EditorColor = color }.WriteToIniFile(mapIni);
            Assert.AreEqual(color != null, mapIni.SectionExists("EditorWaypointInfo"));

            var waypoint = new Waypoint() { Identifier = WaypointNumber };
            waypoint.ParseEditorInfo(mapIni);
            Assert.AreEqual(color, waypoint.EditorColor);
        }

        Assert.AreEqual(Waypoint.DefaultColor, new Waypoint() { EditorColor = "None" }.XNAColor);
    }

    [TestMethod]
    public void UnusedWaypointsHaveNoColor() => AssertColor(null);

    [TestMethod]
    public void UsagesOfAllUsersAreCombined()
    {
        AssertUsage(WaypointUsage.Unused);

        AddTrigger(Soviets, action: Sound);
        AddTrigger(null, action: Sound);
        AssertUsage(WaypointUsage.Sound);

        AddTrigger(Soviets, action: Reveal);
        AssertUsage(WaypointUsage.Sound | WaypointUsage.Reveal);

        AddTeamType(Soviets);
        AssertUsage(WaypointUsage.Sound | WaypointUsage.Reveal | WaypointUsage.Other);
    }

    [TestMethod]
    public void UnusedScriptsCountAsUsers()
    {
        AddTrigger(Soviets, action: Sound);
        AddScript();
        AssertUsage(WaypointUsage.Sound | WaypointUsage.Other);
    }

    [TestMethod]
    public void RandomSoundsCanPlayAtAllWaypoints()
    {
        AddTrigger(Soviets, action: RandomSound, value: string.Empty);
        AssertUsage(WaypointUsage.Sound, WaypointUsage.Sound);

        AddTrigger(Soviets, action: Reveal);
        AssertUsage(WaypointUsage.Reveal, WaypointUsage.Sound);
    }

    [TestMethod]
    public void RandomSoundsDoNotPlayAtWaypointsAddedByPhobos()
    {
        waypointNumbers.AddRange([701, 702, 5000]);
        AddTrigger(Soviets, action: RandomSound, value: string.Empty);
        AddTeamType(Soviets, waypoint: Helpers.WaypointNumberToAlphabeticalString(5000));

        Dictionary<int, WaypointLook> looks = GetLooks();
        Assert.AreEqual(WaypointUsage.Sound, looks[701].Usage);
        Assert.AreEqual(WaypointUsage.Unused, looks[702].Usage);
        Assert.AreEqual(WaypointUsage.Other, looks[5000].Usage);
    }

    [TestMethod]
    public void WaypointsUsedByTheGameAreNotUnused()
    {
        basic.HomeCell = WaypointNumber;
        AssertUsage(WaypointUsage.Camera);

        basic.AltHomeCell = WaypointNumber + 1;
        AssertUsage(WaypointUsage.Camera, WaypointUsage.Camera);

        Assert.AreEqual(WaypointUsage.Unused, GetLooks()[StartingWaypoint].Usage);
        isMultiplayer = true;
        Assert.AreEqual(WaypointUsage.Other, GetLooks()[StartingWaypoint].Usage);
    }

    private static void RunAsGame(bool isRA2YR, int maxWaypoint, Action action)
    {
        var original = (Constants.IsRA2YR, Constants.MaxWaypoint);
        (Constants.IsRA2YR, Constants.MaxWaypoint) = (isRA2YR, maxWaypoint);

        try
        {
            action();
        }
        finally
        {
            (Constants.IsRA2YR, Constants.MaxWaypoint) = original;
        }
    }

    [TestMethod]
    [DataRow(true, 701, 700)]
    [DataRow(true, 702, 700)]
    [DataRow(true, 10000, 700)]
    [DataRow(true, 100, 99)]
    public void AircraftUnloadWaypointNeedsTransportAircraft(bool isRA2YR, int maxWaypoint, int unloadWaypoint) => RunAsGame(isRA2YR, maxWaypoint, () =>
    {
        basic.HomeCell = basic.AltHomeCell = 0;
        waypointNumbers.AddRange([99, 100, 700]);
        rules.AircraftTypes.Add(new AircraftType("ORCA"));
        Assert.IsTrue(GetLooks().Values.All(look => look.Usage == WaypointUsage.Unused));

        rules.AircraftTypes.Add(new AircraftType("TRANSPORT") { Passengers = 5 });

        foreach ((int waypoint, WaypointLook look) in GetLooks())
            Assert.AreEqual(waypoint == unloadWaypoint ? WaypointUsage.Other : WaypointUsage.Unused, look.Usage);
    });

    [TestMethod]
    [DataRow(100)]
    [DataRow(702)]
    public void TiberianSunReservesItsSpecialWaypoint(int maxWaypoint) => RunAsGame(false, maxWaypoint, () =>
    {
        basic.HomeCell = basic.AltHomeCell = 0;
        waypointNumbers.AddRange([99, 100, 700]);
        rules.AircraftTypes.Add(new AircraftType("TRANSPORT") { Passengers = 5 });

        foreach ((int waypoint, WaypointLook look) in GetLooks())
            Assert.AreEqual(waypoint == 100 ? WaypointUsage.Other : WaypointUsage.Unused, look.Usage);
    });

    [TestMethod]
    [DataRow(true, 701, 699, 699)]
    [DataRow(true, 100, 98, 98)]
    [DataRow(false, 100, 98, 99)]
    [DataRow(false, 702, 98, 99)]
    public void HomeCellsDefaultToTheOnesOfTheGame(bool isRA2YR, int maxWaypoint, int homeCell, int altHomeCell) => RunAsGame(isRA2YR, maxWaypoint, () =>
    {
        var defaults = new BasicSection();
        Assert.AreEqual((homeCell, altHomeCell), (defaults.HomeCell, defaults.AltHomeCell));
    });

    [TestMethod]
    public void HouseColorNeedsASingleHouse()
    {
        AddTrigger(Soviets);
        AddTrigger(Soviets, action: 1, parameter: 1, value: WaypointNumber.ToString());
        AddTeamType(Soviets, script: AddScript());
        AssertColor(Color.Red);

        AddTrigger(Allies, action: 1, parameter: 1, value: WaypointNumber.ToString());
        AssertColor(null);
    }

    [TestMethod]
    public void UsersWithoutAHousePreventTheHouseColor()
    {
        AddTeamType(Soviets);
        AddTrigger(null);
        AssertColor(null);
    }

    [TestMethod]
    public void ScriptsStandForTheirTeamTypes()
    {
        Script script = AddScript();
        AssertColor(null);

        AddTeamType(Soviets, script: script, waypoint: null);
        AssertColor(Color.Red);

        AddTeamType(Allies, script: script, waypoint: null);
        AssertColor(null);
    }

    [TestMethod]
    public void UnusedScriptsDoNotPreventTheHouseColor()
    {
        AddTeamType(Soviets);
        AddScript();
        AssertColor(Color.Red);
    }

    [TestMethod]
    public void SharedCustomColorIsUsedForAllHouses()
    {
        AddTrigger(Allies, "Teal");
        AddTeamType(Soviets, "Teal", AddScript());
        AssertColor(GetNamedColor("Teal"));

        AddTrigger(Allies);
        AssertColor(GetNamedColor("Teal"));
    }

    [TestMethod]
    public void DifferentCustomColorsFallBackToTheHouse()
    {
        AddTrigger(Soviets, "Teal");
        AddTeamType(Soviets, script: AddScript("Yellow"));
        AssertColor(Color.Red);

        AddTeamType(Allies);
        AssertColor(null);
    }

    [TestMethod]
    public void ScriptColorTakesPriorityOverTheTeamType()
    {
        AddTeamType(Soviets, "Teal", AddScript("Yellow"), waypoint: null);
        AssertColor(GetNamedColor("Yellow"));
    }
}
