using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Lakarnia.Models;
using Lakarnia.Services;

namespace Lakarnia
{
    public partial class UserSettingsDialog : Window
    {
        private DataService _dataService;
        private User _currentUser;
        private User _originalUser;
        private bool _isValid = false;
        private bool _hasChanges = false;

        public UserSettingsDialog(DataService dataService, User user)
        {
            InitializeComponent();
            _dataService = dataService;
            _currentUser = user;

            // Сохраняем оригинальные данные
            _originalUser = new User
            {
                Id = user.Id,
                FullName = user.FullName,
                Phone = user.Phone,
                Email = user.Email,
                Password = user.Password
            };

            LoadUserData();

            fullNameBox.TextChanged += (s, e) => Revalidate();
            phoneBox.TextChanged += (s, e) => Revalidate();
            emailBox.TextChanged += (s, e) => Revalidate();
            currentPasswordBox.PasswordChanged += (s, e) => Revalidate();
            newPasswordBox.PasswordChanged += (s, e) => Revalidate();
            confirmPasswordBox.PasswordChanged += (s, e) => Revalidate();

            Revalidate();
        }

        private void LoadUserData()
        {
            fullNameBox.Text = _currentUser.FullName;
            phoneBox.Text = _currentUser.Phone;
            emailBox.Text = _currentUser.Email;
        }

        private void Revalidate()
        {
            bool allValid = ValidateFullName() && ValidatePhone() && ValidateEmail() && ValidatePasswordChange();
            _hasChanges = HasChanges();

            _isValid = allValid;
            bool canSave = _isValid && _hasChanges;

            saveButton.IsEnabled = canSave;

            // Меняем стиль кнопки в зависимости от состояния
            if (canSave)
            {
                saveButton.Style = (Style)FindResource("PrimaryButton");
                saveButton.Background = new SolidColorBrush(Color.FromRgb(44, 83, 100));
                saveButton.Opacity = 1;
            }
            else
            {
                saveButton.Style = (Style)FindResource("PrimaryButtonDisabled");
                saveButton.Background = new SolidColorBrush(Color.FromRgb(224, 224, 224));
                saveButton.Opacity = 0.6;
            }
        }

        private bool HasChanges()
        {
            bool hasChanges = false;

            if (fullNameBox.Text.Trim() != _originalUser.FullName)
                hasChanges = true;

            string currentPhone = Regex.Replace(phoneBox.Text.Trim(), @"[\s\-\(\)]", "");
            if (currentPhone != _originalUser.Phone)
                hasChanges = true;

            string currentEmail = emailBox.Text.Trim();
            string originalEmail = _originalUser.Email ?? "";
            if (currentEmail != originalEmail)
                hasChanges = true;

            if (!string.IsNullOrWhiteSpace(newPasswordBox.Password))
                hasChanges = true;

            return hasChanges;
        }

        private bool ValidateFullName()
        {
            string fullName = fullNameBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(fullName))
            {
                fullNameError.Text = "❌ Обязательное поле";
                fullNameError.Foreground = Brushes.Red;
                fullNameBox.BorderBrush = Brushes.Red;
                return false;
            }

            string[] nameParts = fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (nameParts.Length != 3)
            {
                fullNameError.Text = "❌ Введите Фамилию, Имя и Отчество (3 слова через пробел)";
                fullNameError.Foreground = Brushes.Red;
                fullNameBox.BorderBrush = Brushes.Red;
                return false;
            }

            foreach (string part in nameParts)
            {
                if (part.Length < 2)
                {
                    fullNameError.Text = "❌ Каждая часть ФИО должна содержать минимум 2 символа";
                    fullNameError.Foreground = Brushes.Red;
                    fullNameBox.BorderBrush = Brushes.Red;
                    return false;
                }

                if (!Regex.IsMatch(part, @"^[a-zA-Zа-яА-ЯёЁ\-]+$"))
                {
                    fullNameError.Text = "❌ ФИО может содержать только буквы и дефисы";
                    fullNameError.Foreground = Brushes.Red;
                    fullNameBox.BorderBrush = Brushes.Red;
                    return false;
                }
            }

            fullNameError.Text = "✓ ФИО корректно";
            fullNameError.Foreground = Brushes.Green;
            fullNameBox.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
            return true;
        }

        private bool ValidatePhone()
        {
            string phone = phoneBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(phone))
            {
                phoneError.Text = "❌ Обязательное поле";
                phoneError.Foreground = Brushes.Red;
                phoneBox.BorderBrush = Brushes.Red;
                return false;
            }

            string cleanPhone = Regex.Replace(phone, @"[\s\-\(\)]", "");

            if (!Regex.IsMatch(cleanPhone, @"^\+375\d{9}$"))
            {
                phoneError.Text = "❌ Введите номер в формате +375XXXXXXXXX (9 цифр после +375)";
                phoneError.Foreground = Brushes.Red;
                phoneBox.BorderBrush = Brushes.Red;
                return false;
            }

