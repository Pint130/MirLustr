using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MirLustr
{
    public partial class WriteOffWindow : Window
    {
        private List<Product> products;
        private User currentUser;
        private Product selectedProduct;

        public WriteOffWindow(List<Product> products, User currentUser)
        {
            InitializeComponent();
            this.products = products.Where(p => p.Stock > 0).ToList();
            this.currentUser = currentUser;

            LoadProducts();
        }

        private void LoadProducts()
        {
            cmbProduct.ItemsSource = products;
            cmbProduct.DisplayMemberPath = "Name";
            cmbProduct.SelectedValuePath = "Id";
        }

        private void CmbProduct_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbProduct.SelectedItem is Product product)
            {
                selectedProduct = product;
                txtArticle.Text = product.Article;
                txtCurrentStock.Text = product.Stock.ToString();
            }
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]");
            e.Handled = regex.IsMatch(e.Text);
        }

        private void BtnWriteOff_Click(object sender, RoutedEventArgs e)
        {
            // Проверка выбора товара
            if (selectedProduct == null)
            {
                MessageBox.Show("Выберите товар для списания", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Проверка количества
            if (!int.TryParse(txtQuantity.Text, out int quantity) || quantity <= 0)
            {
                MessageBox.Show("Введите корректное количество для списания (больше 0)", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Проверка наличия товара на складе
            if (quantity > selectedProduct.Stock)
            {
                MessageBox.Show($"Недостаточно товара на складе!\nДоступно: {selectedProduct.Stock} шт.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Проверка выбора причины
            if (cmbReason.SelectedItem == null)
            {
                MessageBox.Show("Выберите причину списания", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string reason = (cmbReason.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";

            // Подтверждение списания
            var result = MessageBox.Show(
                $"Вы уверены, что хотите списать:\n\n" +
                $"Товар: {selectedProduct.Name} (арт. {selectedProduct.Article})\n" +
                $"Количество: {quantity} шт.\n" +
                $"Причина: {reason}\n\n" +
                $"После списания остаток составит: {selectedProduct.Stock - quantity} шт.\n\n" +
                $"Операция необратима!",
                "Подтверждение списания",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    using (var transaction = connection.BeginTransaction())
                    {
                        // Генерируем номер списания
                        string writeOffNumber = $"WO-{DateTime.Now:yyyyMMddHHmmss}";

                        // Сохраняем запись о списании
                        string insertWriteOff = @"
                    INSERT INTO WriteOffs (WriteOffNumber, ProductId, Quantity, Reason, WriteOffDate, UserId, Notes)
                    VALUES (@WriteOffNumber, @ProductId, @Quantity, @Reason, @WriteOffDate, @UserId, @Notes)";

                        using (var command = new SQLiteCommand(insertWriteOff, connection))
                        {
                            command.Parameters.AddWithValue("@WriteOffNumber", writeOffNumber);
                            command.Parameters.AddWithValue("@ProductId", selectedProduct.Id);
                            command.Parameters.AddWithValue("@Quantity", quantity);
                            command.Parameters.AddWithValue("@Reason", reason);
                            command.Parameters.AddWithValue("@WriteOffDate", DateTime.Now);
                            command.Parameters.AddWithValue("@UserId", currentUser.Id);
                            // ВОТ ЗДЕСЬ ВСТАВЛЯЕТСЯ ПРИМЕЧАНИЕ
                            command.Parameters.AddWithValue("@Notes", txtNotes.Text.Trim() ?? "");
                            command.ExecuteNonQuery();
                        }

                        // Обновляем остаток товара
                        string updateStock = "UPDATE Products SET Stock = Stock - @Quantity WHERE Id = @ProductId";
                        using (var command = new SQLiteCommand(updateStock, connection))
                        {
                            command.Parameters.AddWithValue("@Quantity", quantity);
                            command.Parameters.AddWithValue("@ProductId", selectedProduct.Id);
                            command.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                }

                MessageBox.Show(
                    $"Товар успешно списан!\n\n" +
                    $"Номер списания: WO-{DateTime.Now:yyyyMMddHHmmss}\n" +
                    $"Товар: {selectedProduct.Name}\n" +
                    $"Количество: {quantity} шт.\n" +
                    $"Причина: {reason}\n" +
                    $"Остаток после списания: {selectedProduct.Stock - quantity} шт.",
                    "Успех",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при списании товара: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}