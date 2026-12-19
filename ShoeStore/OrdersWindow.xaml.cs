using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using ShoeStore.Data;
using ShoeStore.Models;

namespace ShoeStore
{
    public partial class OrdersWindow : Window
    {
        private readonly UserSession _user;

        public OrdersWindow(UserSession user)
        {
            InitializeComponent();
            _user = user;
            if (!_user.IsAdmin) AdminButtons.Visibility = Visibility.Collapsed;
            LoadOrders();
        }

        private void LoadOrders()
        {
            var rows = (from o in Core.Context.Orders
                        join u in Core.Context.Users on o.CustomerId equals u.UserId
                        join st in Core.Context.OrderStatuses on o.StatusId equals st.StatusId
                        join pp in Core.Context.PickupPoints on o.PickupPointId equals pp.PickupPointId
                        select new { Order = o, Customer = u.FullName, Status = st.Name, Pickup = pp.Address }).ToList();
            var orderItems = Core.Context.OrderItems.ToList();
            var products = Core.Context.Products.ToList();
            List<OrderRow> result = new List<OrderRow>();
            foreach (var item in rows)
            {
                var items = orderItems.Where(x => x.OrderId == item.Order.OrderId).ToList();
                string articles = string.Join(", ", items.Select(x =>
                {
                    var product = products.FirstOrDefault(p => p.ProductId == x.ProductId);
                    return (product == null ? "?" : product.Article) + " × " + x.Quantity;
                }));
                result.Add(new OrderRow
                {
                    OrderId = item.Order.OrderId,
                    Articles = articles,
                    Customer = item.Customer,
                    Status = item.Status,
                    PickupAddress = item.Pickup,
                    OrderDate = item.Order.OrderDate.HasValue ? item.Order.OrderDate.Value.ToString("dd.MM.yyyy") : "",
                    IssueDate = item.Order.IssueDate.HasValue ? item.Order.IssueDate.Value.ToString("dd.MM.yyyy") : "",
                    PickupCode = item.Order.PickupCode.HasValue ? item.Order.PickupCode.Value.ToString() : ""
                });
            }
            OrdersList.ItemsSource = result;
        }

        private OrderRow SelectedOrder { get { return OrdersList.SelectedItem as OrderRow; } }

        private void OrdersList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_user.IsAdmin && SelectedOrder != null)
            {
                EditSelectedOrder();
            }
        }

        private void EditSelectedOrder()
        {
            if (SelectedOrder == null)
            {
                MessageBox.Show("Выберите заказ.");
                return;
            }

            OrderEditWindow window = new OrderEditWindow(SelectedOrder.OrderId) { Owner = this };
            if (window.ShowDialog() == true) LoadOrders();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (!_user.IsAdmin) return;
            OrderEditWindow window = new OrderEditWindow(null) { Owner = this };
            if (window.ShowDialog() == true) LoadOrders();
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (!_user.IsAdmin) return;
            EditSelectedOrder();
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (!_user.IsAdmin) return;
            if (SelectedOrder == null) { MessageBox.Show("Выберите заказ."); return; }
            if (MessageBox.Show("Удалить заказ №" + SelectedOrder.OrderId + "?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            int id = SelectedOrder.OrderId;
            var items = Core.Context.OrderItems.Where(x => x.OrderId == id).ToList();
            Core.Context.OrderItems.RemoveRange(items);
            var order = Core.Context.Orders.FirstOrDefault(x => x.OrderId == id);
            if (order != null) Core.Context.Orders.Remove(order);
            Core.Context.SaveChanges();
            LoadOrders();
        }
    }
}
