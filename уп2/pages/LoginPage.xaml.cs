using уп2.db;
using уп2.Helpers;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace уп2
{
    public partial class LoginPage : Page
    {
        private readonly MessageHelper messageHelper = new MessageHelper();

        public LoginPage()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender,
            RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = UserPasswordBox.Password;

            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                messageHelper.ShowWarning("Введите логин и пароль.");
                return;
            }

            try
            {
                var user = Core.Context.Users.FirstOrDefault(
                    u => u.Login == login &&
                         u.Password == password);

                if (user == null)
                {
                    messageHelper.ShowError("Неверный логин или пароль.");
                    return;
                }

                if (user.IDRole < 1 || user.IDRole > 3)
                {
                    messageHelper.ShowError("У пользователя неизвестная роль.");
                    return;
                }


                OpenCatalog(user);
            }
            catch (Exception ex)
            {
                messageHelper.ShowError("Ошибка подключения к базе данных:\n" +
                    ex.Message);
            }
        }

        private void GuestButton_Click(object sender,
            RoutedEventArgs e)
        {
            OpenCatalog(null);
        }

        private void OpenCatalog(Users user)
        {
            Core.CurrentUser = user;
            NavigationService.Navigate(new ProductsPage());
        }
    }
}
