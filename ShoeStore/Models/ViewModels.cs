using System.Windows.Media.Imaging;

namespace ShoeStore.Models
{
    public class ProductRow
    {
        public int ProductId { get; set; }
        public string Article { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Manufacturer { get; set; }
        public string Supplier { get; set; }
        public decimal Price { get; set; }
        public decimal FinalPrice { get; set; }
        public decimal Discount { get; set; }
        public string SizeRange { get; set; }
        public string Sizes { get; set; }
        public int Stock { get; set; }
        public string Description { get; set; }
        public string Unit { get; set; }
        public string ImagePath { get; set; }
        public BitmapImage Picture { get; set; }
        public bool IsHighDiscount { get { return Discount > 15m; } }
        public bool HasDiscount { get { return Discount > 0m; } }
        public bool IsOutOfStock { get { return Stock <= 0; } }
    }

    public class OrderRow
    {
        public int OrderId { get; set; }
        public string Articles { get; set; }
        public string Customer { get; set; }
        public string Status { get; set; }
        public string PickupAddress { get; set; }
        public string OrderDate { get; set; }
        public string IssueDate { get; set; }
        public string PickupCode { get; set; }
    }

    public class LookupItem
    {
        public int Id { get; set; }
        public string Name { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}
