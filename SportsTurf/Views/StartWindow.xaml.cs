using Microsoft.EntityFrameworkCore;
using SportsTurf.Models;
using SportsTurf.Views;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace SportsTurf
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class StartWindow : Window
    {
        public StartWindow()
        {
            InitializeComponent();
            UpdateForm();
        }

        private bool isLogin = true;


        private async void LoginButton(object sender, RoutedEventArgs e)    //function for logging in. 
        {
            string Username = LoginUsernameBox.Text;
            string Password = LoginPasswordBox.Password;

            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                MessageBox.Show("Enter both Username and Password.", "Empty Field", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (var context = new SportsTurfDbContext())
            {
                var user = await context.Users.FirstOrDefaultAsync(u => u.Username == Username);    //checks fields with the table in db.
                if (user != null && PasswordHasher.VerifyPassword(Password, user.PasswordHash))
                {
                    UserSession.SetUserSession(user);
                    MainWindow homeWindow = new MainWindow();
                    homeWindow.Show();
                    this.Close();

                }
                else
                {
                    MessageBox.Show("Invalid Username or Password.", "Inavlid Login", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void RegisterButton(object sender, RoutedEventArgs e)         //function for registration.
        {
            string Username = RegisterUsernameBox.Text;
            string Email = RegisterEmailBox.Text;
            string Password1 = RegisterPassword1Box.Password;
            string Password2 = RegisterPassword2Box.Password;

            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password1) || string.IsNullOrWhiteSpace(Password2))
            {
                MessageBox.Show("All fields must be filled.", "Empty Field", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var emailChecker = new EmailAddressAttribute();
            if (!emailChecker.IsValid(Email))
            {
                MessageBox.Show("Invalid Email.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Password1.Length < 6 || !Password1.Any(char.IsDigit) || !Password1.Any(char.IsUpper))
            {
                MessageBox.Show("Password needs be at least 6 characters, contain a number and 1 uppercase letter.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Password1 != Password2)
            {
                MessageBox.Show("Passwords do not match.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (var context = new SportsTurfDbContext())
            {
                bool UsernameExists = await context.Users.AnyAsync(u => u.Username == Username);
                if (UsernameExists)
                {
                    MessageBox.Show("Username already exists.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                bool EmailExists = await context.Users.AnyAsync(u => u.Email == Email);
                if (EmailExists)
                {
                    MessageBox.Show("Email already in use.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var newUser = new User          //adds the the fields into the table in the database.
                {
                    Username = Username,
                    Email = Email,
                    PasswordHash = PasswordHasher.HashPassword(Password1),
                    CreatedAt = DateTime.Now
                };

                context.Users.Add(newUser);
                await context.SaveChangesAsync();

                UserSession.SetUserSession(newUser);
                MainWindow homeWindow = new MainWindow();
                homeWindow.Show();
                this.Close();
            }
        }

        private void ChangeFormType(object sender, MouseButtonEventArgs e)          //changes the form from login/register when its clicked.
        {
            isLogin = !isLogin;
            UpdateForm();
        }
        private void UpdateForm()       //based on boolean, toggle between login and registration panel.
        {
            if (isLogin)
            {
                LoginPanel.Visibility = Visibility.Visible;
                RegisterPanel.Visibility = Visibility.Collapsed;
                ToggleTextBlock.Text = "Click here to register";
            }
            else
            {
                LoginPanel.Visibility = Visibility.Collapsed;
                RegisterPanel.Visibility = Visibility.Visible;
                ToggleTextBlock.Text = "Back to login";
            }
            ClearLoginFields();
            ClearRegisterFields();
        }
        private void ClearLoginFields()     //clears fields
        {
            LoginUsernameBox.Text = "";
            LoginPasswordBox.Password = "";
        }

        private void ClearRegisterFields()      //clear fields
        {
            RegisterUsernameBox.Text = "";
            RegisterEmailBox.Text = "";
            RegisterPassword1Box.Password = "";
            RegisterPassword2Box.Password = "";
        }

    }
}
