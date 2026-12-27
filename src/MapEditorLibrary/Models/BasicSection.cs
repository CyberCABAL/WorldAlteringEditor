namespace MapEditorLibrary.Models;

/// <summary>
/// Contains information specified in the [Basic] section of a map.
/// </summary>
public class BasicSection : INIDefineable
{
    public string Name { get; set; }
    public string Author { get; set; }
    public string Player { get; set; }
    public int Percent { get; set; }
    public string GameMode { get; set; }
    public string GameModes { get; set; }

    // The defaults are what the game uses if the map doesn't have the keys
    public int HomeCell { get; set; } = Constants.HasYRWaypoints ? 699 : 98;
    public int AltHomeCell { get; set; } = Constants.HasYRWaypoints ? 699 : Constants.IsRA2YR ? 98 : 99;

    public string Theme { get; set; }
    public int InitTime { get; set; }
    public bool Official { get; set; }
    public bool EndOfGame { get; set; }
    public bool FreeRadar { get; set; }
    public int MaxPlayer { get; set; } = 8;
    public int MinPlayer { get; set; } = 2;
    public bool SkipScore { get; set; }
    public bool TrainCrate { get; set; }
    public bool TruckCrate { get; set; }
    public bool OneTimeOnly { get; set; }
    public int CarryOverCap { get; set; }
    public int NewINIFormat { get; set; } = 4;
    public string NextScenario { get; set; }
    public string AltNextScenario { get; set; }
    public int? RequiredAddOn { get; set; }
    public bool SkipMapSelect { get; set; }
    public double CarryOverMoney { get; set; }
    public bool MultiplayerOnly { get; set; }
    public bool IceGrowthEnabled { get; set; }
    public bool VeinGrowthEnabled { get; set; }
    public bool TiberiumGrowthEnabled { get; set; } = true;
    public bool IgnoreGlobalAITriggers { get; set; }
    public bool TiberiumDeathToVisceroid { get; set; }

    /// <summary>
    /// Whether the mission timer continues from the previous mission.
    /// </summary>
    public bool? TimerInherit { get; set; }

    // Movies
    public string Intro { get; set; }
    public string Brief { get; set; }
    public string Win { get; set; }
    public string Lose { get; set; }
    public string Action { get; set; }
    public string PostScore { get; set; }
    public string PreMapSelect { get; set; }

    /// <summary>
    /// The music of the loading screen. Ares feature.
    /// </summary>
    public string LoadingTheme { get; set; }

    /// <summary>
    /// Whether the briefing is shown when the mission starts. Phobos feature.
    /// </summary>
    public bool? ShowBriefing { get; set; }

    /// <summary>
    /// The music of the briefing that is shown when the mission starts. Phobos feature.
    /// </summary>
    public string BriefingTheme { get; set; }

    /// <summary>
    /// Whether construction yards can be packed up in singleplayer missions. Phobos feature.
    /// </summary>
    public bool? MCVRedeploys { get; set; }
}
