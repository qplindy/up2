using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace уп2.Pages
{
    public partial class OrdersPage : Page
    {
        public OrdersPage()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            // Используем Include для подгрузки связанных таблиц (Статусы и ПВЗ)
            lstOrders.ItemsSource = уп2.Core.Context.Orders
                .Include("Status")
                .Include("PVZ")
                .ToList();

            if (уп2.Core.CurrentUser != null)
            {
                txtUserInfoOrders.Text = уп2.Core.CurrentUser.FIO;
                if (уп2.Core.IsAdmin())
                {
                    TovarPanel.Visibility = Visibility.Visible;
                }
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new CatalogPage());
        }

        private void lstOrders_SelectionChanged(object sender, MouseButtonEventArgs e)
        {
            if (уп2.Core.IsAdmin() && lstOrders.SelectedItem is уп2.Orders order)
            {
                var window = new уп2.Window.CrudOrders(order.IDOrder);
                window.ShowDialog();
                LoadData();
            }
        }

        private void ButtonAddOrder_Click(object sender, RoutedEventArgs e)
        {
            var window = new уп2.Window.CrudOrders(null);
            window.ShowDialog();
            LoadData();
        }

        private void ButtonDeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (lstOrders.SelectedItem is уп2.Orders order)
            {
                if (MessageBox.Show("Удалить заказ?", "Вопрос", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    уп2.Core.Context.Orders.Remove(order);
                    уп2.Core.Context.SaveChanges();
                    LoadData();
                }
            }
        }
    }
}