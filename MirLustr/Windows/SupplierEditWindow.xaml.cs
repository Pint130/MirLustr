using System;
using System.Windows;

namespace MirLustr
{
    public partial class SupplierEditWindow : Window
    {
        public Supplier Supplier { get; private set; }

        public SupplierEditWindow(Supplier supplier = null)
        {
            InitializeComponent();

            if (supplier != null)
            {
                Title = "Редактирование поставщика";
                LoadSupplierData(supplier);
            }
            else
            {
                Title = "Добавление поставщика";
            }
        }

        private void LoadSupplierData(Supplier supplier)
        {
            txtName.Text = supplier.Name;
            txtContactPerson.Text = supplier.ContactPerson;
            txtPhone.Text = supplier.Phone;
            txtEmail.Text = supplier.Email;
            txtAddress.Text = supplier.Address;
            chkIsActive.IsChecked = supplier.IsActive;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Введите наименование поставщика", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Supplier = new Supplier
            {
                Id = 0,
                Name = txtName.Text.Trim(),
                ContactPerson = txtContactPerson.Text.Trim(),
                Phone = txtPhone.Text.Trim(),
                Email = txtEmail.Text.Trim(),
                Address = txtAddress.Text.Trim(),
                IsActive = chkIsActive.IsChecked ?? true
            };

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