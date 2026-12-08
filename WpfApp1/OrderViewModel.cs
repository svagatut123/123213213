using System.Linq;

namespace WpfApp1
{
    public class OrderViewModel
    {
        public Orders_ Entity { get; }

        public OrderViewModel(Orders_ order)
        {
            Entity = order;
        }

        public double OrderId => Entity.order_id;

        public string Articles
        {
            get
            {
                var items = Core.Context.Order_Items_
                    .Where(oi => oi.order_id == Entity.order_id)
                    .Select(oi => oi.article)
                    .ToList();
                return items.Any() ? string.Join(", ", items) : "Без товаров";
            }
        }

        public string StatusName => Entity.Order_Statuses_?.status_name ?? "Не указан";
        public string PickupAddress => Entity.Pickup_Points_?.address ?? "Адрес не указан";
        public string OrderDate => Entity.order_date ?? "";
        public string DeliveryDate => Entity.delivery_date ?? "";
    }
}
