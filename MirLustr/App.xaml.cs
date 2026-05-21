using System.Globalization;
using System.Threading;
using System.Windows;

namespace MirLustr
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Устанавливаем русскую культуру
            Thread.CurrentThread.CurrentCulture = new CultureInfo("ru-RU");
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("ru-RU");

            // Инициализация базы данных
            DatabaseHelper.InitializeDatabase();

            // Диагностика базы данных (вывод в окно Output Visual Studio)
            DatabaseHelper.DiagnoseDatabase();

            // Запуск окна авторизации
            var loginWindow = new LoginWindow();
            loginWindow.Show();
        }
    }
}