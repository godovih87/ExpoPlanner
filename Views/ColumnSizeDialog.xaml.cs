using System.Windows;

namespace ExpoPlanner.Views
{
    public partial class ColumnSizeDialog : Window
    {
        public decimal ColumnWidth { get; private set; } = 1;
        public decimal ColumnHeight { get; private set; } = 1;

        public ColumnSizeDialog()
        {
            InitializeComponent();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(txtWidth.Text, out decimal w) && w > 0 &&
                decimal.TryParse(txtHeight.Text, out decimal h) && h > 0)
            {
                ColumnWidth = w;
                ColumnHeight = h;
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show("Введите корректные положительные числа", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}