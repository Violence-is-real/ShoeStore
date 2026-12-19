using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using ShoeStore.Data;
using ShoeStore.Models;

namespace ShoeStore
{
    public partial class MainWindow : Window
    {
        private UserSession _user;
        private ProductEditWindow _productWindow;

        public MainWindow(UserSession user)
        {
            InitializeComponent();
            _user = user;
            ShowUserInterface();
            LoadProducts();
        }

        private void ShowUserInterface()
        {
            CurrentUserText.Text = _user.FullName + " | " + _user.RoleName;
            ManagerPanel.Visibility = _user.IsManager ? Visibility.Visible : Visibility.Collapsed;
            AdminPanel.Visibility = _user.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = _user.IsManager ? Visibility.Visible : Visibility.Collapsed;
            if (_user.IsManager)
            {
                ManagerPanel.Visibility = Visibility.Visible;
                OrdersButton.Visibility = Visibility.Visible;
                SupplierBox.ItemsSource = new[] { "Все поставщики" }.Concat(
                    Core.Context.Suppliers.Select(x => x.Name).OrderBy(x => x).ToList()).ToList();
                SupplierBox.SelectedIndex = 0;
            }
            if (_user.IsAdmin) AdminPanel.Visibility = Visibility.Visible;
        }

        private void LoadProducts()
        {
            var data = (from p in Core.Context.Products
                        join c in Core.Context.Categories on p.CategoryId equals c.CategoryId
                        join m in Core.Context.Manufacturers on p.ManufacturerId equals m.ManufacturerId
                        join s in Core.Context.Suppliers on p.SupplierId equals s.SupplierId
                        select new
                        {
                            p.ProductId, p.Article, p.Name, p.Unit, p.Price, p.Discount,
                            p.SizeRange, p.Description, p.ImagePath,
                            Category = c.Name, Manufacturer = m.Name, Supplier = s.Name
                        }).ToList();

            var sizes = Core.Context.ProductSizes.ToList();
            var result = new List<ProductRow>();
            foreach (var p in data)
            {
                var productSizes = sizes.Where(x => x.ProductId == p.ProductId).OrderBy(x => x.SizeValue).ToList();
                int stock = productSizes.Sum(x => x.Quantity);
                result.Add(new ProductRow
                {
                    ProductId = p.ProductId,
                    Article = p.Article,
                    Name = p.Name,
                    Unit = p.Unit,
                    Price = p.Price,
                    Discount = p.Discount,
                    FinalPrice = p.Price * (100m - p.Discount) / 100m,
                    SizeRange = p.SizeRange,
                    Sizes = string.Join(", ", productSizes.Select(x => x.SizeValue + " (" + x.Quantity + ")")),
                    Stock = stock,
                    Description = p.Description,
                    ImagePath = p.ImagePath,
                    Picture = LoadPicture(p.ImagePath),
                    Category = p.Category,
                    Manufacturer = p.Manufacturer,
                    Supplier = p.Supplier
                });
            }

            if (_user.IsManager)
            {
                string text = (SearchBox.Text ?? "").Trim();
                if (text.Length > 0)
                {
                    result = result.Where(x => Contains(x.Article, text) || Contains(x.Name, text) ||
                        Contains(x.Category, text) || Contains(x.Manufacturer, text) ||
                        Contains(x.Supplier, text) || Contains(x.Description, text) ||
                        Contains(x.Unit, text) || Contains(x.SizeRange, text) || Contains(x.Sizes, text) ||
                        Contains(x.ImagePath, text)).ToList();
                }
                string supplier = SupplierBox.SelectedItem as string;
                if (!string.IsNullOrEmpty(supplier) && supplier != "Все поставщики")
                    result = result.Where(x => x.Supplier == supplier).ToList();

                ComboBoxItem sortItem = SortBox.SelectedItem as ComboBoxItem;
                string sort = sortItem == null ? "Без сортировки" : sortItem.Content.ToString();
                if (sort == "Количество ↑") result = result.OrderBy(x => x.Stock).ThenBy(x => x.Article).ToList();
                else if (sort == "Количество ↓") result = result.OrderByDescending(x => x.Stock).ThenBy(x => x.Article).ToList();
            }
            else result = result.OrderBy(x => x.Article).ToList();

            ProductsList.ItemsSource = result;
            DetailsText.Text = "Выберите товар, чтобы увидеть подробную информацию.";
        }

        private static bool Contains(string source, string value)
        {
            return !string.IsNullOrEmpty(source) && source.IndexOf(value, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private static BitmapImage LoadPicture(string relativePath)
        {
            string path = string.IsNullOrWhiteSpace(relativePath) ? "Images/picture.png" : relativePath.Replace("images/", "Images/").Replace('/', Path.DirectorySeparatorChar);
            string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);
            if (!File.Exists(fullPath)) fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "picture.png");
            if (!File.Exists(fullPath)) return null;
            BitmapImage image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(fullPath, UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            return image;
        }

        private ProductRow SelectedProduct { get { return ProductsList.SelectedItem as ProductRow; } }

        private void Filter_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (IsLoaded && _user != null) LoadProducts();
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded && _user != null) LoadProducts();
        }

        private void ProductsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ProductRow p = SelectedProduct;
            if (p == null) return;
            DetailsText.Text = p.Name + " | Артикул: " + p.Article + " | " + p.Description +
                " | Размерный ряд: " + p.SizeRange + " | Остаток: " + p.Stock + " " + p.Unit;
        }

        private void AddProduct_Click(object sender, RoutedEventArgs e) { OpenProductForm(null); }
        private void EditProduct_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedProduct == null) { MessageBox.Show("Выберите товар."); return; }
            OpenProductForm(SelectedProduct.ProductId);
        }

        private void OpenProductForm(int? productId)
        {
            if (!_user.IsAdmin) return;
            if (_productWindow != null && _productWindow.IsVisible)
            {
                _productWindow.Activate();
                return;
            }
            _productWindow = new ProductEditWindow(productId);
            _productWindow.Owner = this;
            if (_productWindow.ShowDialog() == true) LoadProducts();
            _productWindow = null;
        }

        private void DeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            ProductRow selected = SelectedProduct;
            if (!_user.IsAdmin || selected == null) { MessageBox.Show("Выберите товар."); return; }
            if (Core.Context.OrderItems.Any(x => x.ProductId == selected.ProductId))
            {
                MessageBox.Show("Нельзя удалить товар, который входит хотя бы в один заказ.", "Удаление запрещено");
                return;
            }
            if (MessageBox.Show("Удалить товар " + selected.Article + "?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            var sizes = Core.Context.ProductSizes.Where(x => x.ProductId == selected.ProductId).ToList();
            Core.Context.ProductSizes.RemoveRange(sizes);
            var product = Core.Context.Products.FirstOrDefault(x => x.ProductId == selected.ProductId);
            if (product != null) Core.Context.Products.Remove(product);
            Core.Context.SaveChanges();
            LoadProducts();
        }

        private void Orders_Click(object sender, RoutedEventArgs e)
        {
            if (!_user.IsManager) return;
            OrdersWindow window = new OrdersWindow(_user) { Owner = this };
            window.ShowDialog();
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow login = new LoginWindow();
            Application.Current.MainWindow = login;
            login.Show();
            Close();
        }
    }
}
