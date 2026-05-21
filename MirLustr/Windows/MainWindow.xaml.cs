using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

namespace MirLustr
{
    public partial class MainWindow : Window
    {
        private User currentUser;
        private ObservableCollection<Product> products = new ObservableCollection<Product>();
        private ObservableCollection<CartItem> cart = new ObservableCollection<CartItem>();
        private List<string> brands = new List<string>();
        private List<string> categories = new List<string>();
        private decimal currentDiscount = 0;
        private decimal discountedTotal = 0;
        private Sale lastSale = null;


        public MainWindow(User user)
        {
            InitializeComponent();
            currentUser = user;
            txtUserInfo.Text = $"{currentUser.FullName} ({currentUser.Role})";

            LoadProducts();
            LoadFilters();
            LoadDashboard();
            LoadStock();
        }

        private void LoadDashboard()
        {
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Общее количество товаров
                    string countProducts = "SELECT COUNT(*) FROM Products WHERE IsActive = 1";
                    using (var command = new SQLiteCommand(countProducts, connection))
                    {
                        txtTotalProducts.Text = command.ExecuteScalar().ToString();
                    }

                    // Товары с низким остатком
                    string lowStock = "SELECT COUNT(*) FROM Products WHERE Stock <= MinStock AND IsActive = 1";
                    using (var command = new SQLiteCommand(lowStock, connection))
                    {
                        txtLowStock.Text = command.ExecuteScalar().ToString();
                    }

                    // Выручка сегодня
                    string revenueToday = "SELECT COALESCE(SUM(FinalAmount), 0) FROM Sales WHERE DATE(SaleDate) = DATE('now')";
                    using (var command = new SQLiteCommand(revenueToday, connection))
                    {
                        decimal revenue = Convert.ToDecimal(command.ExecuteScalar());
                        txtRevenueToday.Text = revenue.ToString("C");
                    }

                    // Средний чек
                    string avgCheck = "SELECT COALESCE(AVG(FinalAmount), 0) FROM Sales WHERE DATE(SaleDate) = DATE('now')";
                    using (var command = new SQLiteCommand(avgCheck, connection))
                    {
                        decimal avg = Convert.ToDecimal(command.ExecuteScalar());
                        txtAverageCheck.Text = avg.ToString("C");
                    }

                    // Продажи за последние 7 дней
                    var salesChart = new ObservableCollection<dynamic>();
                    for (int i = 6; i >= 0; i--)
                    {
                        string date = DateTime.Now.AddDays(-i).ToString("yyyy-MM-dd");
                        string query = @"
                            SELECT COUNT(*) as Count, COALESCE(SUM(FinalAmount), 0) as Amount 
                            FROM Sales 
                            WHERE DATE(SaleDate) = @Date";

                        using (var command = new SQLiteCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@Date", date);
                            using (var reader = command.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    salesChart.Add(new
                                    {
                                        Date = DateTime.Now.AddDays(-i).ToString("dd.MM"),
                                        Count = Convert.ToInt32(reader["Count"]),
                                        Amount = Convert.ToDecimal(reader["Amount"])
                                    });
                                }
                            }
                        }
                    }
                    lvSalesChart.ItemsSource = salesChart;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки дашборда: {ex.Message}");
            }
        }

        private void LoadProducts()
        {
            try
            {
                products.Clear();
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    // Убрали условие Stock > 0, чтобы показывать все товары
                    string query = "SELECT * FROM Products WHERE IsActive = 1 ORDER BY Name";

                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            products.Add(new Product
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Article = reader["Article"]?.ToString() ?? "",
                                Name = reader["Name"]?.ToString() ?? "",
                                Brand = reader["Brand"]?.ToString() ?? "",
                                Category = reader["Category"]?.ToString() ?? "",
                                SubCategory = reader["SubCategory"]?.ToString() ?? "",
                                Price = Convert.ToDecimal(reader["Price"]),
                                PurchasePrice = reader["PurchasePrice"] != DBNull.Value ? Convert.ToDecimal(reader["PurchasePrice"]) : (decimal?)null,
                                Stock = Convert.ToInt32(reader["Stock"]),
                                MinStock = reader["MinStock"] != DBNull.Value ? Convert.ToInt32(reader["MinStock"]) : 5,
                                Unit = reader["Unit"]?.ToString() ?? "шт",
                                Description = reader["Description"]?.ToString() ?? "",
                                Specifications = reader["Specifications"]?.ToString() ?? "",
                                IsActive = true
                            });
                        }
                    }
                }
                dgProducts.ItemsSource = products;
                LoadWriteOffProducts(); // Загружаем товары для списания
                UpdateProductStats();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товаров: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadStock()
        {
            try
            {
                // Показываем все товары, включая с нулевыми остатками
                dgStock.ItemsSource = products;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки склада: {ex.Message}");
            }
        }

        private void UpdateProductStats()
        {
            txtFilteredCount.Text = products.Count.ToString();
            txtTotalStock.Text = products.Sum(p => p.Stock).ToString();
        }

        private void LoadFilters()
        {
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var brandQuery = "SELECT DISTINCT Brand FROM Products WHERE Brand IS NOT NULL ORDER BY Brand";
                    using (var command = new SQLiteCommand(brandQuery, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        brands.Clear();
                        brands.Add("Все бренды");
                        while (reader.Read())
                        {
                            string brand = reader["Brand"]?.ToString();
                            if (!string.IsNullOrEmpty(brand))
                                brands.Add(brand);
                        }
                    }
                    cmbBrand.ItemsSource = brands;
                    cmbBrand.SelectedIndex = 0;

                    var categoryQuery = "SELECT DISTINCT Category FROM Products WHERE Category IS NOT NULL ORDER BY Category";
                    using (var command = new SQLiteCommand(categoryQuery, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        categories.Clear();
                        categories.Add("Все категории");
                        while (reader.Read())
                        {
                            string category = reader["Category"]?.ToString();
                            if (!string.IsNullOrEmpty(category))
                                categories.Add(category);
                        }
                    }
                    cmbCategory.ItemsSource = categories;
                    cmbCategory.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки фильтров: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Добавьте этот метод в класс MainWindow
        private void BtnUsers_Click(object sender, RoutedEventArgs e)
        {
            // Проверяем права доступа - только Admin может управлять сотрудниками
            if (currentUser.Role != "Admin")
            {
                MessageBox.Show("У вас нет прав для управления сотрудниками!\nДоступно только администраторам.",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var usersWindow = new UsersWindow(currentUser);
            usersWindow.Owner = this;
            usersWindow.ShowDialog();
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string searchText = txtSearch.Text;
                string brand = cmbBrand.SelectedItem?.ToString();
                string category = cmbCategory.SelectedItem?.ToString();
                string sortBy = (cmbSortBy.SelectedItem as ComboBoxItem)?.Content?.ToString();

                var filtered = products.AsEnumerable();

                if (!string.IsNullOrEmpty(searchText) && searchText != "Поиск по названию или артикулу...")
                    filtered = filtered.Where(p => p.Name.ToLower().Contains(searchText.ToLower()) ||
                                                   p.Article.ToLower().Contains(searchText.ToLower()));

                if (brand != "Все бренды" && !string.IsNullOrEmpty(brand))
                    filtered = filtered.Where(p => p.Brand == brand);

                if (category != "Все категории" && !string.IsNullOrEmpty(category))
                    filtered = filtered.Where(p => p.Category == category);

                switch (sortBy)
                {
                    case "По цене (возр.)":
                        filtered = filtered.OrderBy(p => p.Price);
                        break;
                    case "По цене (уб.)":
                        filtered = filtered.OrderByDescending(p => p.Price);
                        break;
                    case "По остатку":
                        filtered = filtered.OrderBy(p => p.Stock);
                        break;
                    default:
                        filtered = filtered.OrderBy(p => p.Name);
                        break;
                }

                dgProducts.ItemsSource = filtered.ToList();
                txtFilteredCount.Text = filtered.Count().ToString();
                txtTotalStock.Text = filtered.Sum(p => p.Stock).ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка поиска: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            txtSearch.Text = "";
            cmbBrand.SelectedIndex = 0;
            cmbCategory.SelectedIndex = 0;
            cmbSortBy.SelectedIndex = 0;
            dgProducts.ItemsSource = products;
            UpdateProductStats();
        }

        private void BtnAddToCart_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var product = button?.Tag as Product;

            if (product == null) return;

            var dialog = new QuantityInputWindow(product);
            if (dialog.ShowDialog() == true)
            {
                int quantity = dialog.Quantity;

                if (quantity <= product.Stock)
                {
                    var existingItem = cart.FirstOrDefault(i => i.Product.Id == product.Id);
                    if (existingItem != null)
                    {
                        if (existingItem.Quantity + quantity <= product.Stock)
                            existingItem.Quantity += quantity;
                        else
                            MessageBox.Show($"Недостаточно товара на складе. Доступно: {product.Stock}",
                                "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    else
                    {
                        cart.Add(new CartItem { Product = product, Quantity = quantity });
                    }
                    UpdateCartDisplay();
                }
                else
                {
                    MessageBox.Show($"Недостаточно товара на складе. Доступно: {product.Stock}",
                        "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void BtnAddProduct_Click(object sender, RoutedEventArgs e)
        {
            if (currentUser.Role != "Admin" && currentUser.Role != "Manager")
            {
                MessageBox.Show("У вас нет прав для добавления товаров!",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new ProductEditWindow();
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = DatabaseHelper.GetConnection())
                    {
                        connection.Open();
                        string query = @"
                    INSERT INTO Products (Article, Name, Brand, Category, SubCategory, Price, PurchasePrice, 
                                         Stock, MinStock, Unit, Description, Specifications, IsActive, CreatedAt)
                    VALUES (@Article, @Name, @Brand, @Category, @SubCategory, @Price, @PurchasePrice, 
                            @Stock, @MinStock, @Unit, @Description, @Specifications, @IsActive, @CreatedAt)";

                        using (var command = new SQLiteCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@Article", dialog.Product.Article);
                            command.Parameters.AddWithValue("@Name", dialog.Product.Name);
                            command.Parameters.AddWithValue("@Brand", dialog.Product.Brand);
                            command.Parameters.AddWithValue("@Category", dialog.Product.Category);
                            command.Parameters.AddWithValue("@SubCategory", dialog.Product.SubCategory ?? "");
                            command.Parameters.AddWithValue("@Price", dialog.Product.Price);
                            command.Parameters.AddWithValue("@PurchasePrice", (object)dialog.Product.PurchasePrice ?? DBNull.Value);
                            command.Parameters.AddWithValue("@Stock", dialog.Product.Stock);
                            command.Parameters.AddWithValue("@MinStock", dialog.Product.MinStock);
                            command.Parameters.AddWithValue("@Unit", dialog.Product.Unit);
                            command.Parameters.AddWithValue("@Description", dialog.Product.Description ?? "");
                            command.Parameters.AddWithValue("@Specifications", dialog.Product.Specifications ?? "");
                            command.Parameters.AddWithValue("@IsActive", dialog.Product.IsActive ? 1 : 0);
                            command.Parameters.AddWithValue("@CreatedAt", DateTime.Now);
                            command.ExecuteNonQuery();
                        }
                    }

                    MessageBox.Show("Товар успешно добавлен!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    LoadProducts();
                    LoadStock();
                    LoadDashboard();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка добавления товара: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Редактирование товара
        private void BtnEditProduct_Click(object sender, RoutedEventArgs e)
        {
            if (currentUser.Role != "Admin" && currentUser.Role != "Manager")
            {
                MessageBox.Show("У вас нет прав для редактирования товаров!",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (dgProducts.SelectedItem is Product selectedProduct)
            {
                var dialog = new ProductEditWindow(selectedProduct);
                if (dialog.ShowDialog() == true)
                {
                    try
                    {
                        using (var connection = DatabaseHelper.GetConnection())
                        {
                            connection.Open();
                            string query = @"
                        UPDATE Products 
                        SET Name = @Name, Brand = @Brand, Category = @Category, SubCategory = @SubCategory,
                            Price = @Price, PurchasePrice = @PurchasePrice, Stock = @Stock, MinStock = @MinStock,
                            Unit = @Unit, Description = @Description, Specifications = @Specifications, 
                            IsActive = @IsActive, UpdatedAt = @UpdatedAt
                        WHERE Article = @Article";

                            using (var command = new SQLiteCommand(query, connection))
                            {
                                command.Parameters.AddWithValue("@Article", selectedProduct.Article);
                                command.Parameters.AddWithValue("@Name", dialog.Product.Name);
                                command.Parameters.AddWithValue("@Brand", dialog.Product.Brand);
                                command.Parameters.AddWithValue("@Category", dialog.Product.Category);
                                command.Parameters.AddWithValue("@SubCategory", dialog.Product.SubCategory ?? "");
                                command.Parameters.AddWithValue("@Price", dialog.Product.Price);
                                command.Parameters.AddWithValue("@PurchasePrice", (object)dialog.Product.PurchasePrice ?? DBNull.Value);
                                command.Parameters.AddWithValue("@Stock", dialog.Product.Stock);
                                command.Parameters.AddWithValue("@MinStock", dialog.Product.MinStock);
                                command.Parameters.AddWithValue("@Unit", dialog.Product.Unit);
                                command.Parameters.AddWithValue("@Description", dialog.Product.Description ?? "");
                                command.Parameters.AddWithValue("@Specifications", dialog.Product.Specifications ?? "");
                                command.Parameters.AddWithValue("@IsActive", dialog.Product.IsActive ? 1 : 0);
                                command.Parameters.AddWithValue("@UpdatedAt", DateTime.Now);
                                command.ExecuteNonQuery();
                            }
                        }

                        MessageBox.Show("Товар успешно обновлен!", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);

                        LoadProducts();
                        LoadStock();
                        LoadDashboard();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка обновления товара: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите товар для редактирования", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Удаление товара
        private void BtnDeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (currentUser.Role != "Admin")
            {
                MessageBox.Show("У вас нет прав для удаления товаров!\nДоступно только администраторам.",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (dgProducts.SelectedItem is Product selectedProduct)
            {
                if (MessageBox.Show($"Удалить товар \"{selectedProduct.Name}\" (арт. {selectedProduct.Article})?",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {
                        // Проверяем, есть ли продажи этого товара
                        using (var connection = DatabaseHelper.GetConnection())
                        {
                            connection.Open();

                            string checkSales = "SELECT COUNT(*) FROM SaleItems WHERE ProductId = @ProductId";
                            using (var command = new SQLiteCommand(checkSales, connection))
                            {
                                command.Parameters.AddWithValue("@ProductId", selectedProduct.Id);
                                int salesCount = Convert.ToInt32(command.ExecuteScalar());

                                if (salesCount > 0)
                                {
                                    var result = MessageBox.Show($"Товар участвовал в {salesCount} продажах.\n\n" +
                                        "Вы можете:\n" +
                                        "- Нажать 'Да' - пометить товар как неактивный (скрыть из каталога)\n" +
                                        "- Нажать 'Нет' - полностью удалить товар (вместе с историей продаж)\n" +
                                        "- Нажать 'Отмена' - отменить операцию",
                                        "Внимание", MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);

                                    if (result == MessageBoxResult.Yes)
                                    {
                                        // Деактивируем товар
                                        string deactivateQuery = "UPDATE Products SET IsActive = 0 WHERE Id = @Id";
                                        using (var deactivateCommand = new SQLiteCommand(deactivateQuery, connection))
                                        {
                                            deactivateCommand.Parameters.AddWithValue("@Id", selectedProduct.Id);
                                            deactivateCommand.ExecuteNonQuery();
                                        }
                                        MessageBox.Show("Товар скрыт из каталога!", "Успех",
                                            MessageBoxButton.OK, MessageBoxImage.Information);
                                    }
                                    else if (result == MessageBoxResult.No)
                                    {
                                        // Полное удаление
                                        string deleteQuery = "DELETE FROM Products WHERE Id = @Id";
                                        using (var deleteCommand = new SQLiteCommand(deleteQuery, connection))
                                        {
                                            deleteCommand.Parameters.AddWithValue("@Id", selectedProduct.Id);
                                            deleteCommand.ExecuteNonQuery();
                                        }
                                        MessageBox.Show("Товар полностью удален!", "Успех",
                                            MessageBoxButton.OK, MessageBoxImage.Information);
                                    }
                                    else
                                    {
                                        return; // Отмена
                                    }
                                }
                                else
                                {
                                    // Нет продаж - можно удалить
                                    string deleteQuery = "DELETE FROM Products WHERE Id = @Id";
                                    using (var deleteCommand = new SQLiteCommand(deleteQuery, connection))
                                    {
                                        deleteCommand.Parameters.AddWithValue("@Id", selectedProduct.Id);
                                        deleteCommand.ExecuteNonQuery();
                                    }
                                    MessageBox.Show("Товар успешно удален!", "Успех",
                                        MessageBoxButton.OK, MessageBoxImage.Information);
                                }
                            }
                        }

                        LoadProducts();
                        LoadStock();
                        LoadDashboard();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка удаления товара: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите товар для удаления", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Обновление списка товаров
        private void BtnRefreshProducts_Click(object sender, RoutedEventArgs e)
        {
            LoadProducts();
            LoadFilters();
            MessageBox.Show("Список товаров обновлен!", "Обновление",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnIncreaseQuantity_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var cartItem = button?.Tag as CartItem;

            if (cartItem != null)
            {
                if (cartItem.Quantity + 1 <= cartItem.Product.Stock)
                {
                    cartItem.Quantity++;
                    UpdateCartDisplay();
                }
                else
                {
                    MessageBox.Show($"Недостаточно товара на складе. Доступно: {cartItem.Product.Stock}",
                        "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void BtnDecreaseQuantity_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var cartItem = button?.Tag as CartItem;

            if (cartItem != null)
            {
                if (cartItem.Quantity > 1)
                {
                    cartItem.Quantity--;
                    UpdateCartDisplay();
                }
                else if (cartItem.Quantity == 1)
                {
                    cart.Remove(cartItem);
                    UpdateCartDisplay();
                }
            }
        }

        private void BtnRemoveFromCart_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var cartItem = button?.Tag as CartItem;
            if (cartItem != null)
            {
                cart.Remove(cartItem);
                UpdateCartDisplay();
            }
        }

        private void TxtDiscountPercent_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]");
            e.Handled = regex.IsMatch(e.Text);
        }

        private void BtnApplyDiscount_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtDiscountPercent.Text, out int discount))
            {
                if (discount >= 0 && discount <= 100)
                {
                    currentDiscount = discount;
                    UpdateCartDisplay();
                }
                else
                {
                    MessageBox.Show("Скидка должна быть от 0 до 100 процентов",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                MessageBox.Show("Введите корректное число",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void UpdateCartDisplay()
        {
            dgCart.ItemsSource = null;
            dgCart.ItemsSource = cart;
            decimal total = cart.Sum(i => i.TotalPrice);
            discountedTotal = total * (1 - currentDiscount / 100);
            txtTotal.Text = total.ToString("C");
            txtFinalTotal.Text = discountedTotal.ToString("C");

            if (currentDiscount > 0)
            {
                txtDiscountInfo.Text = $"Скидка: {currentDiscount}% (экономия {(total - discountedTotal):C})";
                txtDiscountInfo.Visibility = Visibility.Visible;
            }
            else
            {
                txtDiscountInfo.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnClearCart_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Очистить всю продажу?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                cart.Clear();
                currentDiscount = 0;
                txtDiscountPercent.Text = "0";
                UpdateCartDisplay();
            }
        }

        private void BtnCheckout_Click(object sender, RoutedEventArgs e)
        {
            if (cart.Count == 0)
            {
                MessageBox.Show("Нет товаров для продажи", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show($"Оформить продажу на сумму {discountedTotal:C}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    string paymentMethod = (cmbPaymentMethod.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Наличные";

                    using (var connection = DatabaseHelper.GetConnection())
                    {
                        connection.Open();
                        using (var transaction = connection.BeginTransaction())
                        {
                            string saleNumber = $"SALE-{DateTime.Now:yyyyMMddHHmmss}";
                            decimal totalAmount = cart.Sum(i => i.TotalPrice);
                            decimal discountAmount = totalAmount * (currentDiscount / 100);
                            decimal finalAmount = totalAmount - discountAmount;

                            string insertSale = @"
                                INSERT INTO Sales (SaleNumber, UserId, CustomerName, CustomerPhone, TotalAmount, DiscountAmount, FinalAmount, PaymentMethod, Status)
                                VALUES (@SaleNumber, @UserId, @CustomerName, @CustomerPhone, @TotalAmount, @DiscountAmount, @FinalAmount, @PaymentMethod, 'Completed');
                                SELECT last_insert_rowid();";

                            int saleId;
                            using (var command = new SQLiteCommand(insertSale, connection))
                            {
                                command.Parameters.AddWithValue("@SaleNumber", saleNumber);
                                command.Parameters.AddWithValue("@UserId", currentUser.Id);
                                command.Parameters.AddWithValue("@CustomerName", string.IsNullOrEmpty(txtCustomerName.Text) ? "Розничный клиент" : txtCustomerName.Text);
                                command.Parameters.AddWithValue("@CustomerPhone", txtCustomerPhone.Text ?? "");
                                command.Parameters.AddWithValue("@TotalAmount", totalAmount);
                                command.Parameters.AddWithValue("@DiscountAmount", discountAmount);
                                command.Parameters.AddWithValue("@FinalAmount", finalAmount);
                                command.Parameters.AddWithValue("@PaymentMethod", paymentMethod);
                                saleId = Convert.ToInt32(command.ExecuteScalar());
                            }

                            var saleItems = new List<SaleItem>();
                            foreach (var item in cart)
                            {
                                string insertItem = @"
                                    INSERT INTO SaleItems (SaleId, ProductId, Quantity, UnitPrice, Discount, TotalPrice)
                                    VALUES (@SaleId, @ProductId, @Quantity, @UnitPrice, @Discount, @TotalPrice)";

                                using (var command = new SQLiteCommand(insertItem, connection))
                                {
                                    decimal itemDiscount = (item.Product.Price * currentDiscount / 100);
                                    decimal itemTotal = (item.Product.Price - itemDiscount) * item.Quantity;

                                    command.Parameters.AddWithValue("@SaleId", saleId);
                                    command.Parameters.AddWithValue("@ProductId", item.Product.Id);
                                    command.Parameters.AddWithValue("@Quantity", item.Quantity);
                                    command.Parameters.AddWithValue("@UnitPrice", item.Product.Price);
                                    command.Parameters.AddWithValue("@Discount", itemDiscount);
                                    command.Parameters.AddWithValue("@TotalPrice", itemTotal);
                                    command.ExecuteNonQuery();
                                }

                                saleItems.Add(new SaleItem
                                {
                                    ProductName = item.Product.Name,
                                    Quantity = item.Quantity,
                                    UnitPrice = item.Product.Price,
                                    TotalPrice = item.Product.Price * item.Quantity
                                });

                                string updateStock = "UPDATE Products SET Stock = Stock - @Quantity WHERE Id = @ProductId";
                                using (var command = new SQLiteCommand(updateStock, connection))
                                {
                                    command.Parameters.AddWithValue("@Quantity", item.Quantity);
                                    command.Parameters.AddWithValue("@ProductId", item.Product.Id);
                                    command.ExecuteNonQuery();
                                }
                            }

                            transaction.Commit();

                            lastSale = new Sale
                            {
                                SaleNumber = saleNumber,
                                SaleDate = DateTime.Now,
                                CustomerName = string.IsNullOrEmpty(txtCustomerName.Text) ? "Розничный клиент" : txtCustomerName.Text,
                                CustomerPhone = txtCustomerPhone.Text,
                                TotalAmount = totalAmount,
                                DiscountAmount = discountAmount,
                                FinalAmount = finalAmount,
                                PaymentMethod = paymentMethod,
                                Items = saleItems
                            };
                        }
                    }

                    ShowReceipt();

                    cart.Clear();
                    currentDiscount = 0;
                    txtDiscountPercent.Text = "0";
                    txtCustomerName.Text = "";
                    txtCustomerPhone.Text = "";
                    UpdateCartDisplay();
                    LoadProducts();
                    LoadDashboard();
                    LoadStock();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка оформления продажи: {ex.Message}",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ShowReceipt()
        {
            if (lastSale == null) return;

            receiptNumber.Text = lastSale.SaleNumber;
            receiptDate.Text = lastSale.SaleDate.ToString("dd.MM.yyyy HH:mm:ss");
            receiptCashier.Text = currentUser.FullName;
            receiptCustomer.Text = lastSale.CustomerName;
            receiptPaymentMethod.Text = lastSale.PaymentMethod;
            receiptSubtotal.Text = lastSale.TotalAmount.ToString("C");
            receiptDiscount.Text = lastSale.DiscountAmount.ToString("C");
            receiptTotal.Text = lastSale.FinalAmount.ToString("C");

            var receiptItemsList = new ObservableCollection<ReceiptItem>();
            foreach (var item in lastSale.Items)
            {
                receiptItemsList.Add(new ReceiptItem
                {
                    Name = item.ProductName,
                    Quantity = item.Quantity,
                    Price = item.UnitPrice,
                    Total = item.TotalPrice
                });
            }
            receiptItems.ItemsSource = receiptItemsList;

            borderReceipt.Visibility = Visibility.Visible;
        }

        private void BtnPrintReceipt_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Создаем копию чека для печати
                var printDialog = new PrintDialog();
                if (printDialog.ShowDialog() == true)
                {
                    // Создаем новый Border для печати
                    var printReceipt = new Border
                    {
                        Background = Brushes.White,
                        Padding = new Thickness(20),
                        Width = 500,
                        Height = 600
                    };

                    // Создаем содержимое чека
                    var stackPanel = new StackPanel();

                    // Заголовок
                    stackPanel.Children.Add(new TextBlock
                    {
                        Text = "ЧЕК ОБ ОПЛАТЕ",
                        FontSize = 24,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 0, 0, 20)
                    });

                    stackPanel.Children.Add(new Border
                    {
                        Height = 2,
                        Background = new SolidColorBrush(Color.FromRgb(44, 62, 80)),
                        Margin = new Thickness(0, 0, 0, 20)
                    });

                    // Информация о магазине
                    stackPanel.Children.Add(new TextBlock
                    {
                        Text = "Мир Люстр - Электротехника",
                        FontSize = 16,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Center
                    });

                    stackPanel.Children.Add(new TextBlock
                    {
                        Text = "www.mirlustr.ru | +7 (800) 123-45-67",
                        FontSize = 12,
                        Foreground = Brushes.Gray,
                        HorizontalAlignment = HorizontalAlignment.Center
                    });

                    stackPanel.Children.Add(new Border
                    {
                        Height = 1,
                        Background = Brushes.LightGray,
                        Margin = new Thickness(0, 15, 0, 15)
                    });

                    // Детали заказа
                    var detailsGrid = new Grid();
                    detailsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
                    detailsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    detailsGrid.RowDefinitions.Add(new RowDefinition());
                    detailsGrid.RowDefinitions.Add(new RowDefinition());
                    detailsGrid.RowDefinitions.Add(new RowDefinition());
                    detailsGrid.RowDefinitions.Add(new RowDefinition());
                    detailsGrid.RowDefinitions.Add(new RowDefinition());

                    detailsGrid.Children.Add(new TextBlock { Text = "№ чека:", FontWeight = FontWeights.Bold, Margin = new Thickness(5) });
                    Grid.SetRow(detailsGrid.Children[detailsGrid.Children.Count - 1], 0);
                    Grid.SetColumn(detailsGrid.Children[detailsGrid.Children.Count - 1], 0);

                    detailsGrid.Children.Add(new TextBlock { Text = receiptNumber.Text, Margin = new Thickness(5) });
                    Grid.SetRow(detailsGrid.Children[detailsGrid.Children.Count - 1], 0);
                    Grid.SetColumn(detailsGrid.Children[detailsGrid.Children.Count - 1], 1);

                    detailsGrid.Children.Add(new TextBlock { Text = "Дата:", FontWeight = FontWeights.Bold, Margin = new Thickness(5) });
                    Grid.SetRow(detailsGrid.Children[detailsGrid.Children.Count - 1], 1);
                    Grid.SetColumn(detailsGrid.Children[detailsGrid.Children.Count - 1], 0);

                    detailsGrid.Children.Add(new TextBlock { Text = receiptDate.Text, Margin = new Thickness(5) });
                    Grid.SetRow(detailsGrid.Children[detailsGrid.Children.Count - 1], 1);
                    Grid.SetColumn(detailsGrid.Children[detailsGrid.Children.Count - 1], 1);

                    detailsGrid.Children.Add(new TextBlock { Text = "Кассир:", FontWeight = FontWeights.Bold, Margin = new Thickness(5) });
                    Grid.SetRow(detailsGrid.Children[detailsGrid.Children.Count - 1], 2);
                    Grid.SetColumn(detailsGrid.Children[detailsGrid.Children.Count - 1], 0);

                    detailsGrid.Children.Add(new TextBlock { Text = receiptCashier.Text, Margin = new Thickness(5) });
                    Grid.SetRow(detailsGrid.Children[detailsGrid.Children.Count - 1], 2);
                    Grid.SetColumn(detailsGrid.Children[detailsGrid.Children.Count - 1], 1);

                    detailsGrid.Children.Add(new TextBlock { Text = "Клиент:", FontWeight = FontWeights.Bold, Margin = new Thickness(5) });
                    Grid.SetRow(detailsGrid.Children[detailsGrid.Children.Count - 1], 3);
                    Grid.SetColumn(detailsGrid.Children[detailsGrid.Children.Count - 1], 0);

                    detailsGrid.Children.Add(new TextBlock { Text = receiptCustomer.Text, Margin = new Thickness(5) });
                    Grid.SetRow(detailsGrid.Children[detailsGrid.Children.Count - 1], 3);
                    Grid.SetColumn(detailsGrid.Children[detailsGrid.Children.Count - 1], 1);

                    detailsGrid.Children.Add(new TextBlock { Text = "Оплата:", FontWeight = FontWeights.Bold, Margin = new Thickness(5) });
                    Grid.SetRow(detailsGrid.Children[detailsGrid.Children.Count - 1], 4);
                    Grid.SetColumn(detailsGrid.Children[detailsGrid.Children.Count - 1], 0);

                    detailsGrid.Children.Add(new TextBlock { Text = receiptPaymentMethod.Text, Margin = new Thickness(5) });
                    Grid.SetRow(detailsGrid.Children[detailsGrid.Children.Count - 1], 4);
                    Grid.SetColumn(detailsGrid.Children[detailsGrid.Children.Count - 1], 1);

                    stackPanel.Children.Add(detailsGrid);

                    stackPanel.Children.Add(new Border
                    {
                        Height = 1,
                        Background = Brushes.LightGray,
                        Margin = new Thickness(0, 10, 0, 10)
                    });

                    // Товары
                    stackPanel.Children.Add(new TextBlock
                    {
                        Text = "Товары:",
                        FontWeight = FontWeights.Bold,
                        Margin = new Thickness(0, 0, 0, 10)
                    });

                    var itemsGrid = new Grid();
                    itemsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    itemsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
                    itemsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
                    itemsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });

                    // Заголовки
                    itemsGrid.Children.Add(new TextBlock { Text = "Товар", FontWeight = FontWeights.Bold, Margin = new Thickness(5) });
                    Grid.SetColumn(itemsGrid.Children[itemsGrid.Children.Count - 1], 0);

                    itemsGrid.Children.Add(new TextBlock { Text = "Кол-во", FontWeight = FontWeights.Bold, Margin = new Thickness(5) });
                    Grid.SetColumn(itemsGrid.Children[itemsGrid.Children.Count - 1], 1);

                    itemsGrid.Children.Add(new TextBlock { Text = "Цена", FontWeight = FontWeights.Bold, Margin = new Thickness(5) });
                    Grid.SetColumn(itemsGrid.Children[itemsGrid.Children.Count - 1], 2);

                    itemsGrid.Children.Add(new TextBlock { Text = "Сумма", FontWeight = FontWeights.Bold, Margin = new Thickness(5) });
                    Grid.SetColumn(itemsGrid.Children[itemsGrid.Children.Count - 1], 3);

                    // Данные товаров
                    var receiptItemsList = receiptItems.ItemsSource as ObservableCollection<ReceiptItem>;
                    if (receiptItemsList != null)
                    {
                        int row = 1;
                        foreach (var item in receiptItemsList)
                        {
                            itemsGrid.RowDefinitions.Add(new RowDefinition());

                            itemsGrid.Children.Add(new TextBlock { Text = item.Name, Margin = new Thickness(5) });
                            Grid.SetRow(itemsGrid.Children[itemsGrid.Children.Count - 1], row);
                            Grid.SetColumn(itemsGrid.Children[itemsGrid.Children.Count - 1], 0);

                            itemsGrid.Children.Add(new TextBlock { Text = item.Quantity.ToString(), Margin = new Thickness(5) });
                            Grid.SetRow(itemsGrid.Children[itemsGrid.Children.Count - 1], row);
                            Grid.SetColumn(itemsGrid.Children[itemsGrid.Children.Count - 1], 1);

                            itemsGrid.Children.Add(new TextBlock { Text = item.Price.ToString("C"), Margin = new Thickness(5) });
                            Grid.SetRow(itemsGrid.Children[itemsGrid.Children.Count - 1], row);
                            Grid.SetColumn(itemsGrid.Children[itemsGrid.Children.Count - 1], 2);

                            itemsGrid.Children.Add(new TextBlock { Text = item.Total.ToString("C"), Margin = new Thickness(5) });
                            Grid.SetRow(itemsGrid.Children[itemsGrid.Children.Count - 1], row);
                            Grid.SetColumn(itemsGrid.Children[itemsGrid.Children.Count - 1], 3);

                            row++;
                        }
                    }

                    var scrollViewer = new ScrollViewer
                    {
                        MaxHeight = 200,
                        Content = itemsGrid
                    };
                    stackPanel.Children.Add(scrollViewer);

                    stackPanel.Children.Add(new Border
                    {
                        Height = 1,
                        Background = Brushes.LightGray,
                        Margin = new Thickness(0, 10, 0, 10)
                    });

                    // Итоги
                    var totalsGrid = new Grid();
                    totalsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    totalsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    totalsGrid.RowDefinitions.Add(new RowDefinition());
                    totalsGrid.RowDefinitions.Add(new RowDefinition());
                    totalsGrid.RowDefinitions.Add(new RowDefinition());

                    totalsGrid.Children.Add(new TextBlock { Text = "Сумма:", FontWeight = FontWeights.Bold, Margin = new Thickness(5) });
                    Grid.SetRow(totalsGrid.Children[totalsGrid.Children.Count - 1], 0);
                    Grid.SetColumn(totalsGrid.Children[totalsGrid.Children.Count - 1], 0);

                    totalsGrid.Children.Add(new TextBlock { Text = receiptSubtotal.Text, Margin = new Thickness(5) });
                    Grid.SetRow(totalsGrid.Children[totalsGrid.Children.Count - 1], 0);
                    Grid.SetColumn(totalsGrid.Children[totalsGrid.Children.Count - 1], 1);

                    totalsGrid.Children.Add(new TextBlock { Text = "Скидка:", FontWeight = FontWeights.Bold, Margin = new Thickness(5) });
                    Grid.SetRow(totalsGrid.Children[totalsGrid.Children.Count - 1], 1);
                    Grid.SetColumn(totalsGrid.Children[totalsGrid.Children.Count - 1], 0);

                    totalsGrid.Children.Add(new TextBlock { Text = receiptDiscount.Text, Margin = new Thickness(5) });
                    Grid.SetRow(totalsGrid.Children[totalsGrid.Children.Count - 1], 1);
                    Grid.SetColumn(totalsGrid.Children[totalsGrid.Children.Count - 1], 1);

                    totalsGrid.Children.Add(new TextBlock { Text = "ИТОГО:", FontSize = 18, FontWeight = FontWeights.Bold, Margin = new Thickness(5) });
                    Grid.SetRow(totalsGrid.Children[totalsGrid.Children.Count - 1], 2);
                    Grid.SetColumn(totalsGrid.Children[totalsGrid.Children.Count - 1], 0);

                    totalsGrid.Children.Add(new TextBlock
                    {
                        Text = receiptTotal.Text,
                        FontSize = 18,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(39, 174, 96)),
                        Margin = new Thickness(5)
                    });
                    Grid.SetRow(totalsGrid.Children[totalsGrid.Children.Count - 1], 2);
                    Grid.SetColumn(totalsGrid.Children[totalsGrid.Children.Count - 1], 1);

                    stackPanel.Children.Add(totalsGrid);

                    stackPanel.Children.Add(new Border
                    {
                        Height = 2,
                        Background = new SolidColorBrush(Color.FromRgb(44, 62, 80)),
                        Margin = new Thickness(0, 10, 0, 15)
                    });

                    stackPanel.Children.Add(new TextBlock
                    {
                        Text = "Спасибо за покупку!",
                        HorizontalAlignment = HorizontalAlignment.Center,
                        FontSize = 14,
                        Foreground = new SolidColorBrush(Color.FromRgb(39, 174, 96)),
                        FontWeight = FontWeights.Bold
                    });

                    stackPanel.Children.Add(new TextBlock
                    {
                        Text = "Ждем вас снова!",
                        HorizontalAlignment = HorizontalAlignment.Center,
                        FontSize = 12,
                        Foreground = Brushes.Gray,
                        Margin = new Thickness(0, 5, 0, 15)
                    });

                    printReceipt.Child = stackPanel;

                    // Создаем FixedDocument для печати
                    var document = new FixedDocument();
                    var pageContent = new PageContent();
                    var fixedPage = new FixedPage();

                    fixedPage.Children.Add(printReceipt);
                    ((IAddChild)pageContent).AddChild(fixedPage);
                    document.Pages.Add(pageContent);

                    // Печатаем
                    printDialog.PrintDocument(document.DocumentPaginator, "Чек об оплате");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка печати: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCloseReceipt_Click(object sender, RoutedEventArgs e)
        {
            borderReceipt.Visibility = Visibility.Collapsed;
        }

        private void BtnShowSales_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var sales = new ObservableCollection<Sale>();
                decimal totalSum = 0;
                decimal totalDiscount = 0;
                decimal totalFinal = 0;

                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string query = @"
                SELECT s.*, u.FullName as UserName 
                FROM Sales s
                LEFT JOIN Users u ON s.UserId = u.Id
                WHERE 1=1";

                    if (dpStartDate.SelectedDate.HasValue)
                        query += $" AND DATE(s.SaleDate) >= DATE('{dpStartDate.SelectedDate.Value:yyyy-MM-dd}')";
                    if (dpEndDate.SelectedDate.HasValue)
                        query += $" AND DATE(s.SaleDate) <= DATE('{dpEndDate.SelectedDate.Value:yyyy-MM-dd}')";

                    string paymentMethod = (cmbPaymentMethodFilter.SelectedItem as ComboBoxItem)?.Content?.ToString();
                    if (paymentMethod != "Все способы" && !string.IsNullOrEmpty(paymentMethod))
                        query += $" AND s.PaymentMethod = '{paymentMethod}'";

                    query += " ORDER BY s.SaleDate DESC";

                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var sale = new Sale
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                SaleNumber = reader["SaleNumber"]?.ToString() ?? "",
                                UserId = Convert.ToInt32(reader["UserId"]),
                                UserName = reader["UserName"]?.ToString() ?? "",
                                CustomerName = reader["CustomerName"]?.ToString() ?? "",
                                CustomerPhone = reader["CustomerPhone"]?.ToString() ?? "",
                                SaleDate = Convert.ToDateTime(reader["SaleDate"]),
                                TotalAmount = Convert.ToDecimal(reader["TotalAmount"]),
                                DiscountAmount = reader["DiscountAmount"] != DBNull.Value ? Convert.ToDecimal(reader["DiscountAmount"]) : 0,
                                FinalAmount = Convert.ToDecimal(reader["FinalAmount"]),
                                PaymentMethod = reader["PaymentMethod"]?.ToString() ?? "",
                                Status = reader["Status"]?.ToString() ?? ""
                            };

                            sales.Add(sale);

                            totalSum += sale.TotalAmount;
                            totalDiscount += sale.DiscountAmount;
                            totalFinal += sale.FinalAmount;
                        }
                    }
                }

                dgSales.ItemsSource = sales;

                // Показываем итоговую информацию в заголовке или статус-баре
                if (sales.Count > 0)
                {
                    string summary = $"Всего продаж: {sales.Count} | Общая сумма: {totalSum:C} | Скидки: {totalDiscount:C} | Итого: {totalFinal:C} | Средний чек: {(totalFinal / sales.Count):C}";
                    txtSalesSummary.Text = summary;
                    txtSalesSummary.Visibility = Visibility.Visible;
                }
                else
                {
                    txtSalesSummary.Text = "Нет данных за выбранный период";
                    txtSalesSummary.Visibility = Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки продаж: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void DgProducts_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (dgProducts.SelectedItem is Product selectedProduct)
            {
                var movementWindow = new ProductMovementWindow(selectedProduct);
                movementWindow.Owner = this;
                movementWindow.ShowDialog();
            }
        }
        private void DgSales_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgSales.SelectedItem is Sale selectedSale)
            {
                try
                {
                    var items = new ObservableCollection<SaleItem>();
                    using (var connection = DatabaseHelper.GetConnection())
                    {
                        connection.Open();
                        string query = @"
                            SELECT si.*, p.Article as ProductArticle, p.Name as ProductName
                            FROM SaleItems si
                            JOIN Products p ON si.ProductId = p.Id
                            WHERE si.SaleId = @SaleId";

                        using (var command = new SQLiteCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@SaleId", selectedSale.Id);
                            using (var reader = command.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    items.Add(new SaleItem
                                    {
                                        Id = Convert.ToInt32(reader["Id"]),
                                        SaleId = Convert.ToInt32(reader["SaleId"]),
                                        ProductId = Convert.ToInt32(reader["ProductId"]),
                                        ProductArticle = reader["ProductArticle"]?.ToString() ?? "",
                                        ProductName = reader["ProductName"]?.ToString() ?? "",
                                        Quantity = Convert.ToInt32(reader["Quantity"]),
                                        UnitPrice = Convert.ToDecimal(reader["UnitPrice"]),
                                        Discount = reader["Discount"] != DBNull.Value ? Convert.ToDecimal(reader["Discount"]) : 0,
                                        TotalPrice = Convert.ToDecimal(reader["TotalPrice"])
                                    });
                                }
                            }
                        }
                    }
                    dgSaleItems.ItemsSource = items;
                    borderSaleDetails.Visibility = Visibility.Visible;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка загрузки деталей продажи: {ex.Message}");
                }
            }
            else
            {
                borderSaleDetails.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnLowStock_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var lowStockProducts = products.Where(p => p.Stock <= p.MinStock).ToList();
                dgStock.ItemsSource = lowStockProducts;

                if (lowStockProducts.Count == 0)
                {
                    MessageBox.Show("Товары с низким остатком отсутствуют", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"Найдено {lowStockProducts.Count} товаров с низким остатком",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAddStock_Click(object sender, RoutedEventArgs e)
        {
            if (currentUser.Role != "Admin" && currentUser.Role != "Manager")
            {
                MessageBox.Show("У вас нет прав для пополнения склада!",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (dgStock.SelectedItem is Product selectedProduct)
            {
                var dialog = new AddStockWindow(selectedProduct);
                if (dialog.ShowDialog() == true)
                {
                    try
                    {
                        using (var connection = DatabaseHelper.GetConnection())
                        {
                            connection.Open();
                            using (var transaction = connection.BeginTransaction())
                            {
                                string updateStock = "UPDATE Products SET Stock = Stock + @Quantity, UpdatedAt = CURRENT_TIMESTAMP WHERE Id = @ProductId";
                                using (var command = new SQLiteCommand(updateStock, connection))
                                {
                                    command.Parameters.AddWithValue("@Quantity", dialog.Quantity);
                                    command.Parameters.AddWithValue("@ProductId", selectedProduct.Id);
                                    command.ExecuteNonQuery();
                                }

                                string supplyNumber = $"SUP-{DateTime.Now:yyyyMMddHHmmss}";
                                string insertSupply = @"
                                    INSERT INTO Supplies (SupplyNumber, SupplierId, SupplyDate, TotalAmount, Status)
                                    VALUES (@SupplyNumber, @SupplierId, @SupplyDate, @TotalAmount, 'Completed');
                                    SELECT last_insert_rowid();";

                                int supplyId;
                                using (var command = new SQLiteCommand(insertSupply, connection))
                                {
                                    command.Parameters.AddWithValue("@SupplyNumber", supplyNumber);
                                    command.Parameters.AddWithValue("@SupplierId", 1);
                                    command.Parameters.AddWithValue("@SupplyDate", DateTime.Now);
                                    command.Parameters.AddWithValue("@TotalAmount", dialog.PurchasePrice * dialog.Quantity);
                                    supplyId = Convert.ToInt32(command.ExecuteScalar());
                                }

                                string insertSupplyItem = @"
                                    INSERT INTO SupplyItems (SupplyId, ProductId, Quantity, PurchasePrice, TotalPrice)
                                    VALUES (@SupplyId, @ProductId, @Quantity, @PurchasePrice, @TotalPrice)";

                                using (var command = new SQLiteCommand(insertSupplyItem, connection))
                                {
                                    command.Parameters.AddWithValue("@SupplyId", supplyId);
                                    command.Parameters.AddWithValue("@ProductId", selectedProduct.Id);
                                    command.Parameters.AddWithValue("@Quantity", dialog.Quantity);
                                    command.Parameters.AddWithValue("@PurchasePrice", dialog.PurchasePrice);
                                    command.Parameters.AddWithValue("@TotalPrice", dialog.PurchasePrice * dialog.Quantity);
                                    command.ExecuteNonQuery();
                                }

                                transaction.Commit();
                            }
                        }

                        MessageBox.Show($"Товар \"{selectedProduct.Name}\" пополнен на {dialog.Quantity} шт.\n" +
                            $"Сумма поставки: {(dialog.PurchasePrice * dialog.Quantity):C}",
                            "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                        LoadProducts();
                        LoadDashboard();
                        LoadStock();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при пополнении склада: {ex.Message}",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите товар для пополнения", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnExportStock_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var saveFileDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "CSV файлы (*.csv)|*.csv",
                    DefaultExt = ".csv",
                    FileName = $"Склад_{DateTime.Now:yyyyMMdd_HHmmss}"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("Артикул;Название;Бренд;Категория;Остаток;Мин.остаток;Цена закупки;Цена продажи;Статус");

                    var stockList = dgStock.ItemsSource as IEnumerable<Product> ?? products;
                    foreach (var product in stockList)
                    {
                        string status = product.Stock <= 0 ? "Нет в наличии" :
                                        product.Stock <= product.MinStock ? "Низкий остаток" : "В наличии";

                        sb.AppendLine($"{product.Article};{product.Name};{product.Brand};{product.Category};" +
                            $"{product.Stock};{product.MinStock};{product.PurchasePrice?.ToString("F2") ?? "0"};" +
                            $"{product.Price:F2};{status}");
                    }

                    File.WriteAllText(saveFileDialog.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show($"Экспорт завершен!\nФайл сохранен: {saveFileDialog.FileName}",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExportSales_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var saveDialog = new SaveFileDialog
                {
                    Filter = "CSV файлы (*.csv)|*.csv",
                    DefaultExt = ".csv",
                    FileName = $"Продажи_{DateTime.Now:yyyyMMdd_HHmmss}"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    var sales = dgSales.ItemsSource as ObservableCollection<Sale>;
                    var sb = new StringBuilder();

                    // Заголовки
                    sb.AppendLine("№ заказа;Дата;Клиент;Телефон;Сумма продажи;Скидка;Итого;Способ оплаты;Продавец;Себестоимость;Прибыль");

                    decimal totalSum = 0;
                    decimal totalDiscount = 0;
                    decimal totalFinal = 0;
                    decimal totalCost = 0;
                    decimal totalProfit = 0;

                    if (sales != null)
                    {
                        foreach (var sale in sales)
                        {
                            // Получаем себестоимость и прибыль по каждому заказу
                            var costAndProfit = GetSaleCostAndProfit(sale.Id);

                            sb.AppendLine($"{sale.SaleNumber};{sale.SaleDate:dd.MM.yyyy HH:mm};{sale.CustomerName};" +
                                $"{sale.CustomerPhone};{sale.TotalAmount:F2};{sale.DiscountAmount:F2};" +
                                $"{sale.FinalAmount:F2};{sale.PaymentMethod};{sale.UserName};" +
                                $"{costAndProfit.Cost:F2};{costAndProfit.Profit:F2}");

                            totalSum += sale.TotalAmount;
                            totalDiscount += sale.DiscountAmount;
                            totalFinal += sale.FinalAmount;
                            totalCost += costAndProfit.Cost;
                            totalProfit += costAndProfit.Profit;
                        }

                        // Добавляем разделитель
                        sb.AppendLine();
                        sb.AppendLine("ИТОГИ;;;;;;;");
                        sb.AppendLine($"Общая сумма продаж:;;{totalSum:F2};;");
                        sb.AppendLine($"Общая сумма скидок:;;{totalDiscount:F2};;");
                        sb.AppendLine($"Итоговая выручка:;;{totalFinal:F2};;");
                        sb.AppendLine($"Общая себестоимость:;;{totalCost:F2};;");
                        sb.AppendLine($"Чистая прибыль:;;{totalProfit:F2};;");
                        sb.AppendLine($"Рентабельность:;;{(totalFinal > 0 ? (totalProfit / totalFinal * 100).ToString("F2") : "0")}%;;");
                        sb.AppendLine($"Количество продаж:;;{sales.Count};;");

                        if (sales.Count > 0)
                        {
                            sb.AppendLine($"Средний чек:;;{(totalFinal / sales.Count):F2};;");
                            sb.AppendLine($"Средняя себестоимость:;;{(totalCost / sales.Count):F2};;");
                            sb.AppendLine($"Средняя прибыль:;;{(totalProfit / sales.Count):F2};;");
                        }

                        // Разбивка по способам оплаты
                        var paymentGroups = sales.GroupBy(s => s.PaymentMethod)
                            .Select(g => new { Method = g.Key, Total = g.Sum(s => s.FinalAmount), Count = g.Count() });

                        sb.AppendLine();
                        sb.AppendLine("РАЗБИВКА ПО СПОСОБАМ ОПЛАТЫ;;;;;;;");
                        foreach (var group in paymentGroups)
                        {
                            sb.AppendLine($"{group.Method}:;{group.Count} продаж;{group.Total:F2} руб.;;");
                        }
                    }

                    File.WriteAllText(saveDialog.FileName, sb.ToString(), Encoding.UTF8);

                    MessageBox.Show($"Экспорт завершен!\nФайл сохранен: {saveDialog.FileName}\n\n" +
                        $"Итоговая выручка: {totalFinal:C}\n" +
                        $"Общая себестоимость: {totalCost:C}\n" +
                        $"Чистая прибыль: {totalProfit:C}\n" +
                        $"Рентабельность: {(totalFinal > 0 ? (totalProfit / totalFinal * 100).ToString("F2") : "0")}%\n" +
                        $"Количество чеков: {sales?.Count ?? 0}\n" +
                        $"Средний чек: {(sales != null && sales.Count > 0 ? (totalFinal / sales.Count).ToString("C") : "0")}",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Метод для получения себестоимости и прибыли по продаже
        private (decimal Cost, decimal Profit) GetSaleCostAndProfit(int saleId)
        {
            decimal totalCost = 0;
            decimal totalRevenue = 0;

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string query = @"
                SELECT si.Quantity, si.UnitPrice, si.Discount, 
                       p.PurchasePrice
                FROM SaleItems si
                JOIN Products p ON si.ProductId = p.Id
                WHERE si.SaleId = @SaleId";

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@SaleId", saleId);
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int quantity = Convert.ToInt32(reader["Quantity"]);
                                decimal unitPrice = Convert.ToDecimal(reader["UnitPrice"]);
                                decimal discount = reader["Discount"] != DBNull.Value ? Convert.ToDecimal(reader["Discount"]) : 0;
                                decimal? purchasePrice = reader["PurchasePrice"] != DBNull.Value ? Convert.ToDecimal(reader["PurchasePrice"]) : (decimal?)null;

                                decimal itemRevenue = (unitPrice - discount) * quantity;
                                decimal itemCost = (purchasePrice ?? 0) * quantity;

                                totalRevenue += itemRevenue;
                                totalCost += itemCost;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка расчета себестоимости: {ex.Message}");
            }

            decimal profit = totalRevenue - totalCost;
            return (totalCost, profit);
        }
        

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите выйти из системы?", "Выход",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                var loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
            }
        }
        

        // Управление поставщиками
        private void BtnSuppliers_Click(object sender, RoutedEventArgs e)
        {
            if (currentUser.Role != "Admin" && currentUser.Role != "Manager")
            {
                MessageBox.Show("У вас нет прав для управления поставщиками!",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var suppliersWindow = new SuppliersWindow();
            suppliersWindow.Owner = this;
            suppliersWindow.ShowDialog();
        }

        // Новая поставка
        private void BtnNewSupply_Click(object sender, RoutedEventArgs e)
        {
            if (currentUser.Role != "Admin" && currentUser.Role != "Manager")
            {
                MessageBox.Show("У вас нет прав для оформления поставок!",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var supplyWindow = new SupplyWindow(currentUser);
            supplyWindow.Owner = this;

            if (supplyWindow.ShowDialog() == true)
            {
                LoadProducts();
                LoadStock();
                LoadDashboard();
            }
        }
        // История поставок
        private void BtnSupplyHistory_Click(object sender, RoutedEventArgs e)
        {
            if (currentUser.Role != "Admin" && currentUser.Role != "Manager")
            {
                MessageBox.Show("У вас нет прав для просмотра истории поставок!",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var historyWindow = new SuppliesHistoryWindow();
            historyWindow.Owner = this;
            historyWindow.ShowDialog();
        }

        private void LoadWriteOffProducts()
        {
            try
            {
                var productsWithStock = products.Where(p => p.Stock > 0).ToList();
                dgWriteOffProducts.ItemsSource = productsWithStock;

                if (productsWithStock.Count == 0)
                {
                    txtWriteOffStatus.Text = "Нет товаров для списания (все товары имеют нулевой остаток)";
                }
                else
                {
                    txtWriteOffStatus.Text = $"Доступно товаров для списания: {productsWithStock.Count}";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки товаров для списания: {ex.Message}");
            }
        }

        // Кнопка обновления списка товаров для списания
        private void BtnRefreshWriteOff_Click(object sender, RoutedEventArgs e)
        {
            LoadProducts();
            LoadWriteOffProducts();
            MessageBox.Show("Список товаров обновлен!", "Обновление",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // Кнопка списания товара из списка
        private void BtnWriteOffItem_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var product = button?.Tag as Product;

            if (product == null) return;

            // Проверка прав доступа - только Admin и Manager могут списывать
            if (currentUser.Role != "Admin" && currentUser.Role != "Manager")
            {
                MessageBox.Show("У вас нет прав для списания товаров!\nДоступно только администраторам и менеджерам.",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var writeOffWindow = new WriteOffWindow(new List<Product> { product }, currentUser);
            writeOffWindow.Owner = this;

            if (writeOffWindow.ShowDialog() == true)
            {
                // Обновляем данные
                LoadProducts();
                LoadStock();
                LoadDashboard();
                LoadWriteOffProducts();

                MessageBox.Show("Склад обновлен после списания.", "Обновление",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Списание товаров (старый метод, оставляем для совместимости)
        private void BtnWriteOff_Click(object sender, RoutedEventArgs e)
        {
            // Проверка прав доступа - только Admin и Manager могут списывать
            if (currentUser.Role != "Admin" && currentUser.Role != "Manager")
            {
                MessageBox.Show("У вас нет прав для списания товаров!\nДоступно только администраторам и менеджерам.",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Получаем список товаров с положительным остатком
            var productsWithStock = products.Where(p => p.Stock > 0).ToList();

            if (productsWithStock.Count == 0)
            {
                MessageBox.Show("Нет товаров для списания (все товары имеют нулевой остаток).",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var writeOffWindow = new WriteOffWindow(productsWithStock, currentUser);
            writeOffWindow.Owner = this;

            if (writeOffWindow.ShowDialog() == true)
            {
                // Обновляем данные
                LoadProducts();
                LoadStock();
                LoadDashboard();
                LoadWriteOffProducts();

                MessageBox.Show("Склад обновлен после списания.", "Обновление",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Просмотр истории списаний
        private void BtnWriteOffHistory_Click(object sender, RoutedEventArgs e)
        {
            // Проверка прав доступа - только Admin и Manager могут просматривать историю
            if (currentUser.Role != "Admin" && currentUser.Role != "Manager")
            {
                MessageBox.Show("У вас нет прав для просмотра истории списаний!\nДоступно только администраторам и менеджерам.",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var historyWindow = new WriteOffHistoryWindow();
            historyWindow.Owner = this;
            historyWindow.ShowDialog();
        }

        public class ReceiptItem
        {
            public string Name { get; set; }
            public int Quantity { get; set; }
            public decimal Price { get; set; }
            public decimal Total { get; set; }
        }
    }
}