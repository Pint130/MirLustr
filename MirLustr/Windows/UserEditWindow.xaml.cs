using System;
using System.Windows;
using System.Windows.Controls;

namespace MirLustr
{
    public partial class UserEditWindow : Window
    {
        public string Username { get; private set; }
        public string Password { get; private set; }
        public string FullName { get; private set; }
        public string Email { get; private set; }
        public string Phone { get; private set; }
        public string Role { get; private set; }
        public bool IsActive { get; private set; }

        private bool isEditMode = false;

        public UserEditWindow(User user = null)
        {
            InitializeComponent();

            if (user != null)
            {
                isEditMode = true;
                Title = "Редактирование сотрудника";
                txtUsername.Text = user.Username;
                txtUsername.IsEnabled = false; // Логин нельзя менять
                txtFullName.Text = user.FullName;
                txtEmail.Text = user.Email;
                txtPhone.Text = user.Phone;

                foreach (ComboBoxItem item in cmbRole.Items)
                {
                    if (item.Content.ToString() == user.Role)
                    {
                        cmbRole.SelectedItem = item;
                        break;
                    }
                }

                chkIsActive.IsChecked = user.IsActive;
                txtPassword.Visibility = Visibility.Collapsed;
                // Создаем текстовое поле для пароля
                var passwordHint = new System.Windows.Controls.TextBlock
                {
                    Text = "Оставьте пустым, чтобы не менять пароль",
                    FontSize = 10,
                    Foreground = System.Windows.Media.Brushes.Gray,
                    Margin = new Thickness(5, 0, 0, 0)
                };
                var grid = txtPassword.Parent as System.Windows.Controls.Grid;
                if (grid != null)
                {
                    grid.Children.Add(passwordHint);
                    System.Windows.Controls.Grid.SetRow(passwordHint, 1);
                    System.Windows.Controls.Grid.SetColumn(passwordHint, 1);
                }
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUsername.Text))
            {
                MessageBox.Show("Введите логин", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!isEditMode && string.IsNullOrWhiteSpace(txtPassword.Password))
            {
                MessageBox.Show("Введите пароль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Введите ФИО", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Username = txtUsername.Text.Trim();
            Password = txtPassword.Password;
            FullName = txtFullName.Text.Trim();
            Email = txtEmail.Text.Trim();
            Phone = txtPhone.Text.Trim();
            Role = (cmbRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "User";
            IsActive = chkIsActive.IsChecked ?? true;

            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}