using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Media.Imaging;

namespace уп2
{
    /// <summary>
    /// Частичный класс для расширения свойств товара (СтройМатериалы).
    /// </summary>
    public partial class Products
    {
        /// <summary>
        /// Загружает изображение с диска или из ресурсов проекта в формате BitmapImage.
        /// </summary>
        public BitmapImage CoverPath
        {
            get
            {
                var fileName = string.IsNullOrWhiteSpace(Image) ? "picture.png" : Image;

                string physicalPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", fileName);

                try
                {
                    if (File.Exists(physicalPath))
                    {
                        BitmapImage bitmapImage = new BitmapImage();
                        using (var stream = new FileStream(physicalPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            bitmapImage.BeginInit();
                            bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                            bitmapImage.StreamSource = stream;
                            bitmapImage.EndInit();
                        }
                        bitmapImage.Freeze();
                        return bitmapImage;
                    }
                    else
                    {
                        BitmapImage bitmapImage = new BitmapImage();
                        bitmapImage.BeginInit();
                        bitmapImage.UriSource = new Uri($"pack://application:,,,/Images/{fileName}");
                        bitmapImage.EndInit();
                        bitmapImage.Freeze();
                        return bitmapImage;
                    }
                }
                catch
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// Вычисляет итоговую цену товара с учетом скидки.
        /// </summary>
        public double FinalPrice
        {
            get
            {
                if (Discount > 0)
                {
                    return Math.Round(Price - (Price * Discount / 100.0), 2);
                }
                return Price;
            }
        }
    }
}