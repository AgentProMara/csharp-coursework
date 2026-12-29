using Lakarnia.Models;
using Lakarnia.Services;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Lakarnia
{
    public partial class MainWindow : Window
    {
        private DataService _dataService;

        public MainWindow()
        {
            InitializeComponent();

            using (var context = new LakarniaContext())
            {
                DatabaseInitializer.Initialize(context);
                DatabaseInitializer.EnsureDoctorScheduleTableExists(context);
            }

            _dataService = new DataService();

            phoneBox.TextChanged += (s, e) => UpdateLoginButtonState();
            passwordBox.PasswordChanged += (s, e) => UpdateLoginButtonState();

            phoneBox.LostFocus += (s, e) => ResetFieldBorder(phoneBox);
            passwordBox.LostFocus += (s, e) => ResetFieldBorder(passwordBox);

            var timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += (s, e) => timeText.Text = DateTime.Now.ToString("HH:mm:ss");
            timer.Start();

            this.KeyDown += MainWindow_KeyDown;
            statusText.Text = "Готов к работе";

            ClearFields();
            UpdateLoginButtonState();
        }

        private void UpdateLoginButtonState()
        {
            bool hasPhone = !string.IsNullOrWhiteSpace(phoneBox.Text);
            bool hasPassword = !string.IsNullOrWhiteSpace(passwordBox.Password);
            loginButton.IsEnabled = hasPhone && hasPassword;

            if (!loginButton.IsEnabled)
            {
                loginButton.Opacity = 0.5;
                loginButton.Cursor = Cursors.Arrow;
            }
            else
            {
                loginButton.Opacity = 1;
                loginButton.Cursor = Cursors.Hand;
            }
        }

        private void ClearFields()
        {
            phoneBox.Text = "";
            passwordBox.Password = "";
            statusText.Text = "Готов к работе";
            statusText.Foreground = new SolidColorBrush(Color.FromRgb(107, 165, 201));
            ResetFieldBorder(phoneBox);
            ResetFieldBorder(passwordBox);
        }

        public void ShowAndClear()
        {
            ClearFields();
            this.Show();
            this.Activate();
            UpdateLoginButtonState();
        }

        private void ResetFieldBorder(Control control)
        {
            control.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
            control.BorderThickness = new Thickness(1);
        }

        private void MainWindow_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && loginButton.IsEnabled)
                Login_Click(sender, null);
            else if (e.Key == Key.Escape)
            {
                if (MessageBox.Show("Выйти из программы?", "Выход",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    Application.Current.Shutdown();
                }
            }
        }

        private async void Login_Click(object sender, RoutedEventArgs e)
        {
            if (!loginButton.IsEnabled) return;

            try
            {
                string phone = phoneBox.Text.Trim();
                string password = passwordBox.Password;

                ResetFieldBorder(phoneBox);
                ResetFieldBorder(passwordBox);

                if (string.IsNullOrWhiteSpace(phone))
                {
                    phoneBox.BorderBrush = Brushes.Red;
                    ShowStatus("Введите номер телефона", true);
                    phoneBox.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(password))
                {
                    passwordBox.BorderBrush = Brushes.Red;
                    ShowStatus("Введите пароль", true);
                    passwordBox.Focus();
                    return;
                }

                ShowStatus("Выполняется вход...", false);

                // Очистка телефона от лишних символов
                string cleanPhone = Regex.Replace(phone, @"[\s\-\(\)]", "");

                var user = await _dataService.GetUserByPhoneAsync(cleanPhone);

                if (user != null && user.Password == password && user.IsActive)
                {
                    ShowStatus($"Добро пожаловать, {user.FullName}!", false);

                    if (user.Role == "Admin")
                    {
                        var adminWindow = new AdminWindow(_dataService, user);
                        adminWindow.Show();
                        this.Hide();
                    }
                    else if (user.Role == "Patient")
                    {
                        var patientWindow = new PatientWindow(_dataService, user);
                        patientWindow.Show();
                        this.Hide();
                    }
                    else
                    {
                        MessageBox.Show("Неизвестная роль пользователя", "Ошибка");
                    }
                    return;
                }

                var doctor = await _dataService.GetDoctorByPhoneAsync(cleanPhone);
                if (doctor != null && doctor.Password == password && doctor.IsActive)
                {
                    ShowStatus($"Добро пожаловать, доктор {doctor.FullName}!", false);
                    var doctorWindow = new DoctorWindow(_dataService, doctor);
                    doctorWindow.Show();
                    this.Hide();
                    return;
                }

                phoneBox.BorderBrush = Brushes.Red;
                passwordBox.BorderBrush = Brushes.Red;
                MessageBox.Show("Неверный телефон или пароль", "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Warning);
                passwordBox.Password = "";
                phoneBox.Focus();
                ShowStatus("Неверный телефон или пароль", true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                if (statusText.Text != "Добро пожаловать...")
                    ShowStatus("Готов к работе", false);
                UpdateLoginButtonState();
            }
        }

        private void ShowStatus(string message, bool isError)
        {
            statusText.Text = message;
            statusText.Foreground = isError ? Brushes.Red : new SolidColorBrush(Color.FromRgb(107, 165, 201));
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            var registerWindow = new RegisterWindow(_dataService);
            registerWindow.Owner = this;
            registerWindow.ShowDialog();
            UpdateLoginButtonState();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Выйти из программы?", "Выход",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                Application.Current.Shutdown();
            }
        }
    }
}