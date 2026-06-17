using System;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using ExpoPlanner.Models;
using ExpoPlanner.Data;

namespace ExpoPlanner.Views
{
    public partial class MainWindow : Window
    {
        private User _currentUser;
        private AppDbContext _context;

        public MainWindow(User user, AppDbContext context)
        {
            InitializeComponent();
            _currentUser = user;
            _context = context;
            txtUserInfo.Text = $"{user.FullName} ({user.Role})";

            // Настройка видимости вкладок для администратора
            if (_currentUser.Role == "Admin")
            {
                tabLogs.Visibility = Visibility.Visible;
                tabUsers.Visibility = Visibility.Visible;
                LoadUsers();
            }
            else
            {
                tabLogs.Visibility = Visibility.Collapsed;
                tabUsers.Visibility = Visibility.Collapsed;
            }

            LoadPavilions();
            LoadParticipants();
        }

        // ==================== ПАВИЛЬОНЫ ====================
        private void LoadPavilions()
        {
            // Все пользователи видят ВСЕ павильоны (без фильтрации)
            var pavilions = _context.Pavilions.ToList();
            lstPavilions.ItemsSource = pavilions;
        }

        private async void CreatePavilion_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new PavilionDialogWindow();
            if (dialog.ShowDialog() == true)
            {
                var pavilion = new Pavilion
                {
                    Name = dialog.PavilionName,
                    Width = dialog.PavilionWidth,
                    Height = dialog.PavilionHeight,
                    CreatedBy = _currentUser.UserId
                };
                _context.Pavilions.Add(pavilion);
                await _context.SaveChangesAsync();

                _context.Logs.Add(new Log
                {
                    UserId = _currentUser.UserId,
                    ActionType = "CreatePavilion",
                    EntityType = "Pavilion",
                    Details = $"Создан павильон '{pavilion.Name}'"
                });
                await _context.SaveChangesAsync();

                LoadPavilions();
            }
        }

