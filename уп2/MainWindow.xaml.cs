using System.Windows;
using System.Windows.Controls;

namespace уп2
{
    public partial class MainWindow : System.Windows.Window
    {
        public MainWindow()
        {
            InitializeComponent();
            // Запускаем страницу авторизации
            MainFrame.Navigate(new уп2.Pages.LoginPage());
        }

        private void MainFrame_Navigated(object sender, System.Windows.Navigation.NavigationEventArgs e)
        {
            // Автоматически меняем заголовок окна под название страницы
            if (e.Content is Page page)
            {
                Title = page.Title;
            }
        }
    }
}