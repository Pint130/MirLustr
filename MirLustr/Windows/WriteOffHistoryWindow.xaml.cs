using System;
using System.Collections.ObjectModel;
using System.Data.SQLite;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using System.IO;

namespace MirLustr
{
    public partial class WriteOffHistoryWindow : Window
    {
        private ObservableCollection<WriteOff> writeOffs = new ObservableCollection<WriteOff>();

        public WriteOffHistoryWindow()
        {
            InitializeComponent();
            LoadWriteOffs();
        }

        private void LoadWriteOffs()
        {
            try
            {
                writeOffs.Clear();
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string query = @"
                        SELECT w.*, p.Name as ProductName, p.Article, u.FullName as UserName
                        FROM WriteOffs w
                        LEFT JOIN Products p ON w.ProductId = p.Id
                        LEFT JOIN Users u ON w.UserId = u.Id
                        ORDER BY w.WriteOffDate DESC";

                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            writeOffs.Add(new WriteOff
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                WriteOffNumber = reader["WriteOffNumber"]?.ToString() ?? "",
                                ProductId = Convert.ToInt32(reader["ProductId"]),
                                ProductName = reader["ProductName"]?.ToString() ?? "",
                                Article = reader["Article"]?.ToString() ?? "",
                                Quantity = Convert.ToInt32(reader["Quantity"]),
                                Reason = reader["Reason"]?.ToString() ?? "",
                                WriteOffDate = Convert.ToDateTime(reader["WriteOffDate"]),
                                UserId = Convert.ToInt32(reader["UserId"]),
                                UserName = reader["UserName"]?.ToString() ?? "",
                                Notes = reader["Notes"]?.ToString() ?? ""
                            });
                        }
                    }
                }
                dgWriteOffs.ItemsSource = writeOffs;
                UpdateStatistics();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки истории списаний: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateStatistics()
        {
            var filtered = GetFilteredData();

            txtTotalCount.Text = $"Всего списаний: {filtered.Count}";
            txtTotalQuantity.Text = $"Всего товаров: {filtered.Sum(w => w.Quantity)} шт.";

            var byReason = filtered.GroupBy(w => w.Reason)
                .Select(g => $"{g.Key}: {g.Sum(w => w.Quantity)} шт.")
                .Take(3);

            txtByReason.Text = $"По причинам: {string.Join(", ", byReason)}";
            if (filtered.GroupBy(w => w.Reason).Count() > 3)
                txtByReason.Text += "...";
        }

        private ObservableCollection<WriteOff> GetFilteredData()
        {
            var filtered = new ObservableCollection<WriteOff>(writeOffs);

            // Фильтр по дате
            if (dpStartDate.SelectedDate.HasValue)
            {
                filtered = new ObservableCollection<WriteOff>(
                    filtered.Where(w => w.WriteOffDate.Date >= dpStartDate.SelectedDate.Value.Date));
            }
            if (dpEndDate.SelectedDate.HasValue)
            {
                filtered = new ObservableCollection<WriteOff>(
                    filtered.Where(w => w.WriteOffDate.Date <= dpEndDate.SelectedDate.Value.Date));
            }

            // Фильтр по причине
            string reason = (cmbReason.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (reason != "Все причины")
            {
                filtered = new ObservableCollection<WriteOff>(
                    filtered.Where(w => w.Reason == reason));
            }

            // Фильтр по товару
            string searchText = txtSearchProduct.Text?.Trim();
            if (!string.IsNullOrEmpty(searchText) && searchText != "Поиск по названию или артикулу...")
            {
                filtered = new ObservableCollection<WriteOff>(
                    filtered.Where(w => w.ProductName.ToLower().Contains(searchText.ToLower()) ||
                                        w.Article.ToLower().Contains(searchText.ToLower())));
            }

            return filtered;
        }

        private void ApplyFilters()
        {
            var filtered = GetFilteredData();
            dgWriteOffs.ItemsSource = filtered;
            UpdateStatistics();
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            dpStartDate.SelectedDate = null;
            dpEndDate.SelectedDate = null;
            cmbReason.SelectedIndex = 0;
            txtSearchProduct.Text = "";
            dgWriteOffs.ItemsSource = writeOffs;
            UpdateStatistics();
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadWriteOffs();
            BtnReset_Click(sender, e);
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var saveDialog = new SaveFileDialog
                {
                    Filter = "CSV файлы (*.csv)|*.csv",
                    DefaultExt = ".csv",
                    FileName = $"История_списаний_{DateTime.Now:yyyyMMdd_HHmmss}"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    var data = GetFilteredData();
                    var sb = new StringBuilder();

                    // Заголовки
                    sb.AppendLine("№ списания;Дата;Товар;Артикул;Количество;Причина;Сотрудник;Примечание");

                    // Данные
                    foreach (var item in data)
                    {
                        sb.AppendLine($"{item.WriteOffNumber};{item.WriteOffDate:dd.MM.yyyy HH:mm};{item.ProductName};" +
                            $"{item.Article};{item.Quantity};{item.Reason};{item.UserName};{item.Notes}");
                    }

                    // Итоги
                    sb.AppendLine();
                    sb.AppendLine($"Всего списаний;{data.Count};;;Всего товаров;{data.Sum(w => w.Quantity)};;");

                    File.WriteAllText(saveDialog.FileName, sb.ToString(), Encoding.UTF8);

                    MessageBox.Show($"Экспорт завершен!\nФайл сохранен: {saveDialog.FileName}",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class WriteOff
    {
        public int Id { get; set; }
        public string WriteOffNumber { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string Article { get; set; }
        public int Quantity { get; set; }
        public string Reason { get; set; }
        public DateTime WriteOffDate { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; }
        public string Notes { get; set; }
    }
}