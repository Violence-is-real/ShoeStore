using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Input;
using ShoeStore.Data;
using ShoeStore.Models;

namespace ShoeStore
{
    public partial class LoginWindow : Window
    {
        public UserSession Session { get; private set; }

        public LoginWindow()
        {
            InitializeComponent();
            LoginBox.Focus();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string passwordHash = GetHash(PasswordBox.Password);

            var user = Core.Context.Users.FirstOrDefault(x => x.Login == login);
            if (user == null || user.PasswordHash != passwordHash)
            {
                MessageBox.Show("Логин или пароль неверны. Проверьте данные и повторите попытку.",
                    "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var role = Core.Context.Roles.FirstOrDefault(x => x.RoleId == user.RoleId);
            Session = new UserSession
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Login = user.Login,
                RoleName = role == null ? "Гость" : role.Name
            };
            OpenMainWindow();
        }

        private void Guest_Click(object sender, RoutedEventArgs e)
        {
            Session = new UserSession { FullName = "Гость", Login = "", RoleName = "Гость" };
            OpenMainWindow();
        }

        private void OpenMainWindow()
        {
            MainWindow main = new MainWindow(Session);
            Application.Current.MainWindow = main;
            main.Show();
            Close();
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Login_Click(sender, e);
        }

        private static string GetHash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder result = new StringBuilder();
                foreach (byte item in bytes) result.Append(item.ToString("x2"));
                return result.ToString();
            }
        }
    }
}
