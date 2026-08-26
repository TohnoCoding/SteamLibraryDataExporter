using System.Text.Json;
using System.Text.Encodings.Web;

namespace SteamLibraryDataExporter
{
    internal class Program 
    {
        static readonly HttpClient _client = new();
        static readonly JsonSerializerOptions readopts = new() { PropertyNameCaseInsensitive = true };
        static readonly JsonSerializerOptions writeopts = new() { 
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        static async Task Main(string[] args)
        {
            Console.WriteLine("Enter Steam API key:");
            string apiKey = string.Empty;
            while (string.IsNullOrEmpty(apiKey))
            { 
                apiKey = Console.ReadLine()!.Trim();
                if (!IsValidAPIKeyFormat(apiKey))
                {
                    Console.WriteLine($"API key cannot be empty, has an invalid format, or has " +
                        $"invalid characters.{Environment.NewLine}A Steam API key is a 32-character long" +
                        $"hexadecimal string.{Environment.NewLine}Please try again.");
                    Console.WriteLine("Enter Steam API key:");
                    //apiKey = "B23BE5720D991C349B1EA5C02646C320"; // my own API key for testing
                }
            }
            Console.WriteLine(Environment.NewLine + "Enter Steam ID:");
            string steamId = string.Empty;
            while (string.IsNullOrEmpty(steamId))
            {
                steamId = Console.ReadLine()!.Trim();
                if (!IsValidSteamIDFormat(steamId))
                {
                    Console.WriteLine($"Steam ID cannot be empty or have an invalid format." +
                        $"{Environment.NewLine}A Steam ID is a 17-character long number." +
                        $"{Environment.NewLine}Please try again.");
                    Console.WriteLine("Enter Steam ID:");
                    //steamId = "76561198072065765"; // friend's Steam64 ID with few games for testing
                }
            }
            Console.WriteLine(Environment.NewLine + "Attempting to retrieve games...");
            try
            {
                var url = $"https://api.steampowered.com/IPlayerService/" +
                    $"GetOwnedGames/v0001/" +
                    $"?key={apiKey}" +
                    $"&steamid={steamId}" +
                    $"&include_appinfo=true";
                var response = await _client.GetAsync(url);
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<OwnedGamesResponse>(json, readopts);
                var ownedGamesCount = result!.Response.GameCount;
                var ownedGames = result!.Response.Games;
                var games = ownedGames.Select(game => new GameInfo
                {
                    AppId = game.AppId,
                    Name = game.Name,
                    PlaytimeForever = TimeSpan.FromMinutes(game.PlaytimeForever),
                    PlaytimeLast2Weeks = game.PlaytimeLastTwoWeeks.HasValue ?
                        TimeSpan.FromMinutes(game.PlaytimeLastTwoWeeks.Value) : null,
                    LastPlayed = game.LastPlayed.HasValue && game.LastPlayed.Value != 0 ?
                        DateTimeOffset.FromUnixTimeSeconds(game.LastPlayed.Value) : null,
                }).ToList();
                var semaphore = new SemaphoreSlim(10); // Limit to 10 concurrent requests
                var tasks = games.Select(game => ProcessGameAsync(game, ulong.Parse(steamId), semaphore, apiKey)).ToList();
                await Task.WhenAll(tasks);
                games.Sort((x, y) => string.Compare(x.Name, y.Name, StringComparison.OrdinalIgnoreCase));
                var serializedgames = JsonSerializer.Serialize(games, writeopts);
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "SteamGames.json");
                await File.WriteAllTextAsync(path, serializedgames.Replace("\\u0026", "&").Replace("\\u0027", "'"));
            } catch (Exception ex) { 
                Console.WriteLine($"An error occurred: {ex.Message}");
                return;
            }
        }

        static async Task ProcessGameAsync(GameInfo game, ulong steamID, SemaphoreSlim semaphore, string apiKey)
        {
            await semaphore.WaitAsync();
            try
            {
                var url =
                    $"https://api.steampowered.com/ISteamUserStats/" +
                    $"GetPlayerAchievements/v0001/" +
                    $"?key={apiKey}" +
                    $"&steamid={steamID}" +
                    $"&appid={game.AppId}" +
                    $"&l=en_us";
                var response = await _client.GetAsync(url);
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<AchievementResponse>(json, readopts);
                var playerstats = result!.PlayerStats;
                if (playerstats.Success == false)
                {
                    Console.WriteLine($"Error reading player stats data for \"{game.Name}\": {playerstats.Error}");
                    return;
                }
                var achievements = result!.PlayerStats.Achievements;
                if (achievements.Count > 0)
                {
                    game.TotalAchievements = achievements.Count;
                    game.ObtainedAchievements = achievements.Count(a => a.Achieved == 1);
                    game.AchievementPercentage = (double)game.ObtainedAchievements / game.TotalAchievements * 100;
                    game.HasAchievements = true;
                    Console.Write($"\rFound achievements for \"{game.Name}\": " +
                        $"{achievements.Count}".PadRight(Console.WindowWidth - 1));
                }
                else
                {
                    Console.Write($"\rGame \"{game.Name}\" exposes no achievements.".PadRight(Console.WindowWidth - 1));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("-------------------------------------------------------------------------");
                Console.WriteLine($"Error with \"{game.Name}\". Exception stack trace:");
                Console.WriteLine(ex);
                Console.WriteLine("-------------------------------------------------------------------------");
                game.HasAchievements = false;
            }
            finally
            {
                semaphore.Release();
            }
        }

        static bool IsValidAPIKeyFormat(string apiKey)
        { 
            return !string.IsNullOrEmpty(apiKey) && apiKey.Length == 32 && apiKey.All(Uri.IsHexDigit);
        }

        static bool IsValidSteamIDFormat(string steamId)
        {
            return !string.IsNullOrEmpty(steamId) && steamId.Length == 17 && ulong.TryParse(steamId, out _);
        })
    }
}