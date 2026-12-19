using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using ShoeStore.Data;
using ShoeStore.Models;

namespace ShoeStore
{
    public partial class OrderEditWindow : Window
    {
        private readonly int? _orderId;
        private int _pickupCode;
        private static readonly Random CodeRandom = new Random();
        private static readonly object CodeLock = new object();

        public OrderEditWindow(int? orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            LoadLookups();
            LoadOrder();
        }

        private void LoadLookups()
        {
            CustomerBox.ItemsSource = Core.Context.Users.OrderBy(x => x.FullName).ToList()
                .Select(x => new LookupItem { Id = x.UserId, Name = x.FullName }).ToList();
            StatusBox.ItemsSource = Core.Context.OrderStatuses.OrderBy(x => x.StatusId)
                .Select(x => new LookupItem { Id = x.StatusId, Name = x.Name }).ToList();
            PickupBox.ItemsSource = Core.Context.PickupPoints.OrderBy(x => x.PickupPointId)
                .Select(x => new LookupItem { Id = x.PickupPointId, Name = x.Address }).ToList();
        }

        private void LoadOrder()
        {
            OrderDatePicker.SelectedDate = DateTime.Today;
            if (!_orderId.HasValue)
            {
                Title = "Добавление заказа";
                _pickupCode = GeneratePickupCode();
                PickupCodeBox.Text = _pickupCode.ToString();
                return;
            }
            var order = Core.Context.Orders.FirstOrDefault(x => x.OrderId == _orderId.Value);
            if (order == null) { MessageBox.Show("Заказ не найден."); Close(); return; }
            Title = "Редактирование заказа №" + order.OrderId;
            CustomerBox.SelectedValue = order.CustomerId;
            StatusBox.SelectedValue = order.StatusId;
            PickupBox.SelectedValue = order.PickupPointId;
            OrderDatePicker.SelectedDate = order.OrderDate;
            IssueDatePicker.SelectedDate = order.IssueDate;
            _pickupCode = order.PickupCode.HasValue ? order.PickupCode.Value : GeneratePickupCode();
            PickupCodeBox.Text = _pickupCode.ToString();
            var items = (from oi in Core.Context.OrderItems
                         join p in Core.Context.Products on oi.ProductId equals p.ProductId
                         where oi.OrderId == order.OrderId
                         select new { p.Article, oi.Quantity }).ToList();
            ItemsBox.Text = string.Join(", ", items.Select(x => x.Article + ":" + x.Quantity));
        }

        private static int GeneratePickupCode()
        {
            int code;
            do
            {
                lock (CodeLock)
                {
                    code = CodeRandom.Next(100000, 1000000);
                }
            }
            while (Core.Context.Orders.Any(x => x.PickupCode == code));
            return code;
        }

        private static List<KeyValuePair<string, int>> ParseItems(string value)
        {
            List<KeyValuePair<string, int>> result = new List<KeyValuePair<string, int>>();
            foreach (string token in (value ?? "").Replace(';', ',').Split(','))
            {
                if (string.IsNullOrWhiteSpace(token)) continue;
                string[] parts = token.Trim().Split(':');
                int quantity;
                if (parts.Length != 2 || !int.TryParse(parts[1].Trim(), out quantity) || quantity <= 0 || string.IsNullOrWhiteSpace(parts[0]))
                    throw new Exception("Укажите артикулы в формате АРТИКУЛ:количество, например A112T4:2.");
                string article = parts[0].Trim();
                if (result.Any(x => x.Key.Equals(article, StringComparison.OrdinalIgnoreCase)))
                    throw new Exception("Артикул " + article + " указан дважды.");
                result.Add(new KeyValuePair<string, int>(article, quantity));
            }
            if (result.Count == 0) throw new Exception("Укажите хотя бы один товар в заказе.");
            return result;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (CustomerBox.SelectedValue == null || StatusBox.SelectedValue == null || PickupBox.SelectedValue == null)
            { MessageBox.Show("Выберите клиента, статус и пункт выдачи."); return; }

            DateTime? orderDate = OrderDatePicker.SelectedDate;
            DateTime? issueDate = IssueDatePicker.SelectedDate;
            List<KeyValuePair<string, int>> pairs;
            try
            {
                if (!orderDate.HasValue) throw new Exception("Выберите дату заказа.");
                pairs = ParseItems(ItemsBox.Text);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Проверьте данные"); return; }

            try
            {
                var productRows = new List<Tuple<Products, int>>();
                foreach (var pair in pairs)
                {
                    var product = Core.Context.Products.FirstOrDefault(x => x.Article == pair.Key);
                    if (product == null) throw new Exception("Товар с артикулом " + pair.Key + " не найден.");
                    productRows.Add(Tuple.Create(product, pair.Value));
                }

                Orders order;
                if (_orderId.HasValue) order = Core.Context.Orders.First(x => x.OrderId == _orderId.Value);
                else
                {
                    order = new Orders();
                    Core.Context.Orders.Add(order);
                }
                order.CustomerId = (int)CustomerBox.SelectedValue;
                order.StatusId = (int)StatusBox.SelectedValue;
                order.PickupPointId = (int)PickupBox.SelectedValue;
                order.OrderDate = orderDate;
                order.IssueDate = issueDate;
                order.PickupCode = _pickupCode;
                Core.Context.SaveChanges();

                var oldItems = Core.Context.OrderItems.Where(x => x.OrderId == order.OrderId).ToList();
                Core.Context.OrderItems.RemoveRange(oldItems);
                foreach (var row in productRows)
                {
                    Core.Context.OrderItems.Add(new OrderItems
                    {
                        OrderId = order.OrderId,
                        ProductId = row.Item1.ProductId,
                        Quantity = row.Item2,
                        UnitPrice = row.Item1.Price
                    });
                }
                Core.Context.SaveChanges();
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить заказ. Проверьте данные.\n" + ex.Message,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; }
    }
}
