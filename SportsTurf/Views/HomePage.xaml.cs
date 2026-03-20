using SportsTurf.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace SportsTurf.Views
{
    /// <summary>
    /// Interaction logic for Home.xaml
    /// </summary>
    public partial class HomePage : Page
    {
        private readonly SportsTurfDbContext context = new();

        public HomePage()
        {
            InitializeComponent();
            // LoadMockData(); // Ensure this is commented out for API testing
            LoadFixturesAsync();
        }

        private async void LoadFixturesAsync()
        {
            if (UserSession.LoggedUser == null)
            {
                Debug.WriteLine("HomePage: UserSession.LoggedUser is null. Cannot load fixtures.");
                YesterdayResultsList.ItemsSource = new List<Fixture> { new Fixture { TeamA = "Error", TeamB = "User not logged in" } };
                TodayFixturesList.ItemsSource = new List<Fixture>();
                TomorrowFixturesList.ItemsSource = new List<Fixture>();
                return;
            }
            var userId = UserSession.LoggedUser.Id;
            Debug.WriteLine($"HomePage: Loading fixtures for UserId: {userId}");

            // --- Variables for team names per sport category ---
            List<string> footballTeamNames = new List<string>();
            List<string> nbaTeamNames = new List<string>();
            List<string> nflTeamNames = new List<string>();
            List<string> mlbTeamNames = new List<string>();
            List<string> nhlTeamNames = new List<string>();
            // Add other sport categories if needed

            try
            {
                var favoritesFromDb = context.UsersTeams
                    .Where(ut => ut.UserId == userId)
                    .Select(ut => new
                    {
                        TeamName = ut.Team.Name,
                        SportName = ut.Team.League.Sport.SportName // Ensure this path is correct
                    })
                    .ToList();

                Debug.WriteLine($"HomePage: Found {favoritesFromDb.Count} favorite teams from DB.");
                foreach (var fav in favoritesFromDb)
                {
                    Debug.WriteLine($"HomePage: Favorite: Team='{fav.TeamName}', Sport='{fav.SportName}'");
                }

                footballTeamNames = favoritesFromDb
                    .Where(f => "Football".Equals(f.SportName, StringComparison.OrdinalIgnoreCase))
                    .Select(f => f.TeamName)
                    .ToList();
                Debug.WriteLine($"HomePage: Football (soccer) teams for API-Football: {string.Join(", ", footballTeamNames)}");

                // Separate teams by sport for ESPN API
                nbaTeamNames = favoritesFromDb
                    .Where(f => "Basketball".Equals(f.SportName, StringComparison.OrdinalIgnoreCase))
                    .Select(f => f.TeamName).ToList();
                Debug.WriteLine($"HomePage: NBA teams for ESPN API: {string.Join(", ", nbaTeamNames)}");

                nflTeamNames = favoritesFromDb
                    .Where(f => "American Football".Equals(f.SportName, StringComparison.OrdinalIgnoreCase))
                    .Select(f => f.TeamName).ToList();
                Debug.WriteLine($"HomePage: NFL teams for ESPN API: {string.Join(", ", nflTeamNames)}");

                mlbTeamNames = favoritesFromDb
                    .Where(f => "Baseball".Equals(f.SportName, StringComparison.OrdinalIgnoreCase))
                    .Select(f => f.TeamName).ToList();
                Debug.WriteLine($"HomePage: MLB teams for ESPN API: {string.Join(", ", mlbTeamNames)}");

                nhlTeamNames = favoritesFromDb
                    .Where(f => "Hockey".Equals(f.SportName, StringComparison.OrdinalIgnoreCase)) // Assuming "Hockey" is the SportName in your DB
                    .Select(f => f.TeamName).ToList();
                Debug.WriteLine($"HomePage: NHL teams for ESPN API: {string.Join(", ", nhlTeamNames)}");

            }
            catch (Exception ex)
            {
                Debug.WriteLine($"HomePage: Error fetching favorite teams from DB: {ex.Message}");
                YesterdayResultsList.ItemsSource = new List<Fixture> { new Fixture { TeamA = "Error", TeamB = "DB issue" } };
                return;
            }


            var yesterday = DateTime.UtcNow.Date.AddDays(-1);
            var today = DateTime.UtcNow.Date;
            var tomorrow = DateTime.UtcNow.Date.AddDays(1);

            (List<Fixture> Yesterday, List<Fixture> Today, List<Fixture> Tomorrow) footballFixtures = (new(), new(), new());
            (List<Fixture> Yesterday, List<Fixture> Today, List<Fixture> Tomorrow) espnFixtures = (new(), new(), new());

            // --- ApiFootballService Call ---
            try
            {
                if (footballTeamNames.Any())
                {
                    Debug.WriteLine($"HomePage: Calling ApiFootballService for {footballTeamNames.Count} teams.");
                    var footballApi = new ApiFootballService();
                    footballFixtures.Yesterday = await footballApi.GetFixturesByDateAsync(yesterday, footballTeamNames);
                    footballFixtures.Today = await footballApi.GetFixturesByDateAsync(today, footballTeamNames);
                    footballFixtures.Tomorrow = await footballApi.GetFixturesByDateAsync(tomorrow, footballTeamNames);
                    Debug.WriteLine($"HomePage: ApiFootballService results - Yesterday: {footballFixtures.Yesterday.Count}, Today: {footballFixtures.Today.Count}, Tomorrow: {footballFixtures.Tomorrow.Count}");
                }
                else
                {
                    Debug.WriteLine("HomePage: No football (soccer) teams to query ApiFootballService for.");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"HomePage: Error calling ApiFootballService: {ex}");
            }

            // --- EspnApiService Calls ---
            try
            {
                var espnApi = new EspnApiService(); // Instantiate EspnApiService

                if (nbaTeamNames.Any())
                {
                    Debug.WriteLine($"HomePage: Calling EspnApiService.GetNbaFixturesByDateAsync for {nbaTeamNames.Count} teams.");
                    espnFixtures.Yesterday.AddRange(await espnApi.GetNbaFixturesByDateAsync(yesterday, nbaTeamNames));
                    espnFixtures.Today.AddRange(await espnApi.GetNbaFixturesByDateAsync(today, nbaTeamNames));
                    espnFixtures.Tomorrow.AddRange(await espnApi.GetNbaFixturesByDateAsync(tomorrow, nbaTeamNames));
                }
                if (nflTeamNames.Any())
                {
                    Debug.WriteLine($"HomePage: Calling EspnApiService.GetNflFixturesByDateAsync for {nflTeamNames.Count} teams.");
                    espnFixtures.Yesterday.AddRange(await espnApi.GetNflFixturesByDateAsync(yesterday, nflTeamNames));
                    espnFixtures.Today.AddRange(await espnApi.GetNflFixturesByDateAsync(today, nflTeamNames));
                    espnFixtures.Tomorrow.AddRange(await espnApi.GetNflFixturesByDateAsync(tomorrow, nflTeamNames));
                }
                if (mlbTeamNames.Any())
                {
                    Debug.WriteLine($"HomePage: Calling EspnApiService.GetMlbFixturesByDateAsync for {mlbTeamNames.Count} teams.");
                    espnFixtures.Yesterday.AddRange(await espnApi.GetMlbFixturesByDateAsync(yesterday, mlbTeamNames));
                    espnFixtures.Today.AddRange(await espnApi.GetMlbFixturesByDateAsync(today, mlbTeamNames));
                    espnFixtures.Tomorrow.AddRange(await espnApi.GetMlbFixturesByDateAsync(tomorrow, mlbTeamNames));
                }
                if (nhlTeamNames.Any())
                {
                    Debug.WriteLine($"HomePage: Calling EspnApiService.GetNhlFixturesByDateAsync for {nhlTeamNames.Count} teams.");
                    espnFixtures.Yesterday.AddRange(await espnApi.GetNhlFixturesByDateAsync(yesterday, nhlTeamNames));
                    espnFixtures.Today.AddRange(await espnApi.GetNhlFixturesByDateAsync(today, nhlTeamNames));
                    espnFixtures.Tomorrow.AddRange(await espnApi.GetNhlFixturesByDateAsync(tomorrow, nhlTeamNames));
                }
                Debug.WriteLine($"HomePage: EspnApiService results - Yesterday: {espnFixtures.Yesterday.Count}, Today: {espnFixtures.Today.Count}, Tomorrow: {espnFixtures.Tomorrow.Count}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"HomePage: Error calling EspnApiService methods: {ex}");
            }

            // --- Concatenate and Set ItemsSource ---
            YesterdayResultsList.ItemsSource = footballFixtures.Yesterday
                .Concat(espnFixtures.Yesterday)
                .ToList();

            TodayFixturesList.ItemsSource = footballFixtures.Today
                .Concat(espnFixtures.Today)
                .ToList();

            TomorrowFixturesList.ItemsSource = footballFixtures.Tomorrow
                .Concat(espnFixtures.Tomorrow)
                .ToList();

            // --- Final Check for Empty Data ---
            if (!YesterdayResultsList.ItemsSource.Cast<object>().Any() &&
                !TodayFixturesList.ItemsSource.Cast<object>().Any() &&
                !TomorrowFixturesList.ItemsSource.Cast<object>().Any())
            {
                Debug.WriteLine("HomePage: All ItemSources are empty after API calls.");
                // Provide a generic message if all are empty, or more specific ones as before
                if (footballTeamNames.Any() && !footballFixtures.Today.Any() && !footballFixtures.Yesterday.Any() && !footballFixtures.Tomorrow.Any() &&
                    !nbaTeamNames.Any() && !nflTeamNames.Any() && !mlbTeamNames.Any() && !nhlTeamNames.Any()) // Only if no other sports were queried
                {
                    TodayFixturesList.ItemsSource = new List<Fixture> { new Fixture { TeamA = "No fixtures found for your selected teams." } };
                }
                else if (footballTeamNames.Any() && !footballFixtures.Today.Any() && !footballFixtures.Yesterday.Any() && !footballFixtures.Tomorrow.Any() &&
                         (nbaTeamNames.Any() || nflTeamNames.Any() || mlbTeamNames.Any() || nhlTeamNames.Any()) &&
                         !espnFixtures.Today.Any() && !espnFixtures.Yesterday.Any() && !espnFixtures.Tomorrow.Any())
                {
                    TodayFixturesList.ItemsSource = new List<Fixture> { new Fixture { TeamA = "No fixtures found for your selected teams." } };
                }
            }
        }
        // Removed the old FetchFromFootballApi and FetchFromEspnApi helper methods as their logic
        // is now incorporated directly or handled by the dedicated service classes.
    }
}

