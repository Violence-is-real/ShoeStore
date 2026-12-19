using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using ShoeStore.Data;
using ShoeStore.Models;

namespace ShoeStore
{
    public partial class ProductEditWindow : Window
    {
        private readonly int? _productId;
        private string _selectedImage;

        public ProductEditWindow(int? productId)
        {
            InitializeComponent();
            _productId = productId;
            LoadLookups();
            LoadProduct();
        }

        private void LoadLookups()
        {
            SupplierBox.ItemsSource = Core.Context.Suppliers.OrderBy(x => x.Name)
                .Select(x => new LookupItem { Id = x.SupplierId, Name = x.Name }).ToList();
            ManufacturerBox.ItemsSource = Core.Context.Manufacturers.OrderBy(x => x.Name)
                .Select(x => new LookupItem { Id = x.ManufacturerId, Name = x.Name }).ToList();
            CategoryBox.ItemsSource = Core.Context.Categories.OrderBy(x => x.Name)
                .Select(x => new LookupItem { Id = x.CategoryId, Name = x.Name }).ToList();
        }

        private void LoadProduct()
        {
            UnitBox.Text = "шт.";
            DiscountBox.Text = "0";
            if (!_productId.HasValue)
            {
                Title = "Добавление товара";
                return;
            }

            var product = Core.Context.Products.FirstOrDefault(x => x.ProductId == _productId.Value);
            if (product == null) { MessageBox.Show("Товар не найден."); Close(); return; }
            Title = "Редактирование товара";
            ArticleBox.Text = product.Article;
            ArticleBox.IsReadOnly = true;
            NameBox.Text = product.Name;
            UnitBox.Text = product.Unit;
            PriceBox.Text = product.Price.ToString(CultureInfo.InvariantCulture);
            DiscountBox.Text = product.Discount.ToString(CultureInfo.InvariantCulture);
            DescriptionBox.Text = product.Description;
            ImagePathBox.Text = product.ImagePath;
            SupplierBox.SelectedValue = product.SupplierId;
            ManufacturerBox.SelectedValue = product.ManufacturerId;
            CategoryBox.SelectedValue = product.CategoryId;
            var sizes = Core.Context.ProductSizes.Where(x => x.ProductId == product.ProductId).OrderBy(x => x.SizeValue).ToList();
            SizesBox.Text = string.Join(", ", sizes.Select(x => x.SizeValue + ":" + x.Quantity));
        }

        private void ChooseImage_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Файлы изображений|*.png;*.jpg;*.jpeg;*.bmp|Все файлы|*.*";
            if (dialog.ShowDialog() == true)
            {
                _selectedImage = dialog.FileName;
                ImagePathBox.Text = Path.GetFileName(_selectedImage);
            }
        }

