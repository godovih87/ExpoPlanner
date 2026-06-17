using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ExpoPlanner.Views
{
    public partial class ConfirmDeleteDialog : Window
    {
        private string _pavilionName;

        public ConfirmDeleteDialog(string pavilionName)
        {
            InitializeComponent();
            _pavilionName = pavilionName;
            Title = $"Удаление павильона \"{pavilionName}\"";

            txtConfirmName.TextChanged += (s, e) =>
            {
                btnDelete.IsEnabled = txtConfirmName.Text == _pavilionName;
            };
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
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
