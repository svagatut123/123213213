using System;
using System.Linq;
using System.Windows;

namespace WpfApp1
{
    public partial class OrderEditWindow : Window
    {
        private readonly Orders_ _editingOrder;
        private readonly Users_ _currentUser;
        private readonly OrdersWindow _parentWindow;

        public OrderEditWindow(Orders_ order, Users_ currentUser, OrdersWindow parentWindow)
        {
            InitializeComponent();
            _editingOrder = order;
            _currentUser = currentUser;
            _parentWindow = parentWindow;

            CmbArticle.ItemsSource = Core.Context.Products_.ToList();
            CmbStatus.ItemsSource = Core.Context.Order_Statuses_.ToList();
            CmbPickupPoint.ItemsSource = Core.Context.Pickup_Points_.ToList();

            if (_editingOrder == null)
            {
                TxtHeader.Text = "Добавление зfаказа";
                DpOrderDate.SelectedDate = DateTime.Today;
                DpDeliveryDate.SelectedDate = DateTime.Today.AddDays(3);
            }
            else
            {
                TxtHeader.Text = "Редактирование заказа";

                var item = Core.Context.Order_Items_.FirstOrDefault(i => i.order_id == _editingOrder.order_id);
                if (item != null)
                    CmbArticle.SelectedValue = item.article;

                CmbStatus.SelectedValue = _editingOrder.status_id;
                CmbPickupPoint.SelectedValue = _editingOrder.pickup_point_id;

                if (DateTime.TryParse(_editingOrder.order_date, out DateTime d1))
                    DpOrderDate.SelectedDate = d1;

                if (DateTime.TryParse(_editingOrder.delivery_date, out DateTime d2))
                    DpDeliveryDate.SelectedDate = d2;
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (CmbArticle.SelectedValue == null || CmbStatus.SelectedValue == null ||
                CmbPickupPoint.SelectedValue == null || DpOrderDate.SelectedDate == null ||
                DpDeliveryDate.SelectedDate == null)
            {
                MessageBox.Show("Заполните все поля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                bool isNew = (_editingOrder == null);
                Orders_ order = isNew ? new Orders_() : _editingOrder;

                if (isNew)
                {
                    order.order_id = Core.Context.Orders_.Any() ? Core.Context.Orders_.Max(o => o.order_id) + 1 : 1;
                    order.pickup_code = 900 + order.order_id;
                    order.user_id = _currentUser?.user_id;
                }

                order.status_id = (double)CmbStatus.SelectedValue;
                order.pickup_point_id = (double)CmbPickupPoint.SelectedValue;
                order.order_date = DpOrderDate.SelectedDate.Value.ToString("yyyy-MM-dd");
                order.delivery_date = DpDeliveryDate.SelectedDate.Value.ToString("yyyy-MM-dd");

                string article = CmbArticle.SelectedValue.ToString();

                if (isNew)
                {
                    Core.Context.Orders_.Add(order);
                    double nextItemId = Core.Context.Order_Items_.Any() ? Core.Context.Order_Items_.Max(i => i.order_item_id) + 1 : 1;
                    Core.Context.Order_Items_.Add(new Order_Items_
                    {
                        order_item_id = nextItemId,
                        order_id = order.order_id,
                        article = article,
                        quantity = 1
                    });
                }
                else
                {
                    var item = Core.Context.Order_Items_.FirstOrDefault(i => i.order_id == order.order_id);
                    if (item != null)
                        item.article = article;
                }

                Core.Context.SaveChanges();
                _parentWindow.RefreshOrdersList();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
