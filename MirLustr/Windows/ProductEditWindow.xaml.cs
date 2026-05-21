using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MirLustr
{
    public partial class ProductEditWindow : Window
    {
        public Product Product { get; private set; }
        private bool isEditMode;
        private List<Brand> brands;

        public ProductEditWindow(Product product = null)
        {
            InitializeComponent();

            LoadBrands();

            if (product != null)
            {
                isEditMode = true;
                txtTitle.Text = "Редактирование товара";
                LoadProductData(product);
            }
            else
            {
                isEditMode = false;
                txtTitle.Text = "Добавление товара";
                SetDefaultValues();
            }
        }

        private void LoadBrands()
        {
            try
            {
                brands = new List<Brand>();
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string query = "SELECT Id, Name FROM Brands WHERE IsActive = 1 ORDER BY Name";

                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            brands.Add(new Brand
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Name = reader["Name"]?.ToString() ?? ""
                            });
                        }
                    }
                }

                cmbBrand.ItemsSource = brands;
                cmbBrand.DisplayMemberPath = "Name";
                cmbBrand.SelectedValuePath = "Id";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки брендов: {ex.Message}");
            }
        }

        private void BtnAddBrand_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new BrandEditWindow();
            if (dialog.ShowDialog() == true)
            {
                // Добавляем новый бренд в список
                brands.Add(new Brand
                {
                    Id = dialog.BrandId,
                    Name = dialog.BrandName
                });

                cmbBrand.ItemsSource = null;
                cmbBrand.ItemsSource = brands;

                // Выбираем добавленный бренд
                foreach (var brand in brands)
                {
                    if (brand.Name == dialog.BrandName)
                    {
                        cmbBrand.SelectedItem = brand;
                        break;
                    }
                }

                MessageBox.Show($"Бренд \"{dialog.BrandName}\" успешно добавлен!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void LoadProductData(Product product)
        {
            txtArticle.Text = product.Article;
            txtArticle.IsEnabled = false; // Артикул нельзя менять при редактировании
            txtName.Text = product.Name;

            // Устанавливаем бренд
            foreach (var brand in brands)
            {
                if (brand.Name == product.Brand)
                {
                    cmbBrand.SelectedItem = brand;
                    break;
                }
            }

            // Устанавливаем категорию
            foreach (ComboBoxItem item in cmbCategory.Items)
            {
                if (item.Content.ToString() == product.Category)
                {
                    cmbCategory.SelectedItem = item;
                    break;
                }
            }

            txtPrice.Text = product.Price.ToString("F2");
            txtPurchasePrice.Text = product.PurchasePrice?.ToString("F2") ?? "";

            // При редактировании показываем текущий остаток, но не даём его менять
            txtStock.Text = product.Stock.ToString();

            // Устанавливаем единицу измерения
            foreach (ComboBoxItem item in cmbUnit.Items)
            {
                if (item.Content.ToString() == product.Unit)
                {
                    cmbUnit.SelectedItem = item;
                    break;
                }
            }

            txtDescription.Text = product.Description;
            txtSpecifications.Text = product.Specifications;
            chkIsActive.IsChecked = product.IsActive;
        }

        private void SetDefaultValues()
        {
            txtArticle.Text = GenerateArticle();
            // Остаток всегда 0 при добавлении нового товара
            txtStock.Text = "0";
            cmbUnit.SelectedIndex = 0;
            chkIsActive.IsChecked = true;

            if (brands.Count > 0)
            {
                cmbBrand.SelectedIndex = 0;
            }
        }

        private string GenerateArticle()
        {
            string prefix = "NEW";
            if (cmbBrand.SelectedItem is Brand selectedBrand)
            {
                switch (selectedBrand.Name)
                {
                    case "Ecola": prefix = "EC"; break;
                    case "Feron": prefix = "FR"; break;
                    case "Saffit": prefix = "SF"; break;
                    case "Gauss": prefix = "GS"; break;
                    case "Camelion": prefix = "CM"; break;
                    case "Navigator": prefix = "NV"; break;
                    default: prefix = "NEW"; break;
                }
            }

            string category = (cmbCategory.SelectedItem as ComboBoxItem)?.Content?.ToString();
            string categoryCode = "";
            switch (category)
            {
                case "Люстры": categoryCode = "L"; break;
                case "Светильники": categoryCode = "S"; break;
                case "Лампы": categoryCode = "LMP"; break;
                case "LED-ленты": categoryCode = "LED"; break;
                default: categoryCode = "OTH"; break;
            }

            return $"{prefix}-{categoryCode}-{DateTime.Now:yyyyMMddHHmmss}";
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9,.]");
            e.Handled = regex.IsMatch(e.Text);
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Валидация
            if (string.IsNullOrWhiteSpace(txtArticle.Text))
            {
                MessageBox.Show("Введите артикул товара", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Введите название товара", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (cmbBrand.SelectedItem == null)
            {
                MessageBox.Show("Выберите бренд", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (cmbCategory.SelectedItem == null)
            {
                MessageBox.Show("Выберите категорию", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtPrice.Text, out decimal price) || price <= 0)
            {
                MessageBox.Show("Введите корректную цену (больше 0)", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal? purchasePrice = null;
            if (!string.IsNullOrWhiteSpace(txtPurchasePrice.Text))
            {
                if (decimal.TryParse(txtPurchasePrice.Text, out decimal pp) && pp > 0)
                {
                    purchasePrice = pp;
                }
            }

            // Для нового товара остаток всегда 0
            int stock = 0;

            // Для редактирования сохраняем текущий остаток
            if (isEditMode && int.TryParse(txtStock.Text, out int currentStock))
            {
                stock = currentStock;
            }

            string brandName = (cmbBrand.SelectedItem as Brand)?.Name ?? "";

            Product = new Product
            {
                Id = isEditMode ? 0 : -1,
                Article = txtArticle.Text.Trim(),
                Name = txtName.Text.Trim(),
                Brand = brandName,
                Category = (cmbCategory.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "",
                SubCategory = "",
                Price = price,
                PurchasePrice = purchasePrice,
                Stock = stock,
                MinStock = 0,
                Unit = (cmbUnit.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "шт",
                Description = txtDescription.Text.Trim(),
                Specifications = txtSpecifications.Text.Trim(),
                IsActive = chkIsActive.IsChecked ?? true
            };

            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}