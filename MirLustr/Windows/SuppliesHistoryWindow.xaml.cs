using System;
using System.Collections.ObjectModel;
using System.Data.SQLite;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using System.IO;
using System.Collections.Generic;
using System.Windows.Documents;
using System.Windows.Markup;

namespace MirLustr
{
    public partial class SuppliesHistoryWindow : Window
    {
        private ObservableCollection<SupplyHistoryItem> supplies = new ObservableCollection<SupplyHistoryItem>();
        private List<Supplier> suppliers;

        public SuppliesHistoryWindow()
        {
            InitializeComponent();
            LoadSuppliers();
            LoadSupplies();
        }

        private void LoadSuppliers()
        {
            try
            {
                suppliers = new List<Supplier>();
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string query = "SELECT Id, Name FROM Suppliers WHERE IsActive = 1 ORDER BY Name";

                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        suppliers.Add(new Supplier { Id = 0, Name = "Все поставщики" });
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
                cmbSupplier.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки поставщиков: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSupplies()
        {
            try
            {
                supplies.Clear();
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Сначала загружаем основные данные о поставках
                    string query = "SELECT * FROM Supplies ORDER BY SupplyDate DESC";

                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int supplyId = Convert.ToInt32(reader["Id"]);

                            // Получаем список поставщиков для этой поставки
                            string suppliersList = "";
                            string supplierQuery = "SELECT SupplierName FROM SupplySuppliers WHERE SupplyId = @SupplyId";
                            using (var supplierCmd = new SQLiteCommand(supplierQuery, connection))
                            {
                                supplierCmd.Parameters.AddWithValue("@SupplyId", supplyId);
                                using (var supplierReader = supplierCmd.ExecuteReader())
                                {
                                    var supplierNames = new List<string>();
                                    while (supplierReader.Read())
                                    {
                                        string name = supplierReader["SupplierName"]?.ToString() ?? "";
                                        if (!string.IsNullOrEmpty(name))
                                            supplierNames.Add(name);
                                    }
                                    suppliersList = string.Join(", ", supplierNames);
                                }
                            }

                            // Получаем количество позиций
                            int itemsCount = 0;
                            string countQuery = "SELECT COUNT(*) FROM SupplyItems WHERE SupplyId = @SupplyId";
                            using (var countCmd = new SQLiteCommand(countQuery, connection))
                            {
                                countCmd.Parameters.AddWithValue("@SupplyId", supplyId);
                                itemsCount = Convert.ToInt32(countCmd.ExecuteScalar());
                            }

                            supplies.Add(new SupplyHistoryItem
                            {
                                Id = supplyId,
                                SupplyNumber = reader["SupplyNumber"]?.ToString() ?? "",
                                SupplierId = 0,
                                SupplierName = "",
                                SuppliersList = suppliersList,
                                SupplyDate = Convert.ToDateTime(reader["SupplyDate"]),
                                TotalAmount = Convert.ToDecimal(reader["TotalAmount"]),
                                Status = reader["Status"]?.ToString() ?? "",
                                Notes = reader["Notes"] != DBNull.Value ? reader["Notes"].ToString() : "",
                                ItemsCount = itemsCount
                            });
                        }
                    }
                }
                dgSupplies.ItemsSource = supplies;
                UpdateStatistics();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки поставок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateStatistics()
        {
            var filtered = GetFilteredData();

            txtTotalSupplies.Text = filtered.Count().ToString();
            txtTotalAmount.Text = filtered.Sum(s => s.TotalAmount).ToString("C");
            txtAverageAmount.Text = filtered.Any() ? (filtered.Average(s => s.TotalAmount)).ToString("C") : "0 ₽";
            txtSuppliersCount.Text = filtered.Select(s => s.SupplierId).Distinct().Count().ToString();
        }

        private IEnumerable<SupplyHistoryItem> GetFilteredData()
        {
            var filtered = supplies.AsEnumerable();

            if (dpStartDate.SelectedDate.HasValue)
                filtered = filtered.Where(s => s.SupplyDate.Date >= dpStartDate.SelectedDate.Value.Date);
            if (dpEndDate.SelectedDate.HasValue)
                filtered = filtered.Where(s => s.SupplyDate.Date <= dpEndDate.SelectedDate.Value.Date);

            if (cmbSupplier.SelectedItem is Supplier selectedSupplier && selectedSupplier.Id > 0)
                filtered = filtered.Where(s => s.SupplierId == selectedSupplier.Id);

            string status = (cmbStatus.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (status != "Все" && !string.IsNullOrEmpty(status))
                filtered = filtered.Where(s => s.Status == status);

            return filtered;
        }

        private void ApplyFilters()
        {
            var filtered = GetFilteredData();
            dgSupplies.ItemsSource = filtered.ToList();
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
            cmbSupplier.SelectedIndex = 0;
            cmbStatus.SelectedIndex = 0;
            dgSupplies.ItemsSource = supplies;
            UpdateStatistics();
        }

        private void DgSupplies_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgSupplies.SelectedItem is SupplyHistoryItem selectedSupply)
            {
                LoadSupplyDetails(selectedSupply.Id);
                borderDetails.Visibility = Visibility.Visible;
            }
            else
            {
                borderDetails.Visibility = Visibility.Collapsed;
            }
        }

