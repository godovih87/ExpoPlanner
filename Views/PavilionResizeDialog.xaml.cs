using System.Windows;

namespace ExpoPlanner.Views
{
    public partial class PavilionResizeDialog : Window
    {
        public decimal NewWidth { get; private set; }
        public decimal NewHeight { get; private set; }

        public PavilionResizeDialog(decimal currentWidth, decimal currentHeight)
        {
            InitializeComponent();

            txtCurrentWidth.Text = $"{currentWidth} м";
            txtCurrentHeight.Text = $"{currentHeight} м";

            txtNewWidth.Text = currentWidth.ToString();
            txtNewHeight.Text = currentHeight.ToString();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (!decimal.TryParse(txtNewWidth.Text, out decimal newWidth) || newWidth <= 0)
            {
                MessageBox.Show("Введите корректную ширину (положительное число)", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtNewHeight.Text, out decimal newHeight) || newHeight <= 0)
            {
                MessageBox.Show("Введите корректную длину (положительное число)", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (newWidth < 70)
            {
                MessageBox.Show("Минимальная ширина павильона — 70 метров", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (newHeight < 40)
            {
                MessageBox.Show("Минимальная длина павильона — 40 метров", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal maxWidth = 200;
            decimal maxHeight = 150;

            if (newWidth > maxWidth)
            {
                MessageBox.Show($"Максимальная ширина павильона — {maxWidth} метров", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (newHeight > maxHeight)
            {
                MessageBox.Show($"Максимальная длина павильона — {maxHeight} метров", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            NewWidth = newWidth;
            NewHeight = newHeight;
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