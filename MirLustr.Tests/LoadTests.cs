using NUnit.Framework;
using MirLustr;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Diagnostics;
using System.Linq;

namespace MirLustr.Tests
{
    [TestFixture]
    public class LoadTests
    {
        // LT-01: Открытие каталога с 10 000 товаров
        [Test, Order(1)]
        public void LT_01_OpenCatalogWithManyProducts()
        {
            Console.WriteLine("[LT-01] Открытие вкладки «Каталог товаров» с 10 000 записей...");

            var stopwatch = Stopwatch.StartNew();
            var products = new List<Product>();

            using (var connection = DatabaseHelper.GetConnection())
            {
                connection.Open();
                string query = "SELECT * FROM Products WHERE IsActive = 1 ORDER BY Name LIMIT 10000";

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
                            Price = Convert.ToDecimal(reader["Price"]),
                            Stock = Convert.ToInt32(reader["Stock"])
                        });
                    }
                }
            }

            stopwatch.Stop();
            double actualTime = stopwatch.Elapsed.TotalSeconds;

            Console.WriteLine($"  Загружено товаров: {products.Count}");
            Console.WriteLine($"  Фактическое время: {actualTime:F2} секунд");
            Assert.That(actualTime, Is.LessThanOrEqualTo(3.0), $"Время загрузки ({actualTime:F2} сек) превышает 3 секунды");
        }

        // LT-02: Поиск товара по названию среди 10 000 записей
        [Test, Order(2)]
        public void LT_02_SearchProductByName()
        {
            Console.WriteLine("[LT-02] Поиск товара по названию среди 10 000 записей...");

            var stopwatch = Stopwatch.StartNew();
            var searchResults = new List<Product>();

            using (var connection = DatabaseHelper.GetConnection())
            {
                connection.Open();
                string query = "SELECT * FROM Products WHERE Name LIKE '%Люстра%' LIMIT 10000";

                using (var command = new SQLiteCommand(query, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        searchResults.Add(new Product
                        {
                            Id = Convert.ToInt32(reader["Id"]),
                            Name = reader["Name"]?.ToString() ?? ""
                        });
                    }
                }
            }

            stopwatch.Stop();
            double actualTime = stopwatch.Elapsed.TotalSeconds;

            Console.WriteLine($"  Найдено товаров: {searchResults.Count}");
            Console.WriteLine($"  Фактическое время: {actualTime:F2} секунд");
            Assert.That(actualTime, Is.LessThanOrEqualTo(2.0), $"Время поиска ({actualTime:F2} сек) превышает 2 секунды");
        }

        // LT-03: Фильтрация товаров по бренду среди 10 000 записей
        [Test, Order(3)]
        public void LT_03_FilterProductsByBrand()
        {
            Console.WriteLine("[LT-03] Фильтрация товаров по бренду «Ecola» среди 10 000 записей...");

            var stopwatch = Stopwatch.StartNew();
            var filteredProducts = new List<Product>();

            using (var connection = DatabaseHelper.GetConnection())
            {
                connection.Open();
                string query = "SELECT * FROM Products WHERE Brand = 'Ecola' LIMIT 10000";

                using (var command = new SQLiteCommand(query, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        filteredProducts.Add(new Product
                        {
                            Id = Convert.ToInt32(reader["Id"]),
                            Name = reader["Name"]?.ToString() ?? "",
                            Brand = reader["Brand"]?.ToString() ?? ""
                        });
                    }
                }
            }

            stopwatch.Stop();
            double actualTime = stopwatch.Elapsed.TotalSeconds;

            Console.WriteLine($"  Отфильтровано товаров: {filteredProducts.Count}");
            Console.WriteLine($"  Фактическое время: {actualTime:F2} секунд");
            Assert.That(actualTime, Is.LessThanOrEqualTo(2.0), $"Время фильтрации ({actualTime:F2} сек) превышает 2 секунды");
        }
    }
}
    
