using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace WpfApp1
{
    public partial class OrdersWindow : Window
    {
        private readonly Users_ _currentUser;
        private readonly string _roleName;
        private OrderEditWindow _activeOrderEditWindow = null;

        public OrdersWindow(Users_ user)
        {
            InitializeComponent();
            _currentUser = user;
            _roleName = user?.Roles_?.role_name ?? "Гость";

            TxtUserFio.Text = _currentUser?.full_name ?? "Гость";
            this.Title = $"Магазин обуви — Список заказов ({_roleName})";
            TxtPageTitle.Text = $"Список заказов ({_roleName})";

            
            if (_roleName == "Администратор")
            {
                PanelAdminOrders.Visibility = Visibility.Visible;
            }

            RefreshOrdersList();
        }

        public void RefreshOrdersList()
        {
            try
            {
                var orders = Core.Context.Orders_.ToList();
                ListOrders.ItemsSource = orders.Select(o => new OrderViewModel(o)).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки списка заказов:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAddOrder_Click(object sender, RoutedEventArgs e)
        {
            OpenOrderEditWindow(null);
        }

        private void ListOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_roleName != "Администратор")
                return;

            if (ListOrders.SelectedItem is OrderViewModel selectedOrder)
            {
                OpenOrderEditWindow(selectedOrder.Entity);
            }
        }

        private void OpenOrderEditWindow(Orders_ orderToEdit)
        {
            if (_activeOrderEditWindow != null)
            {
                MessageBox.Show("Окно редактирования или добавления заказа уже открыто.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                _activeOrderEditWindow.Activate();
                return;
            }

            _activeOrderEditWindow = new OrderEditWindow(orderToEdit, _currentUser, this);
            _activeOrderEditWindow.Closed += (s, args) => _activeOrderEditWindow = null;
            _activeOrderEditWindow.Show();
        }

        private void BtnDeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!(ListOrders.SelectedItem is OrderViewModel selectedOrder))
            {
                MessageBox.Show("Выберите заказ из списка для удаления.",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Вы действительно хотите удалить заказ №{selectedOrder.OrderId} (артикулы: {selectedOrder.Articles})?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes)
                return;

            try
            {
                var orderItems = Core.Context.Order_Items_
                    .Where(oi => oi.order_id == selectedOrder.OrderId)
                    .ToList();
                Core.Context.Order_Items_.RemoveRange(orderItems);

                Core.Context.Orders_.Remove(selectedOrder.Entity);
                Core.Context.SaveChanges();

                RefreshOrdersList();
                MessageBox.Show("Заказ успешно удален.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении заказа:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (_activeOrderEditWindow != null)
                _activeOrderEditWindow.Close();

            MainWindow mainWindow = new MainWindow(_currentUser);
            mainWindow.Show();
            this.Close();
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            if (_activeOrderEditWindow != null)
                _activeOrderEditWindow.Close();

            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }
    }
}
