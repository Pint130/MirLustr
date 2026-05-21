using System;
using System.Data.SQLite;
using System.Windows;

namespace MirLustr
{
    public partial class BrandEditWindow : Window
    {
        public int BrandId { get; private set; }
        public string BrandName { get; private set; }

        public BrandEditWindow()
        {
            InitializeComponent();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Введите название бренда", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Проверяем, существует ли уже такой бренд
                    string checkQuery = "SELECT COUNT(*) FROM Brands WHERE Name = @Name";
                    using (var checkCmd = new SQLiteCommand(checkQuery, connection))
                    {
                        checkCmd.Parameters.AddWithValue("@Name", txtName.Text.Trim());
                        int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (count > 0)
                        {
                            MessageBox.Show("Бренд с таким названием уже существует!", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    // Добавляем новый бренд
                    string insertQuery = @"
                        INSERT INTO Brands (Name, Country, Description, IsActive)
                        VALUES (@Name, @Country, @Description, @IsActive);
                        SELECT last_insert_rowid();";

                    using (var command = new SQLiteCommand(insertQuery, connection))
                    {
                        command.Parameters.AddWithValue("@Name", txtName.Text.Trim());
                        command.Parameters.AddWithValue("@Country", txtCountry.Text.Trim() ?? "");
                        command.Parameters.AddWithValue("@Description", txtDescription.Text.Trim() ?? "");
                        command.Parameters.AddWithValue("@IsActive", chkIsActive.IsChecked ?? true ? 1 : 0);

                        BrandId = Convert.ToInt32(command.ExecuteScalar());
                        BrandName = txtName.Text.Trim();
                    }
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении бренда: {ex.Message}", "Ошибка",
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