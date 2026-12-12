
using уп2.db;
using уп2.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace уп2
{
    public partial class OrderEditPage : Page
    {
        private readonly MessageHelper messageHelper =
            new MessageHelper();

        private readonly ObservableCollection<OrderItemRow> items =
            new ObservableCollection<OrderItemRow>();

        private readonly int? editingOrderNumber;

        public OrderEditPage(int? orderNumber = null)
        {
            InitializeComponent();

            editingOrderNumber = orderNumber;

            if (!IsAdmin())
            {
                messageHelper.ShowWarning(
                    "Управлять заказами может только администратор.");

                SaveOrderButton.IsEnabled = false;
                return;
            }

            try
            {
                ItemsGrid.ItemsSource = items;

                LoadLists();

                if (orderNumber.HasValue)
                {
                    PageTitle.Text =
                        "Редактирование заказа №" + orderNumber.Value;

                    LoadOrder(orderNumber.Value);
                }
                else
                {
                    PageTitle.Text = "Создание нового заказа";

                    OrderDatePicker.SelectedDate = DateTime.Today;
                    DeliveryDatePicker.SelectedDate = DateTime.Today;
                }

                UpdateTotal();
            }
            catch (Exception ex)
            {
                messageHelper.ShowError(
                    "Ошибка открытия формы:\n" + ex.Message);

                SaveOrderButton.IsEnabled = false;
            }
        }

        private bool IsAdmin()
        {
            return Core.CurrentUser != null &&
                   Core.CurrentUser.IDRole == 1;
        }

        private void LoadLists()
        {
            // Клиенты
            CustomerBox.ItemsSource =
                Core.Context.Users.ToList();

            CustomerBox.SelectedValuePath = "ID";

            // Адреса
            AddressBox.ItemsSource = Core.Context.Address
                .ToList()
                .Select(a => new OrderAddressChoice
                {
                    ID = a.ID,
                    AddressText =
                        a.Index + ", " +
                        a.City + ", " +
                        a.Street +
                        (!string.IsNullOrWhiteSpace(a.HouseNumber)
                            ? ", д. " + a.HouseNumber
                            : "")
                })
                .ToList();

            AddressBox.SelectedValuePath = "ID";

            // Статусы
            StatusBox.ItemsSource =
                Core.Context.Status.ToList();

            StatusBox.SelectedValuePath = "ID";

            // Товары
            ProductBox.ItemsSource = Core.Context.Products
                .ToList()
                .Select(p => new OrderProductChoice
                {
                    ProductId = p.ProductId,
                    Article = p.Artickle,
                    Name = p.Name,
                    DisplayName = p.Name + " (" + p.Artickle + ")",
                    Stock = p.QuantityStock,
                    Price = Math.Round(
                        p.Price * (100m - p.Discount) / 100m, 2)
                })
                .OrderBy(p => p.Name)
                .ToList();
        }

        private void LoadOrder(int orderNumber)
        {
            Orders order = Core.Context.Orders
                .FirstOrDefault(o =>
                    o.NumberZakaza == orderNumber);

            if (order == null)
            {
                throw new Exception("Заказ не найден.");
            }

            CustomerBox.SelectedValue = order.IDUser;
            AddressBox.SelectedValue = order.Adress;
            StatusBox.SelectedValue = order.StatusID;

            OrderDatePicker.SelectedDate = order.DataZakaza;
            DeliveryDatePicker.SelectedDate = order.DataDostavki;

            var products =
                (List<OrderProductChoice>)ProductBox.ItemsSource;

            var orderProducts = Core.Context.OrderProduct
                .Where(p => p.NumberZakaza == orderNumber)
                .ToList();

            items.Clear();

            foreach (var item in orderProducts)
            {
                var product = products.FirstOrDefault(
                    p => p.ProductId == item.ProductId);

                items.Add(new OrderItemRow
                {
                    ProductId = item.ProductId,
                    Article = product != null ? product.Article : "",
                    Name = product != null
                        ? product.Name
                        : "Товар не найден",
                    Quantity = item.Quantity,
                    Price = product != null
                        ? product.Price
                        : 0
                });
            }

            UpdateTotal();
        }

        // Добавление товара в состав заказа
        private void AddItemButton_Click(
            object sender, RoutedEventArgs e)
        {
            OrderProductChoice product =
                ProductBox.SelectedItem as OrderProductChoice;

            if (product == null)
            {
                messageHelper.ShowWarning("Выберите товар.");
                return;
            }

            int quantity;

            if (!int.TryParse(QuantityBox.Text, out quantity) ||
                quantity <= 0)
            {
                messageHelper.ShowWarning(
                    "Количество должно быть целым числом больше нуля.");
                return;
            }

            OrderItemRow existing = items.FirstOrDefault(
                p => p.Article == product.Article);

            long totalQuantity = (long)quantity +
                (existing != null ? existing.Quantity : 0);

            if (totalQuantity > int.MaxValue)
            {
                messageHelper.ShowWarning(
                    "Слишком большое количество товара.");
                return;
            }

            if (existing != null)
            {
                existing.Quantity = (int)totalQuantity;
                ItemsGrid.Items.Refresh();
            }
            else
            {
                items.Add(new OrderItemRow
                {
                    ProductId = product.ProductId,
                    Article = product.Article,
                    Name = product.Name,
                    Quantity = quantity,
                    Price = product.Price
                });
            }

            QuantityBox.Text = "1";
            UpdateTotal();
        }

        // Удаление товара из состава заказа
        private void RemoveItemButton_Click(
            object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;

            OrderItemRow selected = button != null
                ? button.DataContext as OrderItemRow
                : null;

            if (selected == null)
            {
                messageHelper.ShowWarning(
                    "Выберите товар для удаления.");
                return;
            }

            items.Remove(selected);
            UpdateTotal();
        }

        private void UpdateTotal()
        {
            decimal total = items.Sum(
                p => p.Price * p.Quantity);

            TotalText.Text = "Итого: " +
                total.ToString("N2",
                    CultureInfo.GetCultureInfo("ru-RU")) +
                " ₽";
        }

        // Сохранение заказа
        private void SaveOrderButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (!IsAdmin())
                return;

            if (CustomerBox.SelectedValue == null ||
                AddressBox.SelectedValue == null ||
                StatusBox.SelectedValue == null)
            {
                messageHelper.ShowWarning(
                    "Выберите клиента, адрес и статус.");
                return;
            }

            if ((!editingOrderNumber.HasValue && !OrderDatePicker.SelectedDate.HasValue) ||
                !DeliveryDatePicker.SelectedDate.HasValue)
            {
                messageHelper.ShowWarning(
                    "Укажите даты заказа и доставки.");
                return;
            }

            DateTime? orderDate =
                OrderDatePicker.SelectedDate;

            DateTime deliveryDate =
                DeliveryDatePicker.SelectedDate.Value;

            if (orderDate.HasValue && deliveryDate < orderDate.Value)
            {
                messageHelper.ShowWarning(
                    "Дата доставки не может быть раньше даты заказа.");
                return;
            }

            if (items.Count == 0)
            {
                messageHelper.ShowWarning(
                    "Добавьте хотя бы один товар в заказ.");
                return;
            }

            try
            {
                using (var transaction =
                    Core.Context.Database.BeginTransaction())
                {
                    Orders order;

                    if (editingOrderNumber.HasValue)
                    {
                        order = Core.Context.Orders.Find(
                            editingOrderNumber.Value);

                        if (order == null)
                        {
                            throw new Exception("Заказ не найден.");
                        }
                    }
                    else
                    {
                        int maxCode = Core.Context.Orders
                            .Select(o => (int?)o.Cod)
                            .Max() ?? 0;

                        order = new Orders
                        {
                            Cod = checked(maxCode + 1)
                        };

                        Core.Context.Orders.Add(order);
                    }

                    order.IDUser =
                        (int)CustomerBox.SelectedValue;

                    order.Adress =
                        (int)AddressBox.SelectedValue;

                    order.StatusID =
                        (int)StatusBox.SelectedValue;

                    order.DataZakaza = orderDate;
                    order.DataDostavki = deliveryDate;

                    // Сначала сохраняем сам заказ
                    Core.Context.SaveChanges();

                    // При редактировании заменяем старый состав
                    if (editingOrderNumber.HasValue)
                    {
                        var oldItems = Core.Context.OrderProduct
                            .Where(p =>
                                p.NumberZakaza == order.NumberZakaza)
                            .ToList();

                        Core.Context.OrderProduct.RemoveRange(oldItems);
                        Core.Context.SaveChanges();
                    }

                    // Сохраняем новый состав
                    foreach (var item in items)
                    {
                        Core.Context.OrderProduct.Add(
                            new OrderProduct
                            {
                                NumberZakaza = order.NumberZakaza,
                                ProductId = item.ProductId,
                                Quantity = item.Quantity
                            });
                    }

                    Core.Context.SaveChanges();
                    transaction.Commit();
                }

                messageHelper.ShowInfo("Заказ успешно сохранён.");

                GoBack();
            }
            catch (Exception ex)
            {
                Core.Context = new BicyclesDBEntities();

                messageHelper.ShowError(
                    "Не удалось сохранить заказ:\n" +
                    ex.GetBaseException().Message);
            }
        }

        // Возвращение к списку заказов
        private void BackButton_Click(
            object sender, RoutedEventArgs e)
        {
            GoBack();
        }

        private void GoBack()
        {
            if (NavigationService != null &&
                NavigationService.CanGoBack)
            {
                NavigationService.GoBack();
            }
            else if (NavigationService != null)
            {
                NavigationService.Navigate(new OrdersPage());
            }
        }
    }

    // Адрес для ComboBox
    public class OrderAddressChoice
    {
        public int ID { get; set; }
        public string AddressText { get; set; }
    }

    // Товар для ComboBox
    public class OrderProductChoice
    {
        public int ProductId { get; set; }
        public string Article { get; set; }
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public int Stock { get; set; }
        public decimal Price { get; set; }
    }

    // Строка состава заказа
    public class OrderItemRow
    {
        public int ProductId { get; set; }
        public string Article { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }

        public string PriceText
        {
            get { return Price.ToString("N2") + " ₽"; }
        }

        public string TotalText
        {
            get
            {
                return (Price * Quantity).ToString("N2") + " ₽";
            }
        }
    }
}