        private void EditPavilion_Click(object sender, RoutedEventArgs e)
        {
            var selected = lstPavilions.SelectedItem as Pavilion;
            if (selected == null)
            {
                MessageBox.Show("Выберите павильон", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var editor = new PavilionEditorWindow(selected, _context, _currentUser);
            editor.ShowDialog();
            LoadPavilions();
        }

        private async void DeletePavilion_Click(object sender, RoutedEventArgs e)
        {
            var selected = lstPavilions.SelectedItem as Pavilion;
            if (selected == null)
            {
                MessageBox.Show("Выберите павильон для удаления", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirmDialog = new ConfirmDeleteDialog(selected.Name);
            if (confirmDialog.ShowDialog() == true)
            {
                try
                {
                    var standsToDelete = _context.Stands.Where(s => s.PavilionId == selected.PavilionId);
                    var columnsToDelete = _context.Columns.Where(c => c.PavilionId == selected.PavilionId);
                    var pointsToDelete = _context.ConnectionPoints.Where(cp => cp.PavilionId == selected.PavilionId);

                    _context.Stands.RemoveRange(standsToDelete);
                    _context.Columns.RemoveRange(columnsToDelete);
                    _context.ConnectionPoints.RemoveRange(pointsToDelete);
                    _context.Pavilions.Remove(selected);

                    _context.Logs.Add(new Log
                    {
                        UserId = _currentUser.UserId,
                        ActionType = "DeletePavilion",
                        EntityType = "Pavilion",
                        EntityId = selected.PavilionId,
                        Details = $"Удалён павильон '{selected.Name}'"
                    });

                    await _context.SaveChangesAsync();

                    MessageBox.Show($"Павильон '{selected.Name}' успешно удалён!", "Удаление", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadPavilions();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // ==================== УЧАСТНИКИ ====================
        private void LoadParticipants()
        {
            var participants = _context.Participants.ToList();
            dgParticipants.ItemsSource = participants;
        }

        private void AddParticipant_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ParticipantDialogWindow();
            if (dialog.ShowDialog() == true)
            {
                var participant = new Participant
                {
                    Name = dialog.ParticipantName,
                    ContactPerson = dialog.ContactPerson,
                    Phone = dialog.Phone,
                    Email = dialog.Email,
                    Notes = dialog.Notes
                };
                _context.Participants.Add(participant);
                _context.SaveChanges();
                LoadParticipants();
            }
        }

        private void EditParticipant_Click(object sender, RoutedEventArgs e)
        {
            var selected = dgParticipants.SelectedItem as Participant;
            if (selected == null)
            {
                MessageBox.Show("Выберите участника", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var dialog = new ParticipantDialogWindow(selected);
            if (dialog.ShowDialog() == true)
            {
                _context.SaveChanges();
                LoadParticipants();
            }
        }

        private async void DeleteParticipant_Click(object sender, RoutedEventArgs e)
        {
            var selected = dgParticipants.SelectedItem as Participant;
            if (selected == null)
            {
                MessageBox.Show("Выберите участника", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (MessageBox.Show($"Удалить {selected.Name}?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                _context.Participants.Remove(selected);
                await _context.SaveChangesAsync();
                LoadParticipants();
            }
        }

        // ==================== ЛОГИ ====================
        private async void RefreshLogs_Click(object sender, RoutedEventArgs e)
        {
            var logs = await _context.Logs
                .Include(l => l.User)
                .OrderByDescending(l => l.Timestamp)
                .ToListAsync();
            dgLogs.ItemsSource = logs;
        }

        // ==================== ПОЛЬЗОВАТЕЛИ (только Admin) ====================
        private void LoadUsers()
        {
            var users = _context.Users.ToList();
            dgUsers.ItemsSource = users;
        }

        private void AddUser_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new UserDialogWindow(null);
            if (dialog.ShowDialog() == true)
            {
                var user = new User
                {
                    Login = dialog.UserLogin,
                    PasswordHash = dialog.UserPassword,
                    Role = dialog.UserRole,
                    FullName = dialog.UserFullName,
                    IsActive = dialog.UserIsActive
                };
                _context.Users.Add(user);
                _context.SaveChanges();

                _context.Logs.Add(new Log
                {
                    UserId = _currentUser.UserId,
                    ActionType = "CreateUser",
                    EntityType = "User",
                    Details = $"Создан пользователь {user.Login}"
                });
                _context.SaveChanges();

                LoadUsers();
                MessageBox.Show("Пользователь успешно добавлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void EditUser_Click(object sender, RoutedEventArgs e)
        {
            var selected = dgUsers.SelectedItem as User;
            if (selected == null)
            {
                MessageBox.Show("Выберите пользователя", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new UserDialogWindow(selected);
            if (dialog.ShowDialog() == true)
            {
                selected.Login = dialog.UserLogin;
                if (!string.IsNullOrWhiteSpace(dialog.UserPassword))
                    selected.PasswordHash = dialog.UserPassword;
                selected.Role = dialog.UserRole;
                selected.FullName = dialog.UserFullName;
                selected.IsActive = dialog.UserIsActive;

                _context.SaveChanges();

                _context.Logs.Add(new Log
                {
                    UserId = _currentUser.UserId,
                    ActionType = "EditUser",
                    EntityType = "User",
                    Details = $"Редактирован пользователь {selected.Login}"
                });
                _context.SaveChanges();

                LoadUsers();
                MessageBox.Show("Пользователь успешно обновлён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            var selected = dgUsers.SelectedItem as User;
            if (selected == null)
            {
                MessageBox.Show("Выберите пользователя", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (selected.UserId == _currentUser.UserId)
            {
                MessageBox.Show("Нельзя удалить самого себя", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show($"Удалить пользователя {selected.Login}?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                _context.Users.Remove(selected);
                await _context.SaveChangesAsync();

                _context.Logs.Add(new Log
                {
                    UserId = _currentUser.UserId,
                    ActionType = "DeleteUser",
                    EntityType = "User",
                    Details = $"Удалён пользователь {selected.Login}"
                });
                await _context.SaveChangesAsync();

                LoadUsers();
                MessageBox.Show("Пользователь успешно удалён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // ==================== ВЫХОД ====================
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите выйти?", "Выход", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                var loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
            }
        }
    }
}