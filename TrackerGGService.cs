using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace VALHUB
{
    public class TrackerGGService
    {
        private static readonly HttpClient httpClient = new HttpClient();
        private const string BASE_URL = "https://api.tracker.gg/api/v2/valorant";
        
        static TrackerGGService()
        {
            // Set up HTTP client with required headers
            httpClient.DefaultRequestHeaders.Add("User-Agent", "VALHUB-v1.2");
            httpClient.Timeout = TimeSpan.FromSeconds(30);
        }

        public static async Task<PlayerProfile?> GetPlayerProfileAsync(string gameName, string tagLine)
        {
            try
            {
                string url = $"{BASE_URL}/standard/profile/riot/{gameName}%23{tagLine}";
                
                HttpResponseMessage response = await httpClient.GetAsync(url);
                
                if (response.IsSuccessStatusCode)
                {
                    string jsonContent = await response.Content.ReadAsStringAsync();
                    var apiResponse = JsonConvert.DeserializeObject<TrackerGGResponse>(jsonContent);
                    
                    if (apiResponse?.Data != null)
                    {
                        return ParsePlayerProfile(apiResponse.Data);
                    }
                }
                
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching player profile: {ex.Message}");
                return null;
            }
        }

        private static PlayerProfile ParsePlayerProfile(dynamic data)
        {
            var profile = new PlayerProfile
            {
                PlayerName = data.platformInfo?.platformUserHandle?.ToString() ?? "Unknown",
                Level = 0,
                CurrentRank = "Unranked",
                RankRating = 0,
                PeakRank = "Unranked",
                Stats = new Dictionary<string, object>()
            };

            try
            {
                // Parse segments for different game modes
                if (data.segments != null)
                {
                    foreach (var segment in data.segments)
                    {
                        string segmentType = segment.type?.ToString() ?? "";
                        
                        if (segmentType == "overview")
                        {
                            // Parse overview stats
                            if (segment.stats != null)
                            {
                                foreach (var stat in segment.stats)
                                {
                                    string statName = stat.Name?.ToString() ?? "";
                                    var statValue = stat.Value;
                                    
                                    switch (statName.ToLower())
                                    {
                                        case "timeplayed":
                                            profile.Stats["TimePlayed"] = statValue?.displayValue?.ToString() ?? "0h";
                                            break;
                                        case "matches":
                                            profile.Stats["MatchesPlayed"] = statValue?.value ?? 0;
                                            break;
                                        case "wins":
                                            profile.Stats["Wins"] = statValue?.value ?? 0;
                                            break;
                                        case "kills":
                                            profile.Stats["Kills"] = statValue?.value ?? 0;
                                            break;
                                        case "deaths":
                                            profile.Stats["Deaths"] = statValue?.value ?? 0;
                                            break;
                                        case "assists":
                                            profile.Stats["Assists"] = statValue?.value ?? 0;
                                            break;
                                        case "kdratio":
                                            profile.Stats["KDRatio"] = statValue?.displayValue ?? "0.00";
                                            break;
                                        case "headshotpct":
                                            profile.Stats["HeadshotPercentage"] = statValue?.displayValue ?? "0%";
                                            break;
                                        case "averagescore":
                                            profile.Stats["AverageScore"] = statValue?.value ?? 0;
                                            break;
                                    }
                                }
                            }
                        }
                        else if (segmentType == "playlist" && segment.metadata?.name?.ToString() == "Competitive")
                        {
                            // Parse competitive rank info
                            if (segment.stats?.tier != null)
                            {
                                profile.CurrentRank = segment.stats.tier.metadata?.name?.ToString() ?? "Unranked";
                                profile.RankRating = segment.stats.tier.value ?? 0;
                            }
                            
                            if (segment.stats?.peakTier != null)
                            {
                                profile.PeakRank = segment.stats.peakTier.metadata?.name?.ToString() ?? "Unranked";
                            }
                        }
                    }
                }

                // Calculate additional stats
                if (profile.Stats.ContainsKey("Kills") && profile.Stats.ContainsKey("Deaths") && 
                    profile.Stats.ContainsKey("Assists"))
                {
                    int kills = Convert.ToInt32(profile.Stats["Kills"]);
                    int deaths = Convert.ToInt32(profile.Stats["Deaths"]);
                    int assists = Convert.ToInt32(profile.Stats["Assists"]);
                    
                    if (deaths > 0)
                    {
                        double kda = (kills + assists) / (double)deaths;
                        profile.Stats["KDAScore"] = Math.Round(kda, 2);
                    }
                }

                if (profile.Stats.ContainsKey("Wins") && profile.Stats.ContainsKey("MatchesPlayed"))
                {
                    int wins = Convert.ToInt32(profile.Stats["Wins"]);
                    int matches = Convert.ToInt32(profile.Stats["MatchesPlayed"]);
                    
                    if (matches > 0)
                    {
                        double winRate = (wins / (double)matches) * 100;
                        profile.Stats["WinRate"] = $"{Math.Round(winRate, 1)}%";
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing player profile: {ex.Message}");
            }

            return profile;
        }
    }

    public class PlayerProfile
    {
        public string PlayerName { get; set; } = "";
        public int Level { get; set; }
        public string CurrentRank { get; set; } = "Unranked";
        public int RankRating { get; set; }
        public string PeakRank { get; set; } = "Unranked";
        public Dictionary<string, object> Stats { get; set; } = new();
        public DateTime LastUpdated { get; set; } = DateTime.Now;
    }

    public class TrackerGGResponse
    {
        public dynamic? Data { get; set; }
        public List<dynamic>? Errors { get; set; }
    }
}
