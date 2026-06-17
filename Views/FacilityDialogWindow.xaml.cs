using System.Windows;
using System.Windows.Controls;

namespace ExpoPlanner.Views
{
    public partial class FacilityDialogWindow : Window
    {
        public string ElementName => txtName.Text;
        public decimal ElementWidth => decimal.TryParse(txtWidth.Text, out var w) ? w : 2;
        public decimal ElementHeight => decimal.TryParse(txtHeight.Text, out var h) ? h : 2;
        public string ElementColor => (cmbColor.SelectedItem as ComboBoxItem)?.Tag.ToString() ?? "#3498DB";

        public FacilityDialogWindow()
        {
            InitializeComponent();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Введите название элемента", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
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