
using уп2.db;
using уп2.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace уп2
{
    public partial class OrdersPage : Page
    {
        private readonly MessageHelper messageHelper =
            new MessageHelper();

        public OrdersPage()
        {
            InitializeComponent();
        }

        private bool IsAdmin()
        {
            return Core.CurrentUser != null &&
                   Core.CurrentUser.IDRole== 1;
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (Core.CurrentUser == null ||
                (Core.CurrentUser.IDRole != 1 &&
                 Core.CurrentUser.IDRole != 2))
            {
                messageHelper.ShowWarning(
                    "Просматривать заказы могут только " +
                    "менеджер и администратор.");

                NavigationService.Navigate(new ProductsPage());
                return;
            }

            UserNameTextBlock.Text = Core.CurrentUser.FIO;

            AdminPanel.Visibility = IsAdmin()
                ? Visibility.Visible
                : Visibility.Collapsed;

            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                var orders = Core.Context.Orders.ToList();

                var addresses = Core.Context
                    .Set<Address>().ToList();

                var users = Core.Context.Users.ToList();
                var orderItems = Core.Context.OrderProduct.ToList();
                var products = Core.Context.Products.ToDictionary(p => p.ProductId, p => p.Artickle);

                var statuses = Core.Context
                    .Set<Status>().ToList();

                var result = orders.Select(order =>
                {
                    var address = addresses.FirstOrDefault(
                        a => a.ID == order.Adress);

                    var user = users.FirstOrDefault(
                        u => u.ID == order.IDUser);

                    var status = statuses.FirstOrDefault(
                        s => s.ID == order.StatusID);

                    return new OrderDisplay
                    {
                        NumberZakaza = order.NumberZakaza,
                        Articles = string.Join(", ", orderItems
                            .Where(i => i.NumberZakaza == order.NumberZakaza)
                            .Select(i => products[i.ProductId])),

                        OrderDate = FormatDate(order.DataZakaza),

                        DeliveryDate = FormatDate(order.DataDostavki),

                        AddressText = address != null
                            ? FormatAddress(address)
                            : "Адрес не найден",

                        UserName = user != null
                            ? user.FIO
                            : "Пользователь не найден",

                        StatusName = status != null
                            ? status.Name
                            : "Статус не найден",

                        Code = Convert.ToString(order.Cod)
                    };
                })
                .OrderByDescending(o => o.NumberZakaza)
                .ToList();

                OrdersGrid.ItemsSource = result;
            }
            catch (Exception ex)
            {
                messageHelper.ShowError(
                    "Не удалось загрузить заказы:\n" +
                    ex.GetBaseException().Message);
            }
        }

        private string FormatAddress(Address address)
        {
            List<string> parts = new List<string>();

            string index = Convert.ToString(address.Index);

            if (!string.IsNullOrWhiteSpace(index))
                parts.Add(index);

            if (!string.IsNullOrWhiteSpace(address.City))
                parts.Add(address.City);

            if (!string.IsNullOrWhiteSpace(address.Street))
                parts.Add(address.Street);

            string houseNumber =
                Convert.ToString(address.HouseNumber);

            if (!string.IsNullOrWhiteSpace(houseNumber))
                parts.Add("д. " + houseNumber);

            return string.Join(", ", parts);
        }

        private string FormatDate(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("dd.MM.yyyy") : "Не указана";
        }

        // Возвращение в каталог
        private void BackButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (NavigationService.CanGoBack)
            {
                NavigationService.GoBack();
            }
            else
            {
                NavigationService.Navigate(new ProductsPage());
            }
        }

        // Добавление заказа
        private void AddOrder_Click(
            object sender, RoutedEventArgs e)
        {
            if (!IsAdmin())
                return;

            NavigationService.Navigate(
                new OrderEditPage());
        }

        // Редактирование заказа
        private void EditOrder_Click(
            object sender, RoutedEventArgs e)
        {
            if (!IsAdmin())
                return;

            OrderDisplay selected =
                OrdersGrid.SelectedItem as OrderDisplay;

            if (selected == null)
            {
                messageHelper.ShowWarning(
                    "Сначала выберите заказ.");
                return;
            }

            NavigationService.Navigate(
                new OrderEditPage(selected.NumberZakaza));
        }

        // Удаление заказа
        private void DeleteOrder_Click(
            object sender, RoutedEventArgs e)
        {
            if (!IsAdmin())
                return;

            OrderDisplay selected =
                OrdersGrid.SelectedItem as OrderDisplay;

            if (selected == null)
            {
                messageHelper.ShowWarning(
                    "Выберите заказ для удаления.");
                return;
            }

            bool confirmed = messageHelper.Confirm(
                "Удалить заказ №" +
                selected.NumberZakaza + "?");

            if (!confirmed)
                return;

            try
            {
                using (var transaction =
                    Core.Context.Database.BeginTransaction())
                {
                    Orders order = Core.Context.Orders.Find(
                        selected.NumberZakaza);

                    if (order == null)
                    {
                        messageHelper.ShowWarning(
                            "Заказ уже отсутствует в базе.");
                        return;
                    }

                    // Сначала удаляем состав заказа
                    var orderItems = Core.Context.OrderProduct
                        .Where(p =>
                            p.NumberZakaza == order.NumberZakaza)
                        .ToList();

                    Core.Context.OrderProduct.RemoveRange(orderItems);

                    Core.Context.SaveChanges();

                    // Затем удаляем сам заказ
                    Core.Context.Orders.Remove(order);

                    Core.Context.SaveChanges();

                    transaction.Commit();
                }

                messageHelper.ShowInfo(
                    "Заказ успешно удалён.");

                LoadOrders();
            }
            catch (Exception ex)
            {
                Core.Context = new BicyclesDBEntities();

                messageHelper.ShowError(
                    "Не удалось удалить заказ:\n" +
                    ex.GetBaseException().Message);
            }
        }
    }

    public class OrderDisplay
    {
        public int NumberZakaza { get; set; }

        public string Articles { get; set; }

        public string OrderDate { get; set; }

        public string DeliveryDate { get; set; }

        public string AddressText { get; set; }

        public string UserName { get; set; }

        public string StatusName { get; set; }

        public string Code { get; set; }
    }
}
