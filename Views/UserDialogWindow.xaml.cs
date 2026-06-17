using System.Windows;
using System.Windows.Controls;
using ExpoPlanner.Models;

namespace ExpoPlanner.Views
{
    public partial class UserDialogWindow : Window
    {
        private User _editingUser;

        public string UserLogin => txtLogin.Text;
        public string UserPassword => txtPassword.Password;
        public string UserFullName => txtFullName.Text;
        public string UserRole => (cmbRole.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Manager";
        public bool UserIsActive => chkActive.IsChecked == true;

        public UserDialogWindow(User user)
        {
            InitializeComponent();
            _editingUser = user;

            if (user != null)
            {
                Title = "Редактирование пользователя";
                txtLogin.Text = user.Login;
                txtFullName.Text = user.FullName;
                chkActive.IsChecked = user.IsActive;

                foreach (ComboBoxItem item in cmbRole.Items)
                {
                    if (item.Content.ToString() == user.Role)
                    {
                        cmbRole.SelectedItem = item;
                        break;
                    }
                }
            }
            else
            {
                Title = "Новый пользователь";
                chkActive.IsChecked = true;
                cmbRole.SelectedIndex = 0;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtLogin.Text))
            {
                MessageBox.Show("Введите логин", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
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