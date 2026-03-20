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
using System.Windows.Shapes;

namespace SportsTurf.Views
{
    /// <summary>
    /// Interaction logic for Home.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            //UserSession.SimulateLogin();
            //UserSession.ClearSession();
            if (!UserSession.IsLoggedIn())
            {
                StartWindow startWindow = new StartWindow();
                startWindow.Show();
                this.Close();
            }
            else
            {
                LoadHomePage();
            }
        }
        private void LoadHomePage()
        {
            MainContent.Navigate(new HomePage());
        }

        private void HomeButton_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Navigate(new HomePage());
        }

        private void TeamsButton_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Navigate(new TeamsPage());
        }

        private void ProfileButton_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Navigate(new ProfilePage());
        }

        private void Navbar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