            phoneError.Text = "✓ Номер корректный";
            phoneError.Foreground = Brushes.Green;
            phoneBox.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
            return true;
        }

        private bool ValidateEmail()
        {
            string email = emailBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(email))
            {
                emailError.Text = "необязательно";
                emailError.Foreground = Brushes.Gray;
                emailBox.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
                return true;
            }

            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                if (addr.Address == email)
                {
                    emailError.Text = "✓ Email корректный";
                    emailError.Foreground = Brushes.Green;
                    emailBox.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
                    return true;
                }
                else
                {
                    emailError.Text = "❌ Некорректный email";
                    emailError.Foreground = Brushes.Red;
                    emailBox.BorderBrush = Brushes.Red;
                    return false;
                }
            }
            catch
            {
                emailError.Text = "❌ Некорректный email";
                emailError.Foreground = Brushes.Red;
                emailBox.BorderBrush = Brushes.Red;
                return false;
            }
        }

        private bool ValidatePasswordChange()
        {
            string currentPassword = currentPasswordBox.Password;
            string newPassword = newPasswordBox.Password;
            string confirmPassword = confirmPasswordBox.Password;

            // Если поле нового пароля пустое - валидация проходит (пароль не меняется)
            if (string.IsNullOrWhiteSpace(newPassword))
            {
                currentPasswordError.Text = "";
                newPasswordError.Text = "мин. 6 символов, 1 заглавная, 1 цифра";
                newPasswordError.Foreground = Brushes.Gray;
                confirmPasswordError.Text = "";
                return true;
            }

            // Если новый пароль введён, проверяем текущий
            if (string.IsNullOrWhiteSpace(currentPassword))
            {
                currentPasswordError.Text = "❌ Введите текущий пароль";
                currentPasswordError.Foreground = Brushes.Red;
                return false;
            }

            if (_currentUser.Password != currentPassword)
            {
                currentPasswordError.Text = "❌ Неверный текущий пароль";
                currentPasswordError.Foreground = Brushes.Red;
                return false;
            }

            currentPasswordError.Text = "✓ Верно";
            currentPasswordError.Foreground = Brushes.Green;

            // Проверка нового пароля
            if (!Regex.IsMatch(newPassword, @"^[A-Za-z0-9]+$"))
            {
                newPasswordError.Text = "❌ Пароль может содержать только латинские буквы и цифры";
                newPasswordError.Foreground = Brushes.Red;
                return false;
            }

            if (newPassword.Length < 6)
            {
                newPasswordError.Text = "❌ Пароль должен содержать минимум 6 символов";
                newPasswordError.Foreground = Brushes.Red;
                return false;
            }

            if (!Regex.IsMatch(newPassword, @"[A-Z]"))
            {
                newPasswordError.Text = "❌ Пароль должен содержать заглавную латинскую букву";
                newPasswordError.Foreground = Brushes.Red;
                return false;
            }

            if (!Regex.IsMatch(newPassword, @"\d"))
            {
                newPasswordError.Text = "❌ Пароль должен содержать цифру";
                newPasswordError.Foreground = Brushes.Red;
                return false;
            }

            newPasswordError.Text = "✓ Пароль надёжный";
            newPasswordError.Foreground = Brushes.Green;

            // Проверка подтверждения
            if (newPassword != confirmPassword)
            {
                confirmPasswordError.Text = "❌ Пароли не совпадают";
                confirmPasswordError.Foreground = Brushes.Red;
                return false;
            }

            confirmPasswordError.Text = "✓ Совпадают";
            confirmPasswordError.Foreground = Brushes.Green;

            return true;
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!saveButton.IsEnabled) return;

            try
            {
                if (!ValidateFullName() || !ValidatePhone() || !ValidateEmail())
                {
                    MessageBox.Show("Заполните все обязательные поля корректно", "Ошибка");
                    return;
                }

                string newPhone = Regex.Replace(phoneBox.Text.Trim(), @"[\s\-\(\)]", "");

                if (newPhone != _originalUser.Phone)
                {
                    var existing = await _dataService.GetUserByPhoneAsync(newPhone);
                    if (existing != null && existing.Id != _currentUser.Id)
                    {
                        MessageBox.Show("Пользователь с таким телефоном уже существует", "Ошибка");
                        phoneBox.Focus();
                        return;
                    }
                }

                _currentUser.FullName = fullNameBox.Text.Trim();
                _currentUser.Phone = newPhone;
                _currentUser.Email = string.IsNullOrWhiteSpace(emailBox.Text.Trim()) ? null : emailBox.Text.Trim();

                string newPassword = newPasswordBox.Password;
                if (!string.IsNullOrWhiteSpace(newPassword))
                {
                    _currentUser.Password = newPassword;
                }

                bool result = await _dataService.UpdateUserAsync(_currentUser);
                if (result)
                {
                    MessageBox.Show("Профиль успешно обновлён!", "Успех");
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Ошибка при обновлении профиля", "Ошибка");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void FullNameBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void PhoneBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void EmailBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void CurrentPasswordBox_PasswordChanged(object sender, RoutedEventArgs e) { }
        private void NewPasswordBox_PasswordChanged(object sender, RoutedEventArgs e) { }
        private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e) { }
    }
}