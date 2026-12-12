using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace уп2.Pages
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль.");
                return;
            }

            var user = уп2.Core.Context.Users.FirstOrDefault(u => u.Login == login && u.Password == password);

            if (user == null)
            {
                MessageBox.Show("Неверный логин или пароль.");
                return;
            }

            уп2.Core.CurrentUser = user;
            NavigationService.Navigate(new CatalogPage());
        }

        private void btnGuest_Click(object sender, RoutedEventArgs e)
        {
            уп2.Core.CurrentUser = null;
            NavigationService.Navigate(new CatalogPage());
        }
    }
}