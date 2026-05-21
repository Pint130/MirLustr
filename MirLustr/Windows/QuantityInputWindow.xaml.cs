using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;

namespace MirLustr
{
    public partial class QuantityInputWindow : Window
    {
        public int Quantity { get; private set; }
        private Product product;

        public QuantityInputWindow(Product product)
        {
            InitializeComponent();
            this.product = product;

            txtProductName.Text = product.Name;
            txtPrice.Text = product.Price.ToString("C");
            txtStock.Text = product.Stock.ToString();
            txtMaxStock.Text = $"Макс. {product.Stock} шт.";
        }

        private void TxtQuantity_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]");
            e.Handled = regex.IsMatch(e.Text);
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtQuantity.Text, out int quantity))
            {
                if (quantity > 0 && quantity <= product.Stock)
                {
                    Quantity = quantity;
                    DialogResult = true;
                    Close();
                }
                else if (quantity <= 0)
                {
                    MessageBox.Show("Количество должно быть больше 0", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                else
                {
                    MessageBox.Show($"Доступно только {product.Stock} шт.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                MessageBox.Show("Введите корректное количество", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}