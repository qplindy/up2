using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace уп2.Pages
{
    public partial class CatalogPage : Page
    {
        private List<уп2.Products> _allProducts;

        public CatalogPage()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            _allProducts = уп2.Core.Context.Products.ToList();
            cmbSupplier.ItemsSource = уп2.Core.Context.Suppliers.ToList();
            ApplyFilters();

            if (уп2.Core.CurrentUser != null)
            {
                txtUserInfo.Text = уп2.Core.CurrentUser.FIO;
                FilterPanel.Visibility = Visibility.Visible;

                if (уп2.Core.IsAdmin())
                {
                    btnOrder.Visibility = Visibility.Visible;
                    TovarPanel.Visibility = Visibility.Visible;
                }
                else if (уп2.Core.CurrentUser.IDRoles == 2)
                {
                    btnOrder.Visibility = Visibility.Visible;
                }
            }
            else
            {
                txtUserInfo.Text = "Гость";
            }
        }

        private void ApplyFilters()
        {
            if (_allProducts == null) return;
            var filtered = _allProducts.AsEnumerable();

            string searchText = txtSource.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(searchText))
            {
                filtered = filtered.Where(p =>
                    (p.Name != null && p.Name.ToLower().Contains(searchText)) ||
                    (p.Description != null && p.Description.ToLower().Contains(searchText)) ||
                    (p.Artikul != null && p.Artikul.ToLower().Contains(searchText))
                );
            }

            if (cmbSupplier.SelectedItem is уп2.Suppliers selectedSupplier)
            {
                filtered = filtered.Where(p => p.IDSuppliers == selectedSupplier.ID);
            }

            switch (cmbPrice.SelectedIndex)
            {
                case 0: filtered = filtered.OrderBy(p => p.Price); break;
                case 1: filtered = filtered.OrderByDescending(p => p.Price); break;
                case 2: filtered = filtered.OrderBy(p => p.Quantity); break;
                case 3: filtered = filtered.OrderByDescending(p => p.Quantity); break;
            }

            lstTovar.ItemsSource = filtered.ToList();
        }

        private void txtSource_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();
        private void cmbPrice_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();
        private void cmbSupplier_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            уп2.Core.CurrentUser = null;
            NavigationService.Navigate(new LoginPage());
        }

        private void BtnOrders_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new OrdersPage());
        }

        private void lstTovar_SelectionChanged(object sender, MouseButtonEventArgs e)
        {
            if (уп2.Core.IsAdmin() && lstTovar.SelectedItem is уп2.Products product)
            {
                var window = new уп2.Window.CrudProduct(product.IDProduct);
                window.ShowDialog();
                LoadData();
            }
        }

        private void ButtonAddProduct_Click(object sender, RoutedEventArgs e)
        {
            var window = new уп2.Window.CrudProduct(null);
            window.ShowDialog();
            LoadData();
        }

        private void ButtonDeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (lstTovar.SelectedItem is уп2.Products product)
            {
                if (MessageBox.Show("Удалить товар?", "Вопрос", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    уп2.Core.Context.Products.Remove(product);
                    уп2.Core.Context.SaveChanges();
                    LoadData();
                }
            }
        }
    }
}