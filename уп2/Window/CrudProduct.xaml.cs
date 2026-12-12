using System.Linq;
using System.Windows;
using System.Xml.Linq;

namespace уп2.Window
{
    public partial class CrudProduct : System.Windows.Window
    {
        private уп2.Products _currentProduct;

        public CrudProduct(int? id)
        {
            InitializeComponent();

            if (id.HasValue)
            {
                // Редактирование
                _currentProduct = уп2.Core.Context.Products.FirstOrDefault(p => p.IDProduct == id.Value);
                if (_currentProduct != null)
                {
                    txtID.Text = _currentProduct.IDProduct.ToString();
                    txtName.Text = _currentProduct.Name;
                    txtPrice.Text = _currentProduct.Price.ToString();
                }
            }
            else
            {
                // Добавление
                _currentProduct = new уп2.Products();
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _currentProduct.Name = txtName.Text;
                _currentProduct.Price = double.Parse(txtPrice.Text);

                if (_currentProduct.IDProduct == 0)
                {
                    уп2.Core.Context.Products.Add(_currentProduct);
                }

                уп2.Core.Context.SaveChanges();
                this.Close();
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}