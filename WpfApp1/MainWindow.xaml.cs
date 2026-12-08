using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfApp1;


namespace WpfApp1
{
    public partial class MainWindow : Window
    {
        private readonly Users_ _currentUser;
        private readonly string _roleName;
        private List<ProductViewModel> _allProducts = new List<ProductViewModel>();
        private ProductEditWindow _activeEditWindow = null;

        public MainWindow(Users_ user)
        {
            InitializeComponent();
            _currentUser = user;
            _roleName = user?.Roles_?.role_name ?? "Гость";

            SetupRoleInterface();
            LoadSuppliers();
            RefreshProductsList();
        }

        private void BtnOrders_Click(object sender, RoutedEventArgs e)
        {
            OrdersWindow ordersWindow = new OrdersWindow(_currentUser);
            ordersWindow.Show();
            this.Close();
        }


        private void SetupRoleInterface()
        {
            string fio = _currentUser != null ? _currentUser.full_name : "Гость";
            TxtUserFio.Text = fio;
            this.Title = $"Магазин обуви — Список товаров ({_roleName})";
            TxtPageTitle.Text = $"Список товаров ({_roleName})";

            if (_roleName == "Менеджер" || _roleName == "Администратор")
            {
                PanelFilters.Visibility = Visibility.Visible;
                BtnOrders.Visibility = Visibility.Visible;
            }


            if (_roleName == "Администратор")
            {
                PanelAdminActions.Visibility = Visibility.Visible;
            }

        }

        private void LoadSuppliers()
        {
            var suppliers = new List<string> { "Все поставщики" };
            suppliers.AddRange(Core.Context.Suppliers_.Select(s => s.supplier_name).ToList());
            CmbSupplierFilter.ItemsSource = suppliers;
            CmbSupplierFilter.SelectedIndex = 0;
        }

        public void RefreshProductsList()
        {
            try
            {
                var dbProducts = Core.Context.Products_.ToList();
                _allProducts = dbProducts.Select(p => new ProductViewModel(p)).ToList();
                ApplyFiltersAndSort();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товаров из базы данных:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterControls_Changed(object sender, EventArgs e)
        {
            ApplyFiltersAndSort();
        }

        private void ApplyFiltersAndSort()
        {
            if (_allProducts == null || ListProducts == null)
                return;

            IEnumerable<ProductViewModel> query = _allProducts;

            if (CmbSupplierFilter.SelectedItem is string selectedSupplier &&
                selectedSupplier != "Все поставщики")
            {
                query = query.Where(p => p.SupplierName == selectedSupplier);
            }

            string searchText = TxtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(searchText))
            {
                string[] searchTerms = searchText.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                query = query.Where(p =>
                {
                    string combinedText = $"{p.Article} {p.CategoryName} {p.ProductTypeName} " +
                                          $"{p.Description} {p.ManufacturerName} {p.SupplierName} {p.UnitName}".ToLower();
                    return searchTerms.All(term => combinedText.Contains(term));
                });
            }

            // 3. Сортировка по количеству на складе с сохранением выбора
            if (CmbSortStock.SelectedIndex == 1)
            {
                query = query.OrderBy(p => p.StockQuantity);
            }
            else if (CmbSortStock.SelectedIndex == 2)
            {
                query = query.OrderByDescending(p => p.StockQuantity);
            }

            ListProducts.ItemsSource = query.ToList();
        }

        private void BtnAddProduct_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        private void ListProducts_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_roleName != "Администратор")
                return;

            if (ListProducts.SelectedItem is ProductViewModel selectedVm)
            {
                OpenEditWindow(selectedVm.Entity);
            }
        }

        // Гарантия открытия только одного окна редактирования/добавления
        private void OpenEditWindow(Products_ productToEdit)
        {
            if (_activeEditWindow != null)
            {
                MessageBox.Show("Окно добавления или редактирования товара уже открыто.\nЗавершите работу с текущим окном перед открытием нового.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                _activeEditWindow.Activate();
                return;
            }

            _activeEditWindow = new ProductEditWindow(productToEdit, this);
            _activeEditWindow.Closed += (s, args) => _activeEditWindow = null;
            _activeEditWindow.Show();
        }

        private void BtnDeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (!(ListProducts.SelectedItem is ProductViewModel selectedVm))
            {
                MessageBox.Show("Выберите товар из списка для удаления.",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            bool isInOrders = Core.Context.Order_Items_.Any(oi => oi.article == selectedVm.Article);
            if (isInOrders)
            {
                MessageBox.Show($"Товар с артикулом «{selectedVm.Article}» нельзя удалить, так как он присутствует в оформленных заказах.",
                    "Запрещенное действие", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var confirm = MessageBox.Show(
                $"Вы действительно хотите безвозвратно удалить товар «{selectedVm.ProductTypeName}» (артикул {selectedVm.Article})?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes)
                return;

            try
            {
                var stockRecords = Core.Context.Product_Stock_.Where(s => s.article == selectedVm.Article).ToList();
                Core.Context.Product_Stock_.RemoveRange(stockRecords);

                if (!string.IsNullOrWhiteSpace(selectedVm.Entity.photo))
                {
                    string photoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", selectedVm.Entity.photo);
                    if (File.Exists(photoPath))
                    {
                        File.Delete(photoPath);
                    }
                }

                Core.Context.Products_.Remove(selectedVm.Entity);
                Core.Context.SaveChanges();

                RefreshProductsList();
                MessageBox.Show("Товар успешно удален.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении товара:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            if (_activeEditWindow != null)
            {
                _activeEditWindow.Close();
            }
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }
    }
}
