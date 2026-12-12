
using уп2.db;
using уп2.Helpers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace уп2
{
    public partial class ProductsPage : Page
    {
        private readonly MessageHelper messageHelper =
            new MessageHelper();

        private List<CatalogProduct> allProducts =
            new List<CatalogProduct>();

        private bool filtersReady = false;

        public ProductsPage()
        {
            InitializeComponent();
        }

        private bool IsAdmin()
        {
            return Core.CurrentUser != null &&
                   Core.CurrentUser.IDRole == 1;
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            int role = 0;

            if (Core.CurrentUser == null)
            {
                UserNameTextBlock.Text = "Гость";
            }
            else
            {
                UserNameTextBlock.Text = Core.CurrentUser.FIO;
                role = Core.CurrentUser.IDRole;
            }

            // Фильтры для администратора и менеджера
            FiltersPanel.Visibility =
                role == 1 || role == 2
                ? Visibility.Visible
                : Visibility.Collapsed;

            // Управление товарами для администратора
            AdminPanel.Visibility =
                role == 1
                ? Visibility.Visible
                : Visibility.Collapsed;

            // Заказы для администратора и менеджера
            OrdersButton.Visibility =
                role == 1 || role == 2
                ? Visibility.Visible
                : Visibility.Collapsed;

            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                // Получаем товары через Entity Framework
                var products = Core.Context.Products.ToList();

                var categories = Core.Context
                    .Set<Gategori>()
                    .ToDictionary(x => x.ID, x => x.Name);

                var manufacturers = Core.Context
                    .Set<Manufacturers>()
                    .ToDictionary(x => x.ID, x => x.Name);

                var suppliers = Core.Context
                    .Set<Suppliers>()
                    .ToDictionary(x => x.ID, x => x.Name);

                var catalog = new List<CatalogProduct>();
                foreach (var p in products)
                {
                    catalog.Add(new CatalogProduct
                    {
                        ProductId = p.ProductId,
                        Artickle = p.Artickle,
                        Name = p.Name,
                        Description = p.Description,
                        Unit = p.Unit,
                        Price = p.Price,
                        Discount = p.Discount,
                        QuantityStock = p.QuantityStock,
                        Image = p.Image,

                        CategoryName =
                            categories.ContainsKey(p.IDCategory)
                            ? categories[p.IDCategory]
                            : "",

                        ManufacturerName =
                            manufacturers.ContainsKey(p.IDManufacturer)
                            ? manufacturers[p.IDManufacturer]
                            : "",

                        SupplierName =
                            suppliers.ContainsKey(p.IDSupplier)
                            ? suppliers[p.IDSupplier]
                            : ""
                    });
                }

                allProducts = catalog;

                // Диапазоны скидок из задания
                filtersReady = false;
                DiscountComboBox.SelectedIndex = 0;

                SortComboBox.SelectedIndex = 0;
                SearchTextBox.Clear();

                filtersReady = true;

                ApplyFilters();
            }
            catch (Exception ex)
            {
                messageHelper.ShowError(
                    "Не удалось загрузить товары:\n" +
                    ex.GetBaseException().Message);
            }
        }

        // Изменение поиска, фильтра или сортировки
        private void Filters_Changed(
            object sender, RoutedEventArgs e)
        {
            if (filtersReady)
            {
                ApplyFilters();
            }
        }

        private void ApplyFilters()
        {
            IEnumerable<CatalogProduct> result = allProducts;

            // Поиск по всем текстовым полям
            string search = SearchTextBox.Text.Trim();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string[] words = search.Split(
                    new[] { ' ' },
                    StringSplitOptions.RemoveEmptyEntries);

                result = result.Where(p =>
                {
                    string text = string.Join(" ", new[]
                    {
                        p.Artickle ?? "",
                        p.Name ?? "",
                        p.Description ?? "",
                        p.Unit ?? "",
                        p.CategoryName ?? "",
                        p.ManufacturerName ?? "",
                        p.SupplierName ?? ""
                    });

                    return words.All(word =>
                        text.IndexOf(
                            word,
                            StringComparison.CurrentCultureIgnoreCase
                        ) >= 0);
                });
            }

            // Фильтрация по размеру скидки
            switch (DiscountComboBox.SelectedIndex)
            {
                case 1:
                    result = result.Where(p => p.Discount < 12);
                    break;
                case 2:
                    result = result.Where(p => p.Discount >= 12 && p.Discount < 19);
                    break;
                case 3:
                    result = result.Where(p => p.Discount >= 19);
                    break;
            }

            // Сортировка
            switch (SortComboBox.SelectedIndex)
            {
                case 1:
                    result = result.OrderBy(p => p.Price);
                    break;

                case 2:
                    result = result.OrderByDescending(p => p.Price);
                    break;

                case 3:
                    result = result.OrderBy(p => p.QuantityStock);
                    break;

                case 4:
                    result = result.OrderByDescending(
                        p => p.QuantityStock);
                    break;

                case 5:
                    result = result.OrderBy(p => p.Discount);
                    break;

                case 6:
                    result = result.OrderByDescending(
                        p => p.Discount);
                    break;
            }

            ProductsList.ItemsSource = result.ToList();
        }

        // Переход к заказам
        private void OrdersButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (Core.CurrentUser == null)
                return;

            int role = Core.CurrentUser.IDRole;

            if (role != 1 && role != 2)
                return;

            NavigationService.Navigate(new OrdersPage());
        }

        // Добавление товара
        private void AddProduct_Click(
            object sender, RoutedEventArgs e)
        {
            if (!IsAdmin())
                return;

            NavigationService.Navigate(new ProductEditPage());
        }

        // Редактирование товара
        private void EditProduct_Click(
            object sender, RoutedEventArgs e)
        {
            EditSelectedProduct();
        }

        // Двойной клик по товару
        private void ProductsList_MouseDoubleClick(
            object sender, MouseButtonEventArgs e)
        {
            if (ProductsList.SelectedItem != null)
            {
                EditSelectedProduct();
            }
        }

        private void EditSelectedProduct()
        {
            if (!IsAdmin())
                return;

            CatalogProduct selected =
                ProductsList.SelectedItem as CatalogProduct;

            if (selected == null)
            {
                messageHelper.ShowWarning(
                    "Сначала выберите товар.");
                return;
            }

            NavigationService.Navigate(
                new ProductEditPage(selected.ProductId));
        }

        // Удаление товара
        private void DeleteProduct_Click(
            object sender, RoutedEventArgs e)
        {
            if (!IsAdmin())
                return;

            CatalogProduct selected =
                ProductsList.SelectedItem as CatalogProduct;

            if (selected == null)
            {
                messageHelper.ShowWarning(
                    "Выберите товар для удаления.");
                return;
            }

            try
            {
                // Товары из заказов удалять нельзя
                bool inOrders = Core.Context
                    .Set<OrderProduct>()
                    .Any(p => p.ProductId == selected.ProductId);

                if (inOrders)
                {
                    messageHelper.ShowWarning(
                        "Товар присутствует в заказе. " +
                        "Удаление запрещено.");
                    return;
                }

                bool confirmed = messageHelper.Confirm(
                    "Удалить товар «" + selected.Name + "»?");

                if (!confirmed)
                    return;

                Products product = Core.Context.Products
                    .Find(selected.ProductId);

                if (product == null)
                {
                    messageHelper.ShowWarning(
                        "Товар уже отсутствует в базе данных.");

                    LoadProducts();
                    return;
                }

                Core.Context.Products.Remove(product);
                Core.Context.SaveChanges();

                messageHelper.ShowInfo(
                    "Товар успешно удалён.");

                LoadProducts();
            }
            catch (Exception ex)
            {
                Core.Context = new BicyclesDBEntities();

                messageHelper.ShowError(
                    "Не удалось удалить товар:\n" +
                    ex.GetBaseException().Message);
            }
        }

        // Выход из учётной записи
        private void LogoutButton_Click(
            object sender, RoutedEventArgs e)
        {
            Core.CurrentUser = null;

            NavigationService.Navigate(new LoginPage());

            while (NavigationService.CanGoBack)
            {
                NavigationService.RemoveBackEntry();
            }
        }
    }

    // Данные для карточек товаров
    public class CatalogProduct
    {
        public int ProductId { get; set; }
        public string Artickle { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Unit { get; set; }

        public decimal Price { get; set; }
        public decimal Discount { get; set; }
        public int QuantityStock { get; set; }

        public string Image { get; set; }

        public string CategoryName { get; set; }
        public string ManufacturerName { get; set; }
        public string SupplierName { get; set; }

        public string ManufacturerText
        {
            get
            {
                return "Производитель: " + ManufacturerName;
            }
        }

        public string SupplierText
        {
            get
            {
                return "Поставщик: " + SupplierName;
            }
        }

        public string UnitText
        {
            get
            {
                return "Единица измерения: " + Unit;
            }
        }

        public string StockText
        {
            get
            {
                return "Количество на складе: " + QuantityStock;
            }
        }

        public string DiscountText
        {
            get
            {
                return Discount.ToString("0.##") + "%";
            }
        }

        public string OriginalPriceText
        {
            get
            {
                return FormatPrice(Price);
            }
        }

        public string ActualPriceText
        {
            get
            {
                decimal price =
                    Price * (100m - Discount) / 100m;

                return FormatPrice(Math.Round(price, 2));
            }
        }

        public Visibility OldPriceVisibility
        {
            get
            {
                return Discount > 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        public Brush TextBrush
        {
            get
            {
                return QuantityStock > 0 && Discount > 15
                    ? Brushes.White : Brushes.Black;
            }
        }

        public Brush BackgroundBrush
        {
            get
            {
                if (QuantityStock == 0)
                    return Brushes.LightGray;

                if (Discount > 15)
                {
                    return new SolidColorBrush(
                        Color.FromRgb(72, 61, 139));
                }

                return Brushes.White;
            }
        }

        public BitmapImage ImagePath
        {
            get
            {
                string folder = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "images");

                string fileName =
                    string.IsNullOrWhiteSpace(Image)
                    ? "picture.png"
                    : Path.GetFileName(Image);

                string path = Path.Combine(folder, fileName);

                if (!File.Exists(path))
                {
                    path = Path.Combine(
                        folder, "picture.png");
                }

                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(Path.GetFullPath(path));
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
        }

        private string FormatPrice(decimal price)
        {
            return price.ToString(
                "N2",
                CultureInfo.GetCultureInfo("ru-RU")) + " ₽";
        }
    }
}
