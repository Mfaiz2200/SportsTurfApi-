using SportsTurf.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SportsTurf
{
    public class EspnApiService
    {
        private readonly HttpClient _httpClient;
        private const string BaseApiUrl = "https://site.api.espn.com/apis/site/v2/sports"; //serves as base url for espn API

        private static class EspnSportLeague //identifier for espn leagues.
        {
            public static readonly (string Sport, string League) NBA = ("basketball", "nba");
            public static readonly (string Sport, string League) NFL = ("football", "nfl");
            public static readonly (string Sport, string League) MLB = ("baseball", "mlb");
            public static readonly (string Sport, string League) NHL = ("hockey", "nhl");
        }

        public EspnApiService() //intialises the a new hhtpclient.
        {
            _httpClient = new HttpClient();
        }

        private int? ParseScore(JsonElement scoreElement) //tries to get score from json file
        {
            if (scoreElement.ValueKind == JsonValueKind.String && int.TryParse(scoreElement.GetString(), out int scoreValue)) //parse string into an integer.
            {
                return scoreValue;
            }
            return null;
        }

        private string GetStatusOrTime(JsonElement gameEventElement)  //gets time of game or the status of game.
        {
            if (gameEventElement.TryGetProperty("status", out var statusElement) &&
                statusElement.TryGetProperty("type", out var typeElement))
            {
                string statusName = typeElement.TryGetProperty("name", out var nameEl) ? nameEl.GetString()?.ToUpperInvariant() : "";

                if (statusName != "STATUS_SCHEDULED") // Game not just scheduled (e.g., Final, In Progress)
                {
                    return typeElement.TryGetProperty("shortDetail", out var detailEl) ? detailEl.GetString() : // Return detail or general description
                           (typeElement.TryGetProperty("description", out var descEl) ? descEl.GetString() : "Status Unknown");
                }

                if (gameEventElement.TryGetProperty("date", out var dateElement) &&   //get time from event.date
                    DateTimeOffset.TryParse(dateElement.GetString(), out DateTimeOffset gameUtcFullTime))
                {
                    return gameUtcFullTime.ToString("HH:mm", CultureInfo.InvariantCulture); // UTC time
                }
                return "Scheduled"; // Fallback for scheduled if specific time can't be parsed
            }
            return "TBD"; // Default if no status
        }

        private async Task<List<Fixture>> GetFixturesInternalAsync(string sport, string league, DateTime dateQueryParam, List<string> favoriteTeamNames) //method to fetch fixtures.
        {
            var fixtures = new List<Fixture>();
            var formattedDate = dateQueryParam.ToString("yyyyMMdd");
            var url = $"{BaseApiUrl}/{sport}/{league}/scoreboard?dates={formattedDate}";  //creates the api url

            try
            {
                var response = await _httpClient.GetAsync(url); //make http GET request

                if (!response.IsSuccessStatusCode) //checks if connection is succesful
                {
                    Debug.WriteLine($"EspnApiService ({sport}/{league}): API call failed {response.StatusCode} for URL: {url}");
                    return fixtures;
                }

                using var stream = await response.Content.ReadAsStreamAsync(); //read response as a stram
                using var jsonDoc = await JsonDocument.ParseAsync(stream); //parses json stream.

                if (!jsonDoc.RootElement.TryGetProperty("events", out var eventsElement) || eventsElement.ValueKind != JsonValueKind.Array) //checks if json has a game event array.
                {
                    return fixtures;
                }

                foreach (var gameEvent in eventsElement.EnumerateArray()) //get all games in the array.
                {
                    if (!gameEvent.TryGetProperty("competitions", out var competitionsElement) || competitionsElement.GetArrayLength() == 0) continue; //needs to have a competition
                    var competition = competitionsElement[0];
                    if (!competition.TryGetProperty("competitors", out var competitorsElement) || competitorsElement.GetArrayLength() < 2) continue; //needs at most 2 teams

                    JsonElement homeTeamJson = default; //stores teams json data
                    JsonElement awayTeamJson = default; 

                    foreach (var competitorJson in competitorsElement.EnumerateArray())
                    {
                        if (competitorJson.TryGetProperty("homeAway", out var haProp))
                        {
                            string haValue = haProp.GetString();
                            if ("home".Equals(haValue, StringComparison.OrdinalIgnoreCase)) homeTeamJson = competitorJson;
                            else if ("away".Equals(haValue, StringComparison.OrdinalIgnoreCase)) awayTeamJson = competitorJson;
                        }
                    }

                    if (homeTeamJson.ValueKind == JsonValueKind.Undefined || awayTeamJson.ValueKind == JsonValueKind.Undefined) continue; //if team not found, then skip

                    string apiHomeName = homeTeamJson.TryGetProperty("team", out var hTeamInfo) && hTeamInfo.TryGetProperty("displayName", out var hNameEl) //extract teamA
                                       ? hNameEl.GetString()
                                       : (hTeamInfo.TryGetProperty("name", out var hShortNameEl) ? hShortNameEl.GetString() : "Home");

                    string apiAwayName = awayTeamJson.TryGetProperty("team", out var aTeamInfo) && aTeamInfo.TryGetProperty("displayName", out var aNameEl) //extract TeamB
                                       ? aNameEl.GetString()
                                       : (aTeamInfo.TryGetProperty("name", out var aShortNameEl) ? aShortNameEl.GetString() : "Away");

                    if (favoriteTeamNames.Any() &&  //filters if favoriteTeamNames has entries.
                        !favoriteTeamNames.Any(favTeam => favTeam.Equals(apiHomeName, StringComparison.OrdinalIgnoreCase) || favTeam.Equals(apiAwayName, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    fixtures.Add(new Fixture //creates new fixture object.
                    {
                        TeamA = apiHomeName,
                        TeamB = apiAwayName,
                        ScoreA = homeTeamJson.TryGetProperty("score", out var hsJson) ? ParseScore(hsJson) : null,
                        ScoreB = awayTeamJson.TryGetProperty("score", out var asJson) ? ParseScore(asJson) : null,
                        StatusOrTime = GetStatusOrTime(gameEvent)
                    });
                }
            }
            catch (JsonException jsonEx)
            {
                Debug.WriteLine($"EspnApiService ({sport}/{league}): JSON error: {jsonEx.Message}");
            }
            catch (HttpRequestException httpEx)
            {
                Debug.WriteLine($"EspnApiService ({sport}/{league}): HTTP error: {httpEx.Message}");
            }
            catch (Exception ex) // Catch-all for unexpected issues
            {
                Debug.WriteLine($"EspnApiService ({sport}/{league}): Unexpected error: {ex.Message}");
            }
            return fixtures;
        }

        public async Task<List<Fixture>> GetNbaFixturesByDateAsync(DateTime date, List<string> teamNames) //methods for fetching fixtures of specific leagues.
        {
            return await GetFixturesInternalAsync(EspnSportLeague.NBA.Sport, EspnSportLeague.NBA.League, date, teamNames);
        }

        public async Task<List<Fixture>> GetNflFixturesByDateAsync(DateTime date, List<string> teamNames)
        {
            return await GetFixturesInternalAsync(EspnSportLeague.NFL.Sport, EspnSportLeague.NFL.League, date, teamNames);
        }

        public async Task<List<Fixture>> GetMlbFixturesByDateAsync(DateTime date, List<string> teamNames)
        {
            return await GetFixturesInternalAsync(EspnSportLeague.MLB.Sport, EspnSportLeague.MLB.League, date, teamNames);
        }

        public async Task<List<Fixture>> GetNhlFixturesByDateAsync(DateTime date, List<string> teamNames)
        {
            return await GetFixturesInternalAsync(EspnSportLeague.NHL.Sport, EspnSportLeague.NHL.League, date, teamNames);
        }
    }
}