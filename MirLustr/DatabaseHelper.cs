using System;
using System.Data.SQLite;
using System.IO;
using System.Reflection;

namespace MirLustr
{
    public class DatabaseHelper
    {
        private static string dbPath;
        private static string connectionString;

        static DatabaseHelper()
        {
            // Указываем путь к вашей существующей базе данных
            // Используем полный путь к вашему файлу
            dbPath = @"C:\Users\gm260\Desktop\MirLustr\MirLustr.db";
            connectionString = $"Data Source={dbPath};Version=3;";
        }

        public static void InitializeDatabase()
        {
            // Проверяем наличие базы данных
            if (!File.Exists(dbPath))
            {
                throw new FileNotFoundException($"Файл базы данных не найден: {dbPath}\nУбедитесь, что файл существует по указанному пути");
            }

            // Проверяем наличие таблиц
            DiagnoseDatabase();
        }

        public static SQLiteConnection GetConnection()
        {
            return new SQLiteConnection(connectionString);
        }

        public static void DiagnoseDatabase()
        {
            try
            {
                using (var connection = new SQLiteConnection(connectionString))
                {
                    connection.Open();
                    System.Diagnostics.Debug.WriteLine($"База данных подключена: {dbPath}");

                    string query = "SELECT name FROM sqlite_master WHERE type='table';";
                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        System.Diagnostics.Debug.WriteLine("Существующие таблицы:");
                        bool hasTables = false;
                        while (reader.Read())
                        {
                            hasTables = true;
                            System.Diagnostics.Debug.WriteLine($"- {reader.GetString(0)}");
                        }

                        if (!hasTables)
                        {
                            System.Diagnostics.Debug.WriteLine("Таблицы не найдены!");
                        }
                    }

                    // Проверяем количество пользователей
                    try
                    {
                        string countUsers = "SELECT COUNT(*) FROM Users";
                        using (var command = new SQLiteCommand(countUsers, connection))
                        {
                            int userCount = Convert.ToInt32(command.ExecuteScalar());
                            System.Diagnostics.Debug.WriteLine($"Пользователей в БД: {userCount}");
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Ошибка при проверке Users: {ex.Message}");
                    }

                    // Проверяем количество товаров
                    try
                    {
                        string countProducts = "SELECT COUNT(*) FROM Products";
                        using (var command = new SQLiteCommand(countProducts, connection))
                        {
                            int productCount = Convert.ToInt32(command.ExecuteScalar());
                            System.Diagnostics.Debug.WriteLine($"Товаров в БД: {productCount}");
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Ошибка при проверке Products: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка диагностики: {ex.Message}");
                throw;
            }
        }
    }
}