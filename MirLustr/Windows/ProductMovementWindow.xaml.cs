using System;
using System.Collections.ObjectModel;
using System.Data.SQLite;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace MirLustr
{
    public partial class ProductMovementWindow : Window
    {
        private Product _product;

        public ProductMovementWindow(Product product)
        {
            InitializeComponent();
            _product = product;
            LoadProductInfo();
            LoadMovementData();
        }

        private void LoadProductInfo()
        {
            txtProductInfo.Text = $"{_product.Article} — {_product.Name} ({_product.Brand})";
            txtCurrentStock.Text = $"Остаток: {_product.Stock} шт.";
        }

        private void LoadMovementData(DateTime? startDate = null, DateTime? endDate = null, string filterType = "Все операции")
        {
            try
            {
                var movementItems = new ObservableCollection<MovementItemFull>();

                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Загрузка ПРИХОДА из таблиц SupplyItems + Supplies + SupplySuppliers
                    if (filterType == "Все операции" || filterType == "Приход")
                    {
                        string supplyQuery = @"
                            SELECT 
                                s.SupplyNumber,
                                s.SupplyDate,
                                si.Quantity,
                                si.PurchasePrice as UnitPrice,
                                si.TotalPrice,
                                COALESCE(ss.SupplierName, '—') as SupplierName,
                                u.FullName as Employee
                            FROM SupplyItems si
                            JOIN Supplies s ON si.SupplyId = s.Id
                            JOIN Users u ON s.Id = u.Id
                            LEFT JOIN SupplySuppliers ss ON si.SupplierId = ss.SupplierId AND si.SupplyId = ss.SupplyId
                            WHERE si.ProductId = @ProductId";

                        if (startDate.HasValue)
                            supplyQuery += " AND DATE(s.SupplyDate) >= DATE(@StartDate)";
                        if (endDate.HasValue)
                            supplyQuery += " AND DATE(s.SupplyDate) <= DATE(@EndDate)";

                        supplyQuery += " ORDER BY s.SupplyDate DESC";

                        using (var cmd = new SQLiteCommand(supplyQuery, connection))
                        {
                            cmd.Parameters.AddWithValue("@ProductId", _product.Id);
                            if (startDate.HasValue) cmd.Parameters.AddWithValue("@StartDate", startDate.Value.ToString("yyyy-MM-dd"));
                            if (endDate.HasValue) cmd.Parameters.AddWithValue("@EndDate", endDate.Value.ToString("yyyy-MM-dd"));

                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    movementItems.Add(new MovementItemFull
                                    {
                                        OperationType = "Приход",
                                        OperationColor = new SolidColorBrush(Color.FromRgb(39, 174, 96)),
                                        DocumentNumber = reader.GetString(0),
                                        OperationDate = reader.GetDateTime(1),
                                        Quantity = reader.GetInt32(2),
                                        UnitPrice = reader.GetDecimal(3),
                                        TotalPrice = reader.GetDecimal(4),
                                        Counterparty = reader.GetString(5),
                                        Employee = reader.GetString(6)
                                    });
                                }
                            }
                        }
                    }

                    // Загрузка РАСХОДА (продаж)
                    if (filterType == "Все операции" || filterType == "Расход")
                    {
                        string saleQuery = @"
                            SELECT 
                                s.SaleNumber,
                                s.SaleDate,
                                si.Quantity,
                                si.UnitPrice,
                                si.TotalPrice,
                                s.CustomerName,
                                u.FullName as SellerName
                            FROM SaleItems si
                            JOIN Sales s ON si.SaleId = s.Id
                            JOIN Users u ON s.UserId = u.Id
                            WHERE si.ProductId = @ProductId";

                        if (startDate.HasValue)
                            saleQuery += " AND DATE(s.SaleDate) >= DATE(@StartDate)";
                        if (endDate.HasValue)
                            saleQuery += " AND DATE(s.SaleDate) <= DATE(@EndDate)";

                        saleQuery += " ORDER BY s.SaleDate DESC";

                        using (var cmd = new SQLiteCommand(saleQuery, connection))
                        {
                            cmd.Parameters.AddWithValue("@ProductId", _product.Id);
                            if (startDate.HasValue) cmd.Parameters.AddWithValue("@StartDate", startDate.Value.ToString("yyyy-MM-dd"));
                            if (endDate.HasValue) cmd.Parameters.AddWithValue("@EndDate", endDate.Value.ToString("yyyy-MM-dd"));

                            using (var reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    movementItems.Add(new MovementItemFull
                                    {
                                        OperationType = "Расход",
                                        OperationColor = new SolidColorBrush(Color.FromRgb(231, 76, 60)),
                                        DocumentNumber = reader.GetString(0),
                                        OperationDate = reader.GetDateTime(1),
                                        Quantity = -reader.GetInt32(2),
                                        UnitPrice = reader.GetDecimal(3),
                                        TotalPrice = reader.GetDecimal(4),
                                        Counterparty = reader.IsDBNull(5) ? "Розничный клиент" : reader.GetString(5),
                                        Employee = reader.GetString(6)
                                    });
                                }
                            }
                        }
                    }
                }

                // Сортировка по дате
                var sorted = movementItems.OrderByDescending(m => m.OperationDate).ToList();
                dgMovement.ItemsSource = sorted;

                // Итоги
                int totalSupply = movementItems.Where(m => m.OperationType == "Приход").Sum(m => m.Quantity);
                int totalSales = movementItems.Where(m => m.OperationType == "Расход").Sum(m => -m.Quantity);
                decimal totalSum = movementItems.Sum(m => m.TotalPrice);

                txtTotalSupplied.Text = $"Поступило: {totalSupply} шт.";
                txtTotalSold.Text = $"Продано: {totalSales} шт.";
                txtTotalSummary.Text = $"Всего операций: {movementItems.Count} | Оборот: {totalSum:N2} ₽";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки движения товара: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnFilter_Click(object sender, RoutedEventArgs e)
        {
            string filterType = (cmbOperationType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Все операции";
            LoadMovementData(dpStartDate.SelectedDate, dpEndDate.SelectedDate, filterType);
        }

        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            dpStartDate.SelectedDate = null;
            dpEndDate.SelectedDate = null;
            cmbOperationType.SelectedIndex = 0;
            LoadMovementData();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}