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
    /// Interaction logic for Profile.xaml
    /// </summary>
    public partial class ProfilePage : Page
    {
        private readonly SportsTurfDbContext context = new SportsTurfDbContext();
        private List<Team> favoriteTeams;

        public ProfilePage()
        {
            InitializeComponent();
            this.DataContext = UserSession.LoggedUser;
            LoadFavoritedTeams();
        }

        private void LoadFavoritedTeams()
        {
            favoriteTeams = context.UsersTeams
                .Where(ut => ut.UserId == UserSession.LoggedUser.Id)
                .Include(ut => ut.Team)
                    .ThenInclude(t => t.League)
                .Select(ut => ut.Team)
                .OrderBy(t => t.Name)
                .ToList();

            FavoriteTeamsListBox.ItemsSource = favoriteTeams;
            NoFavoritesMessage.Visibility = favoriteTeams.Any()
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private void RemoveTeam_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is Team team)
            {
                var confirmation = MessageBox.Show(
                    $"Are you sure you want to remove {team.Name} from your favorites?",
                    "Confirm Removal",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (confirmation == MessageBoxResult.Yes)
                {
                    var userTeam = context.UsersTeams.FirstOrDefault(ut =>
                        ut.UserId == UserSession.LoggedUser.Id && ut.TeamId == team.Id);

                    if (userTeam != null)
                    {
                        context.UsersTeams.Remove(userTeam);
                        context.SaveChanges();

                        favoriteTeams.Remove(team);
                        FavoriteTeamsListBox.Items.Refresh();

                        NoFavoritesMessage.Visibility = favoriteTeams.Any()
                            ? Visibility.Collapsed
                            : Visibility.Visible;
                    }
                }
            }
        }
    }
}

    