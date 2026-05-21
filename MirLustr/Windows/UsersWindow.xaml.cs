using System;
using System.Collections.ObjectModel;
using System.Data.SQLite;
using System.Windows;

namespace MirLustr
{
    public partial class UsersWindow : Window
    {
        private User currentUser;
        private ObservableCollection<User> users = new ObservableCollection<User>();

        public UsersWindow(User user)
        {
            InitializeComponent();
            currentUser = user;
            LoadUsers();
        }

        private void LoadUsers()
        {
            try
            {
                users.Clear();
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string query = "SELECT * FROM Users ORDER BY Id";

                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            users.Add(new User
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Username = reader["Username"]?.ToString() ?? "",
                                FullName = reader["FullName"]?.ToString() ?? "",
                                Email = reader["Email"]?.ToString() ?? "",
                                Phone = reader["Phone"]?.ToString() ?? "",
                                Role = reader["Role"]?.ToString() ?? "User",
                                IsActive = reader["IsActive"] != DBNull.Value && Convert.ToInt32(reader["IsActive"]) == 1,
                                CreatedAt = reader["CreatedAt"] != DBNull.Value ? Convert.ToDateTime(reader["CreatedAt"]) : DateTime.Now,
                                LastLogin = reader["LastLogin"] != DBNull.Value ? Convert.ToDateTime(reader["LastLogin"]) : (DateTime?)null
                            });
                        }
                    }
                }
                dgUsers.ItemsSource = users;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки сотрудников: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new UserEditWindow();
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = DatabaseHelper.GetConnection())
                    {
                        connection.Open();
                        string query = @"
                            INSERT INTO Users (Username, Password, FullName, Email, Phone, Role, IsActive, CreatedAt)
                            VALUES (@Username, @Password, @FullName, @Email, @Phone, @Role, @IsActive, @CreatedAt)";

                        using (var command = new SQLiteCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@Username", dialog.Username);
                            command.Parameters.AddWithValue("@Password", dialog.Password);
                            command.Parameters.AddWithValue("@FullName", dialog.FullName);
                            command.Parameters.AddWithValue("@Email", dialog.Email ?? "");
                            command.Parameters.AddWithValue("@Phone", dialog.Phone ?? "");
                            command.Parameters.AddWithValue("@Role", dialog.Role);
                            command.Parameters.AddWithValue("@IsActive", dialog.IsActive ? 1 : 0);
                            command.Parameters.AddWithValue("@CreatedAt", DateTime.Now);
                            command.ExecuteNonQuery();
                        }
                    }
                    LoadUsers();
                    MessageBox.Show("Сотрудник успешно добавлен!", "Успех",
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
            if (dgUsers.SelectedItem is User selectedUser)
            {
                var dialog = new UserEditWindow(selectedUser);
                if (dialog.ShowDialog() == true)
                {
                    try
                    {
                        using (var connection = DatabaseHelper.GetConnection())
                        {
                            connection.Open();
                            string query = @"
                                UPDATE Users 
                                SET FullName = @FullName, Email = @Email, Phone = @Phone, 
                                    Role = @Role, IsActive = @IsActive
                                WHERE Id = @Id";

                            if (!string.IsNullOrEmpty(dialog.Password))
                            {
                                query = @"
                                    UPDATE Users 
                                    SET FullName = @FullName, Email = @Email, Phone = @Phone, 
                                        Role = @Role, IsActive = @IsActive, Password = @Password
                                    WHERE Id = @Id";
                            }

                            using (var command = new SQLiteCommand(query, connection))
                            {
                                command.Parameters.AddWithValue("@Id", selectedUser.Id);
                                command.Parameters.AddWithValue("@FullName", dialog.FullName);
                                command.Parameters.AddWithValue("@Email", dialog.Email ?? "");
                                command.Parameters.AddWithValue("@Phone", dialog.Phone ?? "");
                                command.Parameters.AddWithValue("@Role", dialog.Role);
                                command.Parameters.AddWithValue("@IsActive", dialog.IsActive ? 1 : 0);

                                if (!string.IsNullOrEmpty(dialog.Password))
                                {
                                    command.Parameters.AddWithValue("@Password", dialog.Password);
                                }

                                command.ExecuteNonQuery();
                            }
                        }
                        LoadUsers();
                        MessageBox.Show("Данные сотрудника обновлены!", "Успех",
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
                MessageBox.Show("Выберите сотрудника для редактирования", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem is User selectedUser)
            {
                if (selectedUser.Id == currentUser.Id)
                {
                    MessageBox.Show("Вы не можете удалить самого себя!", "Предупреждение",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (MessageBox.Show($"Удалить сотрудника {selectedUser.FullName}?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (var connection = DatabaseHelper.GetConnection())
                        {
                            connection.Open();
                            string query = "DELETE FROM Users WHERE Id = @Id";
                            using (var command = new SQLiteCommand(query, connection))
                            {
                                command.Parameters.AddWithValue("@Id", selectedUser.Id);
                                command.ExecuteNonQuery();
                            }
                        }
                        LoadUsers();
                        MessageBox.Show("Сотрудник удален!", "Успех",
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
                MessageBox.Show("Выберите сотрудника для удаления", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnResetPassword_Click(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem is User selectedUser)
            {
                string newPassword = "123456"; // Временный пароль

                if (MessageBox.Show($"Сбросить пароль для {selectedUser.FullName}?\nНовый пароль: {newPassword}",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (var connection = DatabaseHelper.GetConnection())
                        {
                            connection.Open();
                            string query = "UPDATE Users SET Password = @Password WHERE Id = @Id";
                            using (var command = new SQLiteCommand(query, connection))
                            {
                                command.Parameters.AddWithValue("@Password", newPassword);
                                command.Parameters.AddWithValue("@Id", selectedUser.Id);
                                command.ExecuteNonQuery();
                            }
                        }
                        MessageBox.Show($"Пароль для {selectedUser.FullName} сброшен!\nНовый пароль: {newPassword}",
                            "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка сброса пароля: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите сотрудника для сброса пароля", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}