        private void LoadSupplyDetails(int supplyId)
        {
            try
            {
                var items = new ObservableCollection<SupplyItemDetail>();
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string query = @"
                        SELECT si.*, p.Article, p.Name as ProductName
                        FROM SupplyItems si
                        JOIN Products p ON si.ProductId = p.Id
                        WHERE si.SupplyId = @SupplyId";

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@SupplyId", supplyId);
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                items.Add(new SupplyItemDetail
                                {
                                    Article = reader["Article"]?.ToString() ?? "",
                                    ProductName = reader["ProductName"]?.ToString() ?? "",
                                    Quantity = Convert.ToInt32(reader["Quantity"]),
                                    PurchasePrice = Convert.ToDecimal(reader["PurchasePrice"]),
                                    TotalPrice = Convert.ToDecimal(reader["TotalPrice"])
                                });
                            }
                        }
                    }
                }
                dgSupplyItems.ItemsSource = items;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки деталей: {ex.Message}");
            }
        }

        private void BtnCloseDetails_Click(object sender, RoutedEventArgs e)
        {
            borderDetails.Visibility = Visibility.Collapsed;
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var saveDialog = new SaveFileDialog
                {
                    Filter = "CSV файлы (*.csv)|*.csv",
                    DefaultExt = ".csv",
                    FileName = $"История_поставок_{DateTime.Now:yyyyMMdd_HHmmss}"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    var data = GetFilteredData();
                    var sb = new StringBuilder();

                    // Заголовки
                    sb.AppendLine("№ поставки;Дата;Поставщик;Сумма;Статус;Примечание;Кол-во позиций");

                    // Данные
                    foreach (var item in data)
                    {
                        sb.AppendLine($"{item.SupplyNumber};{item.SupplyDate:dd.MM.yyyy};{item.SupplierName};" +
                            $"{item.TotalAmount:F2};{item.Status};{item.Notes};{item.ItemsCount}");
                    }

                    // Итоги
                    sb.AppendLine();
                    sb.AppendLine("ИТОГИ;;;");
                    sb.AppendLine($"Всего поставок;{data.Count()};;");
                    sb.AppendLine($"Общая сумма;{data.Sum(s => s.TotalAmount):F2};;");
                    sb.AppendLine($"Средняя сумма;{(data.Any() ? data.Average(s => s.TotalAmount).ToString("F2") : "0")};;");
                    sb.AppendLine($"Количество поставщиков;{data.Select(s => s.SupplierId).Distinct().Count()};;");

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

        private void BtnPrint_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var printDialog = new PrintDialog();
                if (printDialog.ShowDialog() == true)
                {
                    // Создаем FixedDocument для печати
                    var document = new FixedDocument();
                    var pageContent = new PageContent();
                    var fixedPage = new FixedPage();

                    // Создаем контейнер для печати
                    var printGrid = new Grid { Width = 800, Margin = new Thickness(50) };
                    printGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    printGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                    // Заголовок
                    var titleBlock = new TextBlock
                    {
                        Text = $"Отчет по поставкам - {DateTime.Now:dd.MM.yyyy HH:mm:ss}",
                        FontSize = 18,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 0, 0, 20)
                    };
                    Grid.SetRow(titleBlock, 0);
                    printGrid.Children.Add(titleBlock);

                    // Статистика
                    var statsGrid = new Grid();
                    statsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    statsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    statsGrid.RowDefinitions.Add(new RowDefinition());
                    statsGrid.RowDefinitions.Add(new RowDefinition());

                    var data = GetFilteredData();
                    statsGrid.Children.Add(new TextBlock { Text = $"Всего поставок: {data.Count()}", Margin = new Thickness(10) });
                    Grid.SetRow(statsGrid.Children[statsGrid.Children.Count - 1], 0);
                    Grid.SetColumn(statsGrid.Children[statsGrid.Children.Count - 1], 0);

                    statsGrid.Children.Add(new TextBlock { Text = $"Общая сумма: {data.Sum(s => s.TotalAmount):C}", Margin = new Thickness(10) });
                    Grid.SetRow(statsGrid.Children[statsGrid.Children.Count - 1], 0);
                    Grid.SetColumn(statsGrid.Children[statsGrid.Children.Count - 1], 1);

                    statsGrid.Children.Add(new TextBlock { Text = $"Средняя сумма: {(data.Any() ? data.Average(s => s.TotalAmount).ToString("C") : "0")}", Margin = new Thickness(10) });
                    Grid.SetRow(statsGrid.Children[statsGrid.Children.Count - 1], 1);
                    Grid.SetColumn(statsGrid.Children[statsGrid.Children.Count - 1], 0);

                    statsGrid.Children.Add(new TextBlock { Text = $"Поставщиков: {data.Select(s => s.SupplierId).Distinct().Count()}", Margin = new Thickness(10) });
                    Grid.SetRow(statsGrid.Children[statsGrid.Children.Count - 1], 1);
                    Grid.SetColumn(statsGrid.Children[statsGrid.Children.Count - 1], 1);

                    Grid.SetRow(statsGrid, 1);
                    printGrid.Children.Add(statsGrid);

                    fixedPage.Children.Add(printGrid);
                    ((IAddChild)pageContent).AddChild(fixedPage);
                    document.Pages.Add(pageContent);

                    printDialog.PrintDocument(document.DocumentPaginator, "Отчет по поставкам");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка печати: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class SupplyHistoryItem
    {
        public int Id { get; set; }
        public string SupplyNumber { get; set; }
        public int SupplierId { get; set; }
        public string SupplierName { get; set; }
        public DateTime SupplyDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; }
        public string Notes { get; set; }
        public int ItemsCount { get; set; }
        public string SuppliersList { get; set; }
    }
}