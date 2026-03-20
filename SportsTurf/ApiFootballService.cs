using SportsTurf.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace SportsTurf
{
    public class ApiFootballService
    {
        private readonly HttpClient _httpClient;
        private const string BaseUrl = "https://v3.football.api-sports.io";
        // Ensure this API key is correct and active
        private const string ApiKey = "8c42255b8b1ccfebcc2fdb310f727236";

        public ApiFootballService()
        {
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("x-apisports-key", ApiKey);
            _httpClient.DefaultRequestHeaders.Add("x-rapidapi-host", "v3.football.api-sports.io"); // Often required by RapidAPI hosted APIs
        }

        public async Task<List<Fixture>> GetFixturesByDateAsync(DateTime date, List<string> favoriteTeamNames)
        {
            var result = new List<Fixture>();
            // The API fetches all fixtures for a date. We filter client-side.
            // If you wanted to filter by team on the API side, you'd need team IDs, not names.
            var formattedDate = date.ToString("yyyy-MM-dd");
            var url = $"{BaseUrl}/fixtures?date={formattedDate}";

            Debug.WriteLine($"ApiFootballService: Requesting URL: {url}");
            if (favoriteTeamNames == null || !favoriteTeamNames.Any())
            {
                Debug.WriteLine("ApiFootballService: No favorite team names provided to filter by.");
                // Depending on desired behavior, you might return early or fetch all.
                // For now, let's assume we proceed and if no teams match, result stays empty.
            }
            else
            {
                Debug.WriteLine($"ApiFootballService: Filtering for teams: {string.Join(", ", favoriteTeamNames)}");
            }


            try
            {
                var response = await _httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"ApiFootballService: API call failed with status {response.StatusCode}. URL: {url}");
                    Debug.WriteLine($"ApiFootballService: Error content: {errorContent}");
                    return result; // Return empty list on API error
                }

                using var stream = await response.Content.ReadAsStreamAsync();
                using var json = await JsonDocument.ParseAsync(stream);

                if (!json.RootElement.TryGetProperty("response", out var responseArray) || responseArray.ValueKind != JsonValueKind.Array)
                {
                    Debug.WriteLine("ApiFootballService: 'response' property not found or is not an array in API JSON.");
                    Debug.WriteLine($"ApiFootballService: Raw JSON: {await response.Content.ReadAsStringAsync()}"); // Log raw for inspection
                    return result;
                }

                Debug.WriteLine($"ApiFootballService: Found {responseArray.GetArrayLength()} potential fixtures from API for date {formattedDate}.");

                foreach (var match in responseArray.EnumerateArray())
                {
                    // Defensive parsing with TryGetProperty
                    if (!match.TryGetProperty("teams", out var teamsElement) ||
                        !teamsElement.TryGetProperty("home", out var homeTeamElement) ||
                        !homeTeamElement.TryGetProperty("name", out var homeNameElement) ||
                        !teamsElement.TryGetProperty("away", out var awayTeamElement) ||
                        !awayTeamElement.TryGetProperty("name", out var awayNameElement))
                    {
                        Debug.WriteLine("ApiFootballService: Could not parse team names from a fixture.");
                        continue;
                    }

                    var home = homeNameElement.GetString();
                    var away = awayNameElement.GetString();

                    // Case-insensitive check if any of our favorite teams are playing
                    bool isFavoriteTeamPlaying = favoriteTeamNames.Any(favTeam =>
                        favTeam.Equals(home, StringComparison.OrdinalIgnoreCase) ||
                        favTeam.Equals(away, StringComparison.OrdinalIgnoreCase));

                    if (!isFavoriteTeamPlaying && favoriteTeamNames.Any()) // Only skip if we have favorite teams and none match
                    {
                        continue;
                    }
                    Debug.WriteLine($"ApiFootballService: Processing match: {home} vs {away}");


                    if (!match.TryGetProperty("fixture", out var fixtureElement) ||
                        !fixtureElement.TryGetProperty("status", out var statusElement) ||
                        !statusElement.TryGetProperty("short", out var shortStatusElement) ||
                        !fixtureElement.TryGetProperty("date", out var dateElement))
                    {
                        Debug.WriteLine("ApiFootballService: Could not parse fixture status or date.");
                        continue;
                    }

                    var status = shortStatusElement.GetString();
                    var fixtureDateTimeStr = dateElement.GetString();
                    DateTime fixtureDate;
                    if (!DateTime.TryParse(fixtureDateTimeStr, out fixtureDate))
                    {
                        Debug.WriteLine($"ApiFootballService: Could not parse fixture date string: {fixtureDateTimeStr}");
                        continue;
                    }
                    var localFixtureTime = fixtureDate.ToLocalTime();

                    var fixture = new Fixture
                    {
                        TeamA = home,
                        TeamB = away,
                        StatusOrTime = status == "NS" ? localFixtureTime.ToString("HH:mm") : status // "NS" means "Not Started"
                    };

                    // Scores are optional (might not be present for future games)
                    if (match.TryGetProperty("goals", out var goalsElement))
                    {
                        if (goalsElement.TryGetProperty("home", out var homeGoalsElement) && homeGoalsElement.ValueKind == JsonValueKind.Number)
                        {
                            fixture.ScoreA = homeGoalsElement.GetInt32();
                        }
                        if (goalsElement.TryGetProperty("away", out var awayGoalsElement) && awayGoalsElement.ValueKind == JsonValueKind.Number)
                        {
                            fixture.ScoreB = awayGoalsElement.GetInt32();
                        }
                    }
                    result.Add(fixture);
                }
                Debug.WriteLine($"ApiFootballService: Added {result.Count} matched fixtures for date {formattedDate}.");
            }
            catch (JsonException jsonEx)
            {
                Debug.WriteLine($"ApiFootballService: JSON parsing error: {jsonEx.Message}");
                Debug.WriteLine($"ApiFootballService: Path: {jsonEx.Path}, Line: {jsonEx.LineNumber}, Position: {jsonEx.BytePositionInLine}");
            }
            catch (HttpRequestException httpEx)
            {
                Debug.WriteLine($"ApiFootballService: HTTP request error: {httpEx.Message}");
            }
            catch (Exception ex)
            {
                // Log any other unexpected errors
                Debug.WriteLine($"ApiFootballService: An unexpected error occurred: {ex}");
            }

            return result;
        }
    }
}
