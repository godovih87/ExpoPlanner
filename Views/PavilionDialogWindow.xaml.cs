using System.Windows;

namespace ExpoPlanner.Views
{
    public partial class PavilionDialogWindow : Window
    {
        public string PavilionName => txtName.Text;
        public decimal PavilionWidth => decimal.TryParse(txtWidth.Text, out var w) ? w : 20;
        public decimal PavilionHeight => decimal.TryParse(txtHeight.Text, out var h) ? h : 15;

        public PavilionDialogWindow()
        {
            InitializeComponent();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Введите название павильона", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtWidth.Text, out decimal w) || w <= 0)
            {
                MessageBox.Show("Введите корректную ширину (положительное число)", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtHeight.Text, out decimal h) || h <= 0)
            {
                MessageBox.Show("Введите корректную высоту (положительное число)", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (w < 70)
            {
                MessageBox.Show("Минимальная ширина павильона — 70 метров", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (h < 40)
            {
                MessageBox.Show("Минимальная длина павильона — 40 метров", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal maxWidth = 200;
            decimal maxHeight = 150;

            if (w > maxWidth)
            {
                MessageBox.Show($"Максимальная ширина павильона — {maxWidth} метров", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (h > maxHeight)
            {
                MessageBox.Show($"Максимальная длина павильона — {maxHeight} метров", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}