        private static bool TryDecimal(string value, out decimal result)
        {
            value = (value ?? "").Trim().Replace(',', '.');
            return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out result);
        }

        private static List<KeyValuePair<string, int>> ParseSizes(string value)
        {
            List<KeyValuePair<string, int>> result = new List<KeyValuePair<string, int>>();
            foreach (string token in (value ?? "").Replace(';', ',').Split(','))
            {
                if (string.IsNullOrWhiteSpace(token)) continue;
                string[] parts = token.Trim().Split(':');
                string size = parts[0].Trim();
                int quantity = 0;
                if (parts.Length > 1 && !int.TryParse(parts[1].Trim(), out quantity))
                    throw new Exception("Остаток размера должен быть целым числом.");
                if (parts.Length > 2 || size.Length == 0 || quantity < 0)
                    throw new Exception("Проверьте размер и остаток.");
                if (result.Any(x => x.Key == size)) throw new Exception("Размер " + size + " указан дважды.");
                result.Add(new KeyValuePair<string, int>(size, quantity));
            }
            if (result.Count == 0) throw new Exception("Укажите хотя бы один размер, например: 37:2, 38:4.");
            return result;
        }

        private static string GetSizeRange(List<KeyValuePair<string, int>> sizes)
        {
            List<decimal> numeric = new List<decimal>();
            foreach (var size in sizes)
            {
                decimal number;
                if (decimal.TryParse(size.Key.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out number))
                    numeric.Add(number);
            }
            if (numeric.Count == 0) return string.Join(", ", sizes.Select(x => x.Key));
            numeric = numeric.OrderBy(x => x).ToList();
            return numeric.First().ToString("0.##") + "-" + numeric.Last().ToString("0.##");
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            decimal price, discount;
            if (string.IsNullOrWhiteSpace(ArticleBox.Text) || string.IsNullOrWhiteSpace(NameBox.Text))
            { MessageBox.Show("Заполните артикул и наименование товара."); return; }
            if (!TryDecimal(PriceBox.Text, out price) || price < 0)
            { MessageBox.Show("Цена должна быть неотрицательным числом."); return; }
            if (!TryDecimal(DiscountBox.Text, out discount) || discount < 0 || discount > 100)
            { MessageBox.Show("Скидка должна быть от 0 до 100%."); return; }
            if (SupplierBox.SelectedValue == null || ManufacturerBox.SelectedValue == null || CategoryBox.SelectedValue == null)
            { MessageBox.Show("Выберите поставщика, производителя и категорию."); return; }

            List<KeyValuePair<string, int>> sizes;
            try { sizes = ParseSizes(SizesBox.Text); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Проверьте размеры"); return; }

            try
            {
                Products product;
                if (_productId.HasValue) product = Core.Context.Products.First(x => x.ProductId == _productId.Value);
                else
                {
                    if (Core.Context.Products.Any(x => x.Article == ArticleBox.Text.Trim()))
                    { MessageBox.Show("Товар с таким артикулом уже существует."); return; }
                    product = new Products();
                    product.Article = ArticleBox.Text.Trim();
                    Core.Context.Products.Add(product);
                }

                product.Name = NameBox.Text.Trim();
                product.Unit = string.IsNullOrWhiteSpace(UnitBox.Text) ? "шт." : UnitBox.Text.Trim();
                product.Price = price;
                product.Discount = discount;
                product.SupplierId = (int)SupplierBox.SelectedValue;
                product.ManufacturerId = (int)ManufacturerBox.SelectedValue;
                product.CategoryId = (int)CategoryBox.SelectedValue;
                product.Description = DescriptionBox.Text.Trim();
                product.SizeRange = GetSizeRange(sizes);
                if (!string.IsNullOrWhiteSpace(_selectedImage))
                {
                    string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                    Directory.CreateDirectory(folder);
                    string extension = Path.GetExtension(_selectedImage).ToLowerInvariant();
                    if (extension != ".png" && extension != ".jpg" && extension != ".jpeg" && extension != ".bmp")
                        throw new Exception("Выберите изображение PNG, JPG или BMP.");
                    string safeArticle = Regex.Replace(product.Article, @"[^A-Za-zА-Яа-я0-9_-]", "_");
                    string fileName = "product_" + safeArticle + extension;
                    string destination = Path.Combine(folder, fileName);
                    File.Copy(_selectedImage, destination, true);
                    product.ImagePath = "Images/" + fileName;
                }

                Core.Context.SaveChanges();
                var oldSizes = Core.Context.ProductSizes.Where(x => x.ProductId == product.ProductId).ToList();
                Core.Context.ProductSizes.RemoveRange(oldSizes);
                foreach (var size in sizes)
                {
                    Core.Context.ProductSizes.Add(new ProductSizes
                    {
                        ProductId = product.ProductId,
                        SizeValue = size.Key,
                        Quantity = size.Value
                    });
                }
                Core.Context.SaveChanges();
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить товар. Проверьте уникальность артикула и данные.\n" + ex.Message,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; }
    }
}
