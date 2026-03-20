using Microsoft.EntityFrameworkCore;
using SportsTurf.Models;
using System;
using System.Collections.Generic;
using System.Linq;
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
    /// Interaction logic for Teams.xaml
    /// </summary>
    public partial class TeamsPage : Page
    {
        private SportsTurfDbContext context = new SportsTurfDbContext();

        // Define constants for the "All Sports" option
        public const int AllSportsId = 0; // Using 0, assuming 0 is not a valid DB ID for a sport
        public const string AllSportsName = "-- All Sports --";

        public TeamsPage()
        {
            InitializeComponent();
            ListSports();

            // Default to "All Sports" selection
            if (SportsBox.Items.Count > 0)
            {
                SportsBox.SelectedIndex = 0; // This will trigger SportComboBox_SelectionChanged
            }
            else
            {
                // If no sports at all (even "All Sports" couldn't be added), update with empty.
                UpdateTeamList();
            }
        }

        private void ListSports()
        {
            var sportsFromDb = context.Sports.OrderBy(s => s.SportName).ToList();

            var allSportsOption = new Sport { Id = AllSportsId, SportName = AllSportsName };

            var finalSportsList = new List<Sport> { allSportsOption };
            finalSportsList.AddRange(sportsFromDb);

            SportsBox.ItemsSource = finalSportsList;
        }

        private void UpdateTeamList()
        {
            string searchQuery = SearchBox.Text.Trim().ToLower();
            var selectedSport = SportsBox.SelectedItem as Sport;
            var selectedLeague = LeagueListBox.SelectedItem as League; // Will be null if LeagueListBox is disabled

            IQueryable<Team> teamsQuery;

            if (selectedSport != null && selectedSport.Id == AllSportsId)
            {
                // "All Sports" is selected. Ignore league.
                teamsQuery = context.Teams.Include(t => t.League); // Include League for context if needed later
            }
            else if (selectedLeague != null) // A specific league is selected (implies a specific sport is also selected)
            {
                teamsQuery = context.Teams.Where(t => t.LeagueId == selectedLeague.Id)
                                          .Include(t => t.League);
            }
            else if (selectedSport != null) // A specific sport is selected, but no league selected from LeagueListBox
            {
                teamsQuery = context.Teams.Where(t => t.League.SportId == selectedSport.Id)
                                          .Include(t => t.League);
            }
            else // No sport selected (shouldn't happen if "All Sports" is default, but as a fallback)
            {
                if (string.IsNullOrEmpty(searchQuery))
                {
                    TeamListBox.ItemsSource = null; // Show nothing if no filters and no search
                    return;
                }
                else
                {
                    // If search query exists, search all teams
                    teamsQuery = context.Teams.Include(t => t.League);
                }
            }

            if (!string.IsNullOrEmpty(searchQuery))
            {
                teamsQuery = teamsQuery.Where(t => t.Name.ToLower().Contains(searchQuery));
            }

            TeamListBox.ItemsSource = teamsQuery.OrderBy(t => t.Name).ToList();
        }

        private void SportComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedSport = SportsBox.SelectedItem as Sport;

            LeagueListBox.ItemsSource = null;
            LeagueListBox.SelectedItem = null; // Clear previous selection

            bool leagueAutoSelected = false;

            if (selectedSport != null && selectedSport.Id != AllSportsId) // A specific sport is selected
            {
                LeagueListBox.IsEnabled = true; // Enable league selection
                var leagues = context.Leagues
                    .Where(l => l.SportId == selectedSport.Id)
                    .OrderBy(l => l.LeagueName)
                    .ToList();
                LeagueListBox.ItemsSource = leagues;

                if (LeagueListBox.Items.Count > 0)
                {
                    // Auto-select the first league only if the sport selection genuinely changed
                    // and it's not just a programmatic refresh or the "All Sports" option.
                    if (e.AddedItems.Count > 0 && e.AddedItems[0] == selectedSport)
                    {
                        LeagueListBox.SelectedIndex = 0; // This will trigger LeagueListBox_SelectionChanged
                        leagueAutoSelected = true;
                    }
                }
            }
            else // "All Sports" is selected or no sport is selected
            {
                LeagueListBox.IsEnabled = false; // Disable league selection
            }

            // If a league was NOT auto-selected (e.g. "All Sports", or sport has no leagues, or selection didn't change to trigger auto-select),
            // then update the team list based on the current sport selection.
            // If a league WAS auto-selected, its own SelectionChanged event will call UpdateTeamList.
            if (!leagueAutoSelected)
            {
                UpdateTeamList();
            }
        }

        private void LeagueListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateTeamList();
        }

        private void SearchBox_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                UpdateTeamList();
            }
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            UpdateTeamList();
        }

        private void ClearSearchButton_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = string.Empty;
            UpdateTeamList();
        }

        private void FavoriteButton_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is Team team)
            {
                if (UserSession.LoggedUser != null)
                {
                    var isFavorite = context.UsersTeams.Any(ut =>
                        ut.UserId == UserSession.LoggedUser.Id && ut.TeamId == team.Id);
                    button.Content = isFavorite ? "♥" : "♡";
                    button.IsEnabled = true;
                }
                else
                {
                    button.Content = "♡";
                    button.IsEnabled = false;
                }
            }
        }

        private void FavoriteTeam_Click(object sender, RoutedEventArgs e)
        {
            if (UserSession.LoggedUser == null)
            {
                MessageBox.Show("Please log in to manage your favorite teams.", "Login Required", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (sender is Button button && button.Tag is Team team)
            {
                var userTeam = context.UsersTeams.FirstOrDefault(ut =>
                    ut.UserId == UserSession.LoggedUser.Id && ut.TeamId == team.Id);

                if (userTeam == null)
                {
                    context.UsersTeams.Add(new UsersTeam
                    {
                        UserId = UserSession.LoggedUser.Id,
                        TeamId = team.Id
                    });
                    button.Content = "♥";
                }
                else
                {
                    context.UsersTeams.Remove(userTeam);
                    button.Content = "♡";
                }
                context.SaveChanges();
            }
        }
    }
}