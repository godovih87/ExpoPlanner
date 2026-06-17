using System;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using ExpoPlanner.Data;
using ExpoPlanner.Models;

namespace ExpoPlanner.Views
{
    public partial class LoginWindow : Window
    {
        private AppDbContext _context;

        public LoginWindow()
        {
            InitializeComponent();
            InitDbContext();
        }

        private void InitDbContext()
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json")
                .Build();

            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            optionsBuilder.UseSqlServer(connectionString);

            _context = new AppDbContext(optionsBuilder.Options);
        }

        private async void Login_Click(object sender, RoutedEventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                txtError.Text = "Введите логин и пароль";
                return;
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Login == login && u.PasswordHash == password && u.IsActive);

            if (user == null)
            {
                txtError.Text = "Неверный логин или пароль";
                return;
            }

            _context.Logs.Add(new Log
            {
                UserId = user.UserId,
                ActionType = "Login",
                Details = $"Пользователь {user.Login} вошёл в систему"
            });
            await _context.SaveChangesAsync();

            MainWindow mainWindow = new MainWindow(user, _context);
            mainWindow.Show();
            this.Close();
        }
    }
}