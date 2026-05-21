using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;

namespace MirLustr
{
    public partial class AddStockWindow : Window
    {
        private Product product;

        public int Quantity { get; private set; }
        public decimal PurchasePrice { get; private set; }

        public AddStockWindow(Product product)
        {
            InitializeComponent();
            this.product = product;

            txtArticle.Text = product.Article;
            txtName.Text = product.Name;
            txtCurrentStock.Text = product.Stock.ToString();
            txtPurchasePrice.Text = product.PurchasePrice?.ToString("F2") ?? "0";

            txtQuantity.TextChanged += TxtQuantity_TextChanged;
            txtPurchasePrice.TextChanged += TxtPurchasePrice_TextChanged;

            UpdateTotal();
        }

        private void TxtQuantity_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateTotal();
        }

        private void TxtPurchasePrice_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateTotal();
        }

        private void UpdateTotal()
        {
            if (int.TryParse(txtQuantity.Text, out int quantity) &&
                decimal.TryParse(txtPurchasePrice.Text, out decimal price))
            {
                Quantity = quantity;
                PurchasePrice = price;
                txtTotal.Text = (quantity * price).ToString("C");
            }
            else
            {
                txtTotal.Text = "0 ₽";
            }
        }

        private void TxtQuantity_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]");
            e.Handled = regex.IsMatch(e.Text);
        }

        private void TxtPurchasePrice_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9,]");
            e.Handled = regex.IsMatch(e.Text);
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtQuantity.Text, out int quantity) && quantity > 0)
            {
                if (decimal.TryParse(txtPurchasePrice.Text, out decimal price) && price > 0)
                {
                    Quantity = quantity;
                    PurchasePrice = price;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Введите корректную цену закупки",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                MessageBox.Show("Введите корректное количество",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}