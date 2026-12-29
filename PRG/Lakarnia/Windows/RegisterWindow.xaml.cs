using Lakarnia.Models;
using Lakarnia.Services;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Lakarnia
{
    public partial class RegisterWindow : Window
    {
        private DataService _dataService;

        public RegisterWindow(DataService dataService)
        {
            InitializeComponent();
            _dataService = dataService;
            this.KeyDown += (s, e) => { if (e.Key == Key.Escape) Cancel_Click(s, e); };
            UpdateRegisterButtonState();
        }

        private bool IsFormValid()
        {
            // Проверка ФИО
            string fullName = fullNameBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(fullName)) return false;
            string[] nameParts = fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (nameParts.Length != 3) return false;
            foreach (string part in nameParts)
            {
                if (part.Length < 2) return false;
                if (!Regex.IsMatch(part, @"^[a-zA-Zа-яА-ЯёЁ\-]+$")) return false;
            }

            // Проверка телефона
            string phone = phoneBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(phone)) return false;
            string cleanPhone = Regex.Replace(phone, @"[\s\-\(\)]", "");
            if (!Regex.IsMatch(cleanPhone, @"^\+375\d{9}$")) return false;

            // Проверка пароля
            string password = passwordBox.Password;
            if (string.IsNullOrWhiteSpace(password)) return false;
            if (!Regex.IsMatch(password, @"^[A-Za-z0-9]+$")) return false;
            if (password.Length < 6) return false;
            if (!Regex.IsMatch(password, @"[A-Z]")) return false;
            if (!Regex.IsMatch(password, @"\d")) return false;

            // Проверка подтверждения пароля
            string confirm = confirmPasswordBox.Password;
            if (password != confirm) return false;

            // Проверка даты рождения
            string birthDateStr = birthDateBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(birthDateStr)) return false;
            if (!DateTime.TryParseExact(birthDateStr, "dd.MM.yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime birthDate)) return false;
            if (birthDate.Date >= DateTime.Today) return false;
            int age = DateTime.Today.Year - birthDate.Year;
            if (birthDate > DateTime.Today.AddYears(-age)) age--;
            if (age < 18) return false;

            // Email необязательный, но если заполнен - проверяем
            string email = emailBox.Text.Trim();
            if (!string.IsNullOrWhiteSpace(email))
            {
                try
                {
                    var addr = new System.Net.Mail.MailAddress(email);
                    if (addr.Address != email) return false;
                }
                catch
                {
                    return false;
                }
            }

            return true;
        }

        private void UpdateRegisterButtonState()
        {
            bool isValid = IsFormValid();
            registerButton.IsEnabled = isValid;

            if (!isValid)
            {
                registerButton.Opacity = 0.5;
                registerButton.Cursor = Cursors.Arrow;
            }
            else
            {
                registerButton.Opacity = 1;
                registerButton.Cursor = Cursors.Hand;
            }
        }

        private void FullNameBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            CheckFullNameValidity();
            UpdateRegisterButtonState();
        }

        private void PhoneBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            CheckPhoneValidity();
            UpdateRegisterButtonState();
        }

        private void PasswordBox_OnPasswordChanged(object sender, RoutedEventArgs e)
        {
            CheckPasswordStrength();
            CheckPasswordsMatch();
            UpdateRegisterButtonState();
        }

        private void ConfirmPasswordBox_OnPasswordChanged(object sender, RoutedEventArgs e)
        {
            CheckPasswordsMatch();
            UpdateRegisterButtonState();
        }

        private void BirthDateBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            CheckBirthDate();
            UpdateRegisterButtonState();
        }

        private void CheckFullNameValidity()
        {
            string fullName = fullNameBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(fullName))
            {
                fullNameError.Text = "";
                return;
            }

            string[] nameParts = fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (nameParts.Length != 3)
            {
                fullNameError.Text = "❌ Введите полное ФИО: Фамилия Имя Отчество";
                fullNameError.Foreground = Brushes.Red;
                return;
            }

            foreach (string part in nameParts)
            {
                if (string.IsNullOrWhiteSpace(part) || part.Length < 2)
                {
                    fullNameError.Text = "❌ Каждая часть ФИО должна содержать минимум 2 символа";
                    fullNameError.Foreground = Brushes.Red;
                    return;
                }

                if (!Regex.IsMatch(part, @"^[a-zA-Zа-яА-ЯёЁ\-]+$"))
                {
                    fullNameError.Text = "❌ ФИО может содержать только буквы и дефисы";
                    fullNameError.Foreground = Brushes.Red;
                    return;
                }
            }

            fullNameError.Text = "✓ ФИО корректно";
            fullNameError.Foreground = Brushes.Green;
        }

        private void CheckPhoneValidity()
        {
            string phone = phoneBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(phone))
            {
                phoneError.Text = "";
                return;
            }

            if (IsValidPhone(phone))
            {
                phoneError.Text = "✓ Номер корректный";
                phoneError.Foreground = Brushes.Green;
            }
            else
            {
                phoneError.Text = "❌ Введите номер в формате +375XXXXXXXXX (9 цифр после +375)";
                phoneError.Foreground = Brushes.Red;
            }
        }

        private void CheckPasswordStrength()
        {
            string password = passwordBox.Password;

            if (string.IsNullOrWhiteSpace(password))
            {
                passwordError.Text = "мин. 6 символов, 1 заглавная латинская, 1 цифра";
                passwordError.Foreground = Brushes.Gray;
                return;
            }

            if (!Regex.IsMatch(password, @"^[A-Za-z0-9]+$"))
            {
                passwordError.Text = "❌ Пароль может содержать только латинские буквы и цифры";
                passwordError.Foreground = Brushes.Red;
                return;
            }

            bool hasMinLength = password.Length >= 6;
            bool hasUpper = Regex.IsMatch(password, @"[A-Z]");
            bool hasDigit = Regex.IsMatch(password, @"\d");

            if (hasMinLength && hasUpper && hasDigit)
            {
                passwordError.Text = "✓ Пароль надежный";
                passwordError.Foreground = Brushes.Green;
            }
            else
            {
                string errors = "";
                if (!hasMinLength) errors += "мин. 6 символов, ";
                if (!hasUpper) errors += "заглавная латинская буква, ";
                if (!hasDigit) errors += "цифра";
                passwordError.Text = $"❌ {errors.TrimEnd(',', ' ')}";
                passwordError.Foreground = Brushes.Red;
            }
        }

        private void CheckPasswordsMatch()
        {
            string password = passwordBox.Password;
            string confirm = confirmPasswordBox.Password;

            if (string.IsNullOrWhiteSpace(confirm))
            {
                confirmError.Text = "Повторно введите пароль";
                confirmError.Foreground = Brushes.Gray;
                return;
            }

            if (password != confirm)
            {
                confirmError.Text = "❌ Пароли не совпадают";
                confirmError.Foreground = Brushes.Red;
            }
            else
            {
                confirmError.Text = "✓ Пароли совпадают";
                confirmError.Foreground = Brushes.Green;
            }
        }

        private void CheckBirthDate()
        {
            string birthDateStr = birthDateBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(birthDateStr))
            {
                birthDateError.Text = "";
                return;
            }

            if (!Regex.IsMatch(birthDateStr, @"^\d{2}\.\d{2}\.\d{4}$"))
            {
                birthDateError.Text = "❌ Введите дату в формате ДД.ММ.ГГГГ";
                birthDateError.Foreground = Brushes.Red;
                return;
            }

            if (!DateTime.TryParseExact(birthDateStr, "dd.MM.yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime birthDate))
            {
                birthDateError.Text = "❌ Некорректная дата";
                birthDateError.Foreground = Brushes.Red;
                return;
            }

            DateTime today = DateTime.Today;

            if (birthDate.Date >= today)
            {
                birthDateError.Text = "❌ Дата рождения не может быть сегодня или в будущем";
                birthDateError.Foreground = Brushes.Red;
                return;
            }

            if (birthDate.Year < 1900)
            {
                birthDateError.Text = "❌ Некорректная дата рождения";
                birthDateError.Foreground = Brushes.Red;
                return;
            }

            int age = today.Year - birthDate.Year;
            if (birthDate > today.AddYears(-age)) age--;

            if (age < 18)
            {
                birthDateError.Text = "❌ Вам должно быть 18 лет или больше";
                birthDateError.Foreground = Brushes.Red;
            }
            else
            {
                birthDateError.Text = $"✓ Возраст: {age} лет";
                birthDateError.Foreground = Brushes.Green;
            }
        }

        private bool IsValidFullName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return false;
            string[] nameParts = fullName.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (nameParts.Length != 3) return false;
            foreach (string part in nameParts)
            {
                if (part.Length < 2) return false;
                if (!Regex.IsMatch(part, @"^[a-zA-Zа-яА-ЯёЁ\-]+$")) return false;
            }
            return true;
        }

        private bool IsValidPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return false;
            string cleanPhone = Regex.Replace(phone, @"[\s\-\(\)]", "");
            return Regex.IsMatch(cleanPhone, @"^\+375\d{9}$");
        }

        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return true;
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        private bool IsPasswordStrong(string password)
        {
            if (string.IsNullOrWhiteSpace(password)) return false;
            if (!Regex.IsMatch(password, @"^[A-Za-z0-9]+$")) return false;
            return password.Length >= 6 && Regex.IsMatch(password, @"[A-Z]") && Regex.IsMatch(password, @"\d");
        }

        private async void Register_Click(object sender, RoutedEventArgs e)
        {
            if (!registerButton.IsEnabled) return;

            try
            {
                string fullName = fullNameBox.Text.Trim();
                if (!IsValidFullName(fullName))
                {
                    MessageBox.Show("Введите полное ФИО (Фамилия Имя Отчество)\nКаждая часть должна содержать минимум 2 символа.\nДопустимы только буквы и дефисы.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    fullNameBox.Focus();
                    return;
                }

                string phone = phoneBox.Text.Trim();
                string cleanPhone = Regex.Replace(phone, @"[\s\-\(\)]", "");
                if (!IsValidPhone(phone))
                {
                    MessageBox.Show("Введите корректный номер телефона в формате +375XXXXXXXXX (9 цифр после +375)",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    phoneBox.Focus();
                    return;
                }

                var existingUser = await _dataService.GetUserByPhoneAsync(cleanPhone);
                if (existingUser != null)
                {
                    MessageBox.Show("Пользователь с таким номером телефона уже зарегистрирован",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    phoneBox.Focus();
                    return;
                }

                string password = passwordBox.Password;
                if (!IsPasswordStrong(password))
                {
                    MessageBox.Show("Пароль должен содержать минимум 6 символов,\nодну заглавную латинскую букву и одну цифру",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    passwordBox.Focus();
                    return;
                }

                if (password != confirmPasswordBox.Password)
                {
                    MessageBox.Show("Пароли не совпадают", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    confirmPasswordBox.Focus();
                    return;
                }

                string birthDateStr = birthDateBox.Text.Trim();
                if (!DateTime.TryParseExact(birthDateStr, "dd.MM.yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime birthDate))
                {
                    MessageBox.Show("Введите дату в формате ДД.ММ.ГГГГ", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    birthDateBox.Focus();
                    return;
                }

                if (birthDate.Date >= DateTime.Today)
                {
                    MessageBox.Show("Дата рождения не может быть сегодня или в будущем", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    birthDateBox.Focus();
                    return;
                }

                int age = DateTime.Today.Year - birthDate.Year;
                if (birthDate > DateTime.Today.AddYears(-age)) age--;
                if (age < 18)
                {
                    MessageBox.Show("Вам должно быть 18 лет или больше", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    birthDateBox.Focus();
                    return;
                }

                string email = emailBox.Text.Trim();
                if (!string.IsNullOrWhiteSpace(email) && !IsValidEmail(email))
                {
                    MessageBox.Show("Введите корректный email адрес", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    emailBox.Focus();
                    return;
                }

                if (!string.IsNullOrWhiteSpace(email))
                {
                    var existingEmail = await _dataService.GetUserByEmailAsync(email);
                    if (existingEmail != null)
                    {
                        MessageBox.Show("Пользователь с таким Email уже существует",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        emailBox.Focus();
                        return;
                    }
                }

                var newUser = new User
                {
                    FullName = fullName,
                    Phone = cleanPhone,
                    Password = password,
                    Email = string.IsNullOrWhiteSpace(email) ? null : email,
                    BirthDate = birthDate,
                    Role = "Patient",
                    RegistrationDate = DateTime.Now,
                    IsActive = true
                };

                bool result = await _dataService.AddUserAsync(newUser);
                if (result)
                {
                    MessageBox.Show("Регистрация успешно завершена!\nТеперь вы можете войти в систему.",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Ошибка при регистрации", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}