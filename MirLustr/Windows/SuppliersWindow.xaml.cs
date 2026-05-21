using System;
using System.Collections.ObjectModel;
using System.Data.SQLite;
using System.Windows;

namespace MirLustr
{
    public partial class SuppliersWindow : Window
    {
        private ObservableCollection<Supplier> suppliers = new ObservableCollection<Supplier>();

        public SuppliersWindow()
        {
            InitializeComponent();
            LoadSuppliers();
        }

        private void LoadSuppliers()
        {
            try
            {
                suppliers.Clear();
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string query = "SELECT * FROM Suppliers ORDER BY Name";

                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            suppliers.Add(new Supplier
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Name = reader["Name"]?.ToString() ?? "",
                                ContactPerson = reader["ContactPerson"]?.ToString() ?? "",
                                Phone = reader["Phone"]?.ToString() ?? "",
                                Email = reader["Email"]?.ToString() ?? "",
                                Address = reader["Address"]?.ToString() ?? "",
                                IsActive = reader["IsActive"] != DBNull.Value && Convert.ToInt32(reader["IsActive"]) == 1
                            });
                        }
                    }
                }
                dgSuppliers.ItemsSource = suppliers;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки поставщиков: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SupplierEditWindow();
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = DatabaseHelper.GetConnection())
                    {
                        connection.Open();
                        string query = @"
                            INSERT INTO Suppliers (Name, ContactPerson, Phone, Email, Address, IsActive)
                            VALUES (@Name, @ContactPerson, @Phone, @Email, @Address, @IsActive)";

                        using (var command = new SQLiteCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@Name", dialog.Supplier.Name);
                            command.Parameters.AddWithValue("@ContactPerson", dialog.Supplier.ContactPerson ?? "");
                            command.Parameters.AddWithValue("@Phone", dialog.Supplier.Phone ?? "");
                            command.Parameters.AddWithValue("@Email", dialog.Supplier.Email ?? "");
                            command.Parameters.AddWithValue("@Address", dialog.Supplier.Address ?? "");
                            command.Parameters.AddWithValue("@IsActive", dialog.Supplier.IsActive ? 1 : 0);
                            command.ExecuteNonQuery();
                        }
                    }
                    LoadSuppliers();
                    MessageBox.Show("Поставщик успешно добавлен!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка добавления: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgSuppliers.SelectedItem is Supplier selectedSupplier)
            {
                var dialog = new SupplierEditWindow(selectedSupplier);
                if (dialog.ShowDialog() == true)
                {
                    try
                    {
                        using (var connection = DatabaseHelper.GetConnection())
                        {
                            connection.Open();
                            string query = @"
                                UPDATE Suppliers 
                                SET Name = @Name, ContactPerson = @ContactPerson, Phone = @Phone, 
                                    Email = @Email, Address = @Address, IsActive = @IsActive
                                WHERE Id = @Id";

                            using (var command = new SQLiteCommand(query, connection))
                            {
                                command.Parameters.AddWithValue("@Id", selectedSupplier.Id);
                                command.Parameters.AddWithValue("@Name", dialog.Supplier.Name);
                                command.Parameters.AddWithValue("@ContactPerson", dialog.Supplier.ContactPerson ?? "");
                                command.Parameters.AddWithValue("@Phone", dialog.Supplier.Phone ?? "");
                                command.Parameters.AddWithValue("@Email", dialog.Supplier.Email ?? "");
                                command.Parameters.AddWithValue("@Address", dialog.Supplier.Address ?? "");
                                command.Parameters.AddWithValue("@IsActive", dialog.Supplier.IsActive ? 1 : 0);
                                command.ExecuteNonQuery();
                            }
                        }
                        LoadSuppliers();
                        MessageBox.Show("Данные поставщика обновлены!", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка обновления: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите поставщика для редактирования", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgSuppliers.SelectedItem is Supplier selectedSupplier)
            {
                // Проверяем, есть ли поставки у этого поставщика (через таблицу SupplySuppliers)
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    // Проверяем в таблице SupplySuppliers
                    string checkQuery = "SELECT COUNT(*) FROM SupplySuppliers WHERE SupplierId = @SupplierId";
                    using (var command = new SQLiteCommand(checkQuery, connection))
                    {
                        command.Parameters.AddWithValue("@SupplierId", selectedSupplier.Id);
                        int supplyCount = Convert.ToInt32(command.ExecuteScalar());

                        if (supplyCount > 0)
                        {
                            MessageBox.Show($"Невозможно удалить поставщика!\nУ него есть {supplyCount} поставок.\nСначала удалите или переназначьте поставки.",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    // Также проверяем в таблице SupplyItems (на случай, если есть прямые ссылки)
                    string checkQuery2 = "SELECT COUNT(*) FROM SupplyItems WHERE SupplierId = @SupplierId";
                    using (var command = new SQLiteCommand(checkQuery2, connection))
                    {
                        command.Parameters.AddWithValue("@SupplierId", selectedSupplier.Id);
                        int itemCount = Convert.ToInt32(command.ExecuteScalar());

                        if (itemCount > 0)
                        {
                            MessageBox.Show($"Невозможно удалить поставщика!\nУ него есть {itemCount} товарных позиций в поставках.\nСначала удалите или переназначьте поставки.",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }
                }

                if (MessageBox.Show($"Удалить поставщика {selectedSupplier.Name}?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (var connection = DatabaseHelper.GetConnection())
                        {
                            connection.Open();
                            string query = "DELETE FROM Suppliers WHERE Id = @Id";
                            using (var command = new SQLiteCommand(query, connection))
                            {
                                command.Parameters.AddWithValue("@Id", selectedSupplier.Id);
                                command.ExecuteNonQuery();
                            }
                        }
                        LoadSuppliers();
                        MessageBox.Show("Поставщик удален!", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка удаления: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите поставщика для удаления", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}