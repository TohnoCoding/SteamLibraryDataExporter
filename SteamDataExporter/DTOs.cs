using System.Text.Json.Serialization;

namespace SteamLibraryDataExporter
{
    internal class GameInfo 
    {
        public uint AppId { get; set; }
        public string Name { get; set; } = string.Empty;
        public TimeSpan PlaytimeForever { get; set; }
        public TimeSpan? PlaytimeLast2Weeks { get; set; }
        public bool? HasAchievements { get; set; }
        public int? TotalAchievements { get; set; }
        public int? ObtainedAchievements { get; set; }
        public double? AchievementPercentage { get; set; }
        public DateTimeOffset? LastPlayed { get; set; }
    }

    internal class AchievementResponse
    {
        public PlayerStats PlayerStats { get; set; } = new();
    }

    internal class PlayerStats
    {
        public string SteamID { get; set; } = string.Empty;
        public string GameName { get; set; } = string.Empty;
        public bool? Success { get; set; }
        public string? Error { get; set; } = string.Empty;
        public List<Achievement> Achievements { get; set; } = [];
    }

    internal class Achievement
    {
        public string Name { get; set; } = string.Empty;
        public int Achieved { get; set; }
        public ulong UnlockTime { get; set; }
        public string? Description { get; set; } = string.Empty;
    }

    public class OwnedGamesResponse
    {
        [JsonPropertyName("response")]
        public OwnedGamesResponseData Response { get; set; } = new();
    }

    public class OwnedGamesResponseData
    {
        [JsonPropertyName("game_count")]
        public int GameCount { get; set; }
        [JsonPropertyName("games")]
        public List<OwnedGame> Games { get; set; } = [];
    }

    public class OwnedGame
    {
        [JsonPropertyName("appid")]
        public uint AppId { get; set; }
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        [JsonPropertyName("playtime_forever")]
        public int PlaytimeForever { get; set; }
        [JsonPropertyName("playtime_2weeks")]
        public int? PlaytimeLastTwoWeeks { get; set; }
        [JsonPropertyName("rtime_last_played")]
        public long? LastPlayed { get; set; }
    }
}