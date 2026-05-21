using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.SQLite;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MirLustr
{
    public partial class SupplyWindow : Window
    {
        private User currentUser;
        private ObservableCollection<SupplyItemTemp> supplyItems = new ObservableCollection<SupplyItemTemp>();
        private List<Supplier> suppliers;
        private List<Product> products;
        private Supplier selectedSupplier;

        public SupplyWindow(User user)
        {
            InitializeComponent();
            currentUser = user;
            LoadSuppliers();
            LoadProducts();
            dpSupplyDate.SelectedDate = DateTime.Now;
        }

        private void LoadSuppliers()
        {
            try
            {
                suppliers = new List<Supplier>();
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string query = "SELECT * FROM Suppliers WHERE IsActive = 1 ORDER BY Name";

                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            suppliers.Add(new Supplier
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Name = reader["Name"]?.ToString() ?? ""
                            });
                        }
                    }
                }
                cmbSupplier.ItemsSource = suppliers;
                cmbSupplier.DisplayMemberPath = "Name";
                cmbSupplier.SelectedValuePath = "Id";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки поставщиков: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadProducts()
        {
            try
            {
                products = new List<Product>();
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string query = "SELECT Id, Article, Name, Price FROM Products WHERE IsActive = 1 ORDER BY Name";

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
                                Price = Convert.ToDecimal(reader["Price"])
                            });
                        }
                    }
                }
                cmbProduct.ItemsSource = products;
                cmbProduct.DisplayMemberPath = "Name";
                cmbProduct.SelectedValuePath = "Id";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товаров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbSupplier_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbSupplier.SelectedItem is Supplier supplier)
            {
                selectedSupplier = supplier;
            }
        }

        private void CmbProduct_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbProduct.SelectedItem is Product product)
            {
                txtPurchasePrice.Text = product.Price.ToString("F2");
            }
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9,]");
            e.Handled = regex.IsMatch(e.Text);
        }

        private void BtnAddItem_Click(object sender, RoutedEventArgs e)
        {
            if (selectedSupplier == null)
            {
                MessageBox.Show("Выберите поставщика", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (cmbProduct.SelectedItem == null)
            {
                MessageBox.Show("Выберите товар", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtPurchasePrice.Text, out decimal price) || price <= 0)
            {
                MessageBox.Show("Введите корректную цену закупки", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtQuantity.Text, out int quantity) || quantity <= 0)
            {
                MessageBox.Show("Введите корректное количество", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var product = cmbProduct.SelectedItem as Product;

            // Проверяем, есть ли уже такой товар от этого же поставщика
            var existingItem = supplyItems.FirstOrDefault(i => i.ProductId == product.Id && i.SupplierId == selectedSupplier.Id);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
                existingItem.TotalPrice = existingItem.Quantity * existingItem.PurchasePrice;
            }
            else
            {
                supplyItems.Add(new SupplyItemTemp
                {
                    ProductId = product.Id,
                    Article = product.Article,
                    ProductName = product.Name,
                    Quantity = quantity,
                    PurchasePrice = price,
                    TotalPrice = price * quantity,
                    SupplierId = selectedSupplier.Id,
                    SupplierName = selectedSupplier.Name,
                    DeliveryDate = dpSupplyDate.SelectedDate?.ToString("yyyy-MM-dd") ?? DateTime.Now.ToString("yyyy-MM-dd")
                });
            }

            UpdateSupplyItemsGrid();
            UpdateTotal();
            UpdateSupplierSummary();

            txtPurchasePrice.Text = "";
            txtQuantity.Text = "";
            cmbProduct.SelectedIndex = -1;
        }

        private void BtnRemoveItem_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var item = button?.Tag as SupplyItemTemp;
            if (item != null)
            {
                supplyItems.Remove(item);
                UpdateSupplyItemsGrid();
                UpdateTotal();
                UpdateSupplierSummary();
            }
        }

        private void UpdateSupplyItemsGrid()
        {
            dgSupplyItems.ItemsSource = null;
            dgSupplyItems.ItemsSource = supplyItems;
        }

        private void UpdateTotal()
        {
            decimal total = supplyItems.Sum(i => i.TotalPrice);
            txtTotal.Text = total.ToString("C");
            txtTotalAmount.Text = total.ToString("C");
        }

        private void UpdateSupplierSummary()
        {
            var summary = supplyItems
                .GroupBy(i => new { i.SupplierId, i.SupplierName })
                .Select(g => new
                {
                    SupplierName = g.Key.SupplierName,
                    ItemCount = g.Count(),
                    TotalAmount = g.Sum(i => i.TotalPrice)
                })
                .ToList();

            lvSupplierSummary.ItemsSource = summary;
        }

        private void BtnSaveSupply_Click(object sender, RoutedEventArgs e)
        {
            if (supplyItems.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы один товар в поставку", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal totalAmount = supplyItems.Sum(i => i.TotalPrice);
            string supplyNumber = $"SUP-{DateTime.Now:yyyyMMddHHmmss}";

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    using (var transaction = connection.BeginTransaction())
                    {
                        // Сохраняем основную поставку (БЕЗ SupplierId)
                        string insertSupply = @"
                    INSERT INTO Supplies (SupplyNumber, SupplyDate, TotalAmount, Status, Notes)
                    VALUES (@SupplyNumber, @SupplyDate, @TotalAmount, 'Completed', @Notes);
                    SELECT last_insert_rowid();";

                        int supplyId;
                        using (var command = new SQLiteCommand(insertSupply, connection))
                        {
                            command.Parameters.AddWithValue("@SupplyNumber", supplyNumber);
                            command.Parameters.AddWithValue("@SupplyDate", dpSupplyDate.SelectedDate ?? DateTime.Now);
                            command.Parameters.AddWithValue("@TotalAmount", totalAmount);
                            command.Parameters.AddWithValue("@Notes", txtNotes.Text.Trim() ?? "");
                            supplyId = Convert.ToInt32(command.ExecuteScalar());
                        }

                        // Сохраняем связи с поставщиками и позиции
                        foreach (var supplierGroup in supplyItems.GroupBy(i => i.SupplierId))
                        {
                            int supplierId = supplierGroup.Key;
                            string supplierName = supplierGroup.First().SupplierName;

                            // Сохраняем связь поставки с поставщиком
                            string insertSupplySupplier = @"
                        INSERT INTO SupplySuppliers (SupplyId, SupplierId, SupplierName)
                        VALUES (@SupplyId, @SupplierId, @SupplierName)";

                            using (var command = new SQLiteCommand(insertSupplySupplier, connection))
                            {
                                command.Parameters.AddWithValue("@SupplyId", supplyId);
                                command.Parameters.AddWithValue("@SupplierId", supplierId);
                                command.Parameters.AddWithValue("@SupplierName", supplierName);
                                command.ExecuteNonQuery();
                            }

                            // Сохраняем позиции поставки для этого поставщика
                            foreach (var item in supplierGroup)
                            {
                                string insertItem = @"
                            INSERT INTO SupplyItems (SupplyId, ProductId, Quantity, PurchasePrice, TotalPrice, SupplierId, SupplierName, DeliveryDate)
                            VALUES (@SupplyId, @ProductId, @Quantity, @PurchasePrice, @TotalPrice, @SupplierId, @SupplierName, @DeliveryDate)";

                                using (var command = new SQLiteCommand(insertItem, connection))
                                {
                                    command.Parameters.AddWithValue("@SupplyId", supplyId);
                                    command.Parameters.AddWithValue("@ProductId", item.ProductId);
                                    command.Parameters.AddWithValue("@Quantity", item.Quantity);
                                    command.Parameters.AddWithValue("@PurchasePrice", item.PurchasePrice);
                                    command.Parameters.AddWithValue("@TotalPrice", item.TotalPrice);
                                    command.Parameters.AddWithValue("@SupplierId", item.SupplierId);
                                    command.Parameters.AddWithValue("@SupplierName", item.SupplierName);
                                    command.Parameters.AddWithValue("@DeliveryDate", dpSupplyDate.SelectedDate ?? DateTime.Now);
                                    command.ExecuteNonQuery();
                                }

                                // Обновляем остаток товара и цену закупки
                                string updateProduct = @"
                            UPDATE Products 
                            SET Stock = Stock + @Quantity, 
                                PurchasePrice = @PurchasePrice,
                                UpdatedAt = CURRENT_TIMESTAMP
                            WHERE Id = @ProductId";

                                using (var command = new SQLiteCommand(updateProduct, connection))
                                {
                                    command.Parameters.AddWithValue("@Quantity", item.Quantity);
                                    command.Parameters.AddWithValue("@PurchasePrice", item.PurchasePrice);
                                    command.Parameters.AddWithValue("@ProductId", item.ProductId);
                                    command.ExecuteNonQuery();
                                }
                            }
                        }

                        transaction.Commit();
                    }
                }

                MessageBox.Show($"Поставка успешно оформлена!\nНомер поставки: {supplyNumber}\nОбщая сумма: {totalAmount:C}",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка оформления поставки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    // Временный класс для корзины поставки
    public class SupplyItemTemp
    {
        public int ProductId { get; set; }
        public string Article { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal TotalPrice { get; set; }
        public int SupplierId { get; set; }
        public string SupplierName { get; set; }
        public string DeliveryDate { get; set; }
    }
}