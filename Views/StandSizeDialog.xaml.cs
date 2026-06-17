using System.Windows;

namespace ExpoPlanner.Views
{
    public partial class StandSizeDialog : Window
    {
        public decimal StandWidth { get; private set; } = 2;
        public decimal StandHeight { get; private set; } = 2;

        public StandSizeDialog()
        {
            InitializeComponent();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(txtWidth.Text, out decimal w) && w > 0 &&
                decimal.TryParse(txtHeight.Text, out decimal h) && h > 0)
            {
                StandWidth = w;
                StandHeight = h;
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