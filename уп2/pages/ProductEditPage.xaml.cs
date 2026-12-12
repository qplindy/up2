
using Microsoft.Win32;
using уп2.db;
using уп2.Helpers;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace уп2
{
    public partial class ProductEditPage : Page
    {
        private readonly MessageHelper messageHelper =
            new MessageHelper();

        private Products product;
        private readonly int? editingProductId;
        private string selectedImagePath;

        public ProductEditPage(int? productId = null)
        {
            InitializeComponent();
            editingProductId = productId;

            if (!IsAdmin())
            {
                messageHelper.ShowWarning(
                    "Редактировать товары может только администратор.");

                SaveButton.IsEnabled = false;
                ChooseImageButton.IsEnabled = false;
                return;
            }

            try
            {
                CategoryComboBox.ItemsSource =
                    Core.Context.Set<Gategori>().ToList();

                ManufacturerComboBox.ItemsSource =
                    Core.Context.Set<Manufacturers>().ToList();

                SupplierComboBox.ItemsSource =
                    Core.Context.Set<Suppliers>().ToList();

                ArticleTextBox.IsReadOnly = true;

                if (!productId.HasValue)
                {
                    PageTitle.Text = "Добавление товара";

                    ArticleTextBox.Text = "Автоматически";
                    DiscountTextBox.Text = "0";
                    QuantityTextBox.Text = "0";

                    ShowImage(null);
                }
                else
                {
                    PageTitle.Text = "Редактирование товара";
                    LoadProduct(productId.Value);
                }
            }
            catch (Exception ex)
            {
                messageHelper.ShowError(
                    "Не удалось открыть форму:\n" +
                    ex.GetBaseException().Message);

                SaveButton.IsEnabled = false;
            }
        }

        private bool IsAdmin()
        {
            return Core.CurrentUser != null &&
                   Core.CurrentUser.IDRole == 1;
        }

        private void LoadProduct(int productId)
        {
            product = Core.Context.Products.Find(productId);

            if (product == null)
            {
                throw new Exception("Товар не найден.");
            }

            ProductIdPanel.Visibility = Visibility.Visible;
            ProductIdTextBox.Text = product.ProductId.ToString();
            ArticleTextBox.Text = product.Artickle;
            NameTextBox.Text = product.Name;
            DescriptionTextBox.Text = product.Description;
            UnitTextBox.Text = product.Unit;

            PriceTextBox.Text = product.Price.ToString(
                "0.##",
                CultureInfo.GetCultureInfo("ru-RU"));

            QuantityTextBox.Text =
                product.QuantityStock.ToString();

            DiscountTextBox.Text =
                product.Discount.ToString("0.##", CultureInfo.GetCultureInfo("ru-RU"));

            CategoryComboBox.SelectedValue =
                product.IDCategory;

            ManufacturerComboBox.SelectedValue =
                product.IDManufacturer;

            SupplierComboBox.SelectedValue =
                product.IDSupplier;

            ShowImage(product.Image);
        }

        private void ShowImage(string imageName)
        {
            string folder = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "images");

            string fileName = string.IsNullOrWhiteSpace(imageName)
                ? "picture.png"
                : Path.GetFileName(imageName);

            string path = Path.Combine(folder, fileName);

            if (!File.Exists(path))
            {
                path = Path.Combine(folder, "picture.png");
            }

            if (File.Exists(path))
            {
                ProductImage.Source = ReadBitmap(path);
            }
            else
            {
                ProductImage.Source = null;
            }
        }

        private BitmapImage ReadBitmap(string path)
        {
            BitmapImage bitmap = new BitmapImage();

            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(Path.GetFullPath(path));
            bitmap.EndInit();

            bitmap.Freeze();

            return bitmap;
        }

        private void ChooseImageButton_Click(
            object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();

            dialog.Filter =
                "Изображения|*.png;*.jpg;*.jpeg";

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    BitmapImage preview = ReadBitmap(dialog.FileName);

                    selectedImagePath = dialog.FileName;
                    ProductImage.Source = preview;
                }
                catch (Exception ex)
                {
                    messageHelper.ShowError(
                        "Не удалось открыть изображение:\n" +
                        ex.GetBaseException().Message);
                }
            }
        }

        private string SaveImage(string sourcePath)
        {
            string folder = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "images");

            Directory.CreateDirectory(folder);

            string fileName = "product_" +
                Guid.NewGuid().ToString("N") + ".png";

            string destination =
                Path.Combine(folder, fileName);

            BitmapImage bitmap = ReadBitmap(sourcePath);

            double scale = Math.Min(
                1.0,
                Math.Min(
                    300.0 / bitmap.PixelWidth,
                    200.0 / bitmap.PixelHeight));

            TransformedBitmap resized = new TransformedBitmap(
                bitmap,
                new ScaleTransform(scale, scale));

            PngBitmapEncoder encoder = new PngBitmapEncoder();

            encoder.Frames.Add(
                BitmapFrame.Create(resized));

            using (FileStream stream = File.Create(destination))
            {
                encoder.Save(stream);
            }

            return fileName;
        }

        private string GenerateArticle()
        {
            var articles = Core.Context.Products
                .Select(p => p.Artickle)
                .ToList();

            int maxNumber = 0;

            foreach (string article in articles)
            {
                if (string.IsNullOrWhiteSpace(article) ||
                    !article.StartsWith("NEW"))
                {
                    continue;
                }

                int number;

                if (int.TryParse(article.Substring(3), out number))
                {
                    if (number > maxNumber)
                    {
                        maxNumber = number;
                    }
                }
            }

            int newNumber = checked(maxNumber + 1);

            return "NEW" + newNumber.ToString("D6");
        }

        private void SaveButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (!IsAdmin())
            {
                return;
            }

            string name = NameTextBox.Text.Trim();
            string unit = UnitTextBox.Text.Trim();
            string priceText = PriceTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(unit))
            {
                messageHelper.ShowWarning(
                    "Заполните наименование и единицу измерения.");
                return;
            }

            if (name.Length > 350 || unit.Length > 30)
            {
                messageHelper.ShowWarning("Слишком длинное наименование или единица измерения.");
                return;
            }

            // Проверка цены с копейками
            decimal price;

            bool correctFormat = Regex.IsMatch(
                priceText,
                @"^\d+([.,]\d{1,2})?$");

            if (!correctFormat ||
                !decimal.TryParse(
                    priceText.Replace('.', ','),
                    NumberStyles.Number,
                    CultureInfo.GetCultureInfo("ru-RU"),
                    out price) ||
                price < 0 ||
                price > 9999999999.99m)
            {
                messageHelper.ShowWarning(
                    "Введите корректную цену.\n" +
                    "Например: 125,50 или 125.50.\n" +
                    "Цена не может быть отрицательной.");
                return;
            }

            // Проверка количества
            int quantity;

            if (!int.TryParse(
                    QuantityTextBox.Text.Trim(),
                    out quantity) ||
                quantity < 0)
            {
                messageHelper.ShowWarning(
                    "Количество должно быть целым " +
                    "неотрицательным числом.");
                return;
            }

            // Проверка скидки
            decimal discount;

            if (!decimal.TryParse(
                    DiscountTextBox.Text.Trim().Replace('.', ','),
                    NumberStyles.Number,
                    CultureInfo.GetCultureInfo("ru-RU"),
                    out discount) ||
                discount < 0 ||
                discount > 100 || decimal.Round(discount, 2) != discount)
            {
                messageHelper.ShowWarning(
                    "Скидка должна быть от 0 до 100%.");
                return;
            }

            // Проверка справочников
            if (CategoryComboBox.SelectedValue == null ||
                ManufacturerComboBox.SelectedValue == null ||
                SupplierComboBox.SelectedValue == null)
            {
                messageHelper.ShowWarning(
                    "Выберите категорию, производителя и поставщика.");
                return;
            }

            string oldImage =
                product == null ? null : product.Image;

            string newImage = null;

            try
            {
                bool isNew = !editingProductId.HasValue;
                if (!isNew)
                {
                    product = Core.Context.Products.Find(editingProductId.Value);
                    if (product == null)
                    {
                        throw new Exception("Товар не найден.");
                    }
                    oldImage = product.Image;
                }

                if (isNew)
                {
                    product = new Products();
                    product.Artickle = GenerateArticle();
                }

                product.Name = name;
                product.Description =
                    DescriptionTextBox.Text.Trim();

                product.Unit = unit;
                product.Price = price;
                product.QuantityStock = quantity;
                product.Discount = discount;

                product.IDCategory =
                    (int)CategoryComboBox.SelectedValue;

                product.IDManufacturer =
                    (int)ManufacturerComboBox.SelectedValue;

                product.IDSupplier =
                    (int)SupplierComboBox.SelectedValue;

                // Сохраняем новую фотографию
                if (!string.IsNullOrEmpty(selectedImagePath))
                {
                    newImage = SaveImage(selectedImagePath);
                    product.Image = newImage;
                }

                if (isNew)
                {
                    Core.Context.Products.Add(product);
                }

                Core.Context.SaveChanges();
            }
            catch (Exception ex)
            {
                // Убираем новую фотографию при ошибке
                if (newImage != null)
                {
                    string path = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "images",
                        newImage);

                    try
                    {
                        if (File.Exists(path))
                        {
                            File.Delete(path);
                        }
                    }
                    catch (IOException)
                    {
                    }
                }

                Core.Context = new BicyclesDBEntities();
                product = null;

                messageHelper.ShowError(
                    "Не удалось сохранить товар:\n" +
                    ex.GetBaseException().Message);

                return;
            }

            // Удаляем старую фотографию после сохранения
            if (newImage != null &&
                !string.IsNullOrWhiteSpace(oldImage) &&
                !string.Equals(
                    Path.GetFileName(oldImage),
                    "picture.png",
                    StringComparison.OrdinalIgnoreCase))
            {
                bool usedByOtherProducts = Core.Context.Products
                    .Any(p => p.Image == oldImage);

                if (!usedByOtherProducts)
                {
                    string oldPath = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "images",
                        Path.GetFileName(oldImage));

                    try
                    {
                        if (File.Exists(oldPath))
                        {
                            File.Delete(oldPath);
                        }
                    }
                    catch (IOException)
                    {
                        messageHelper.ShowWarning(
                            "Товар сохранён, но старое фото " +
                            "удалить не удалось.");
                    }
                    catch (UnauthorizedAccessException)
                    {
                        messageHelper.ShowWarning(
                            "Товар сохранён, но нет прав " +
                            "на удаление старого фото.");
                    }
                }
            }

            messageHelper.ShowInfo(
                "Товар успешно сохранён.");

            GoBack();
        }

        private void CancelButton_Click(
            object sender, RoutedEventArgs e)
        {
            GoBack();
        }

        private void GoBack()
        {
            if (NavigationService == null)
            {
                return;
            }

            if (NavigationService.CanGoBack)
            {
                NavigationService.GoBack();
            }
            else
            {
                NavigationService.Navigate(new ProductsPage());
            }
        }
    }
}
