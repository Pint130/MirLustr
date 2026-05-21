using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;

namespace MirLustr
{
    public partial class DiscountWindow : Window
    {
        public decimal DiscountPercent { get; private set; }

        public DiscountWindow()
        {
            InitializeComponent();
            sliderDiscount.ValueChanged += SliderDiscount_ValueChanged;
        }

        private void SliderDiscount_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            int value = (int)Math.Round(sliderDiscount.Value);
            txtDiscountValue.Text = $"{value}%";
            txtDiscount.Text = value.ToString();
        }

        private void TxtDiscount_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]+");
            e.Handled = regex.IsMatch(e.Text);
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtDiscount.Text, out int discount))
            {
                if (discount >= 0 && discount <= 100)
                {
                    DiscountPercent = discount;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Скидка должна быть от 0 до 100 процентов",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                MessageBox.Show("Введите корректное число",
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