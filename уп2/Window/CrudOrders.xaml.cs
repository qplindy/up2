using System.Windows;

namespace уп2.Window
{
    public partial class CrudOrders : System.Windows.Window
    {
        public CrudOrders(int? id)
        {
            InitializeComponent();
            // Логика загрузки заказа (по аналогии с CrudProduct)
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Логика сохранения
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}