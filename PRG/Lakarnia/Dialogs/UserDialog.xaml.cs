using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Lakarnia.Models;
using Lakarnia.Services;

namespace Lakarnia
{
    public partial class UserDialog : Window
    {
        private DataService _dataService;
        private User _editingUser;
        private User _originalUser; // Для отслеживания изменений
        private bool _isNewUser;

        public UserDialog(DataService dataService, User user = null)
        {
            InitializeComponent();
            _dataService = dataService;
            _editingUser = user;
            _isNewUser = (user == null);

            if (!_isNewUser)
            {
                TitleText.Text = "✏️ Редактирование пользователя";
                // Сохраняем оригинальные данные
                _originalUser = new User
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Phone = user.Phone,
                    Email = user.Email,
                    BirthDate = user.BirthDate,
                    Password = user.Password,
                    Role = user.Role,
                    IsActive = user.IsActive
                };
                LoadUserData();
            }
            else
            {
                TitleText.Text = "➕ Добавление пользователя";
                _originalUser = null;
            }

            fullNameBox.TextChanged += (s, e) => { ValidateFullName(); CheckForChanges(); };
            phoneBox.TextChanged += (s, e) => { ValidatePhone(); CheckForChanges(); };
            passwordBox.PasswordChanged += (s, e) => { ValidatePassword(); CheckForChanges(); };
            emailBox.TextChanged += (s, e) => { ValidateEmail(); CheckForChanges(); };
            birthDateBox.TextChanged += (s, e) => { ValidateBirthDate(); CheckForChanges(); };

            // Изначально кнопка неактивна
            saveButton.IsEnabled = false;
        }

        private void CheckForChanges()
        {
            if (_isNewUser)
            {
                bool allValid = ValidateFullName() && ValidatePhone() && ValidatePassword();
                saveButton.IsEnabled = allValid;
            }
            else
            {
                bool hasChanges = false;

                if (fullNameBox.Text.Trim() != _originalUser.FullName)
                    hasChanges = true;
                if (Regex.Replace(phoneBox.Text.Trim(), @"[\s\-\(\)]", "") != _originalUser.Phone)
                    hasChanges = true;
                if (!string.IsNullOrWhiteSpace(passwordBox.Password) && passwordBox.Password != _originalUser.Password)
                    hasChanges = true;

                string currentEmail = emailBox.Text.Trim();
                string originalEmail = _originalUser.Email ?? "";
                if (currentEmail != originalEmail)
                    hasChanges = true;

                DateTime? currentBirthDate = null;
                if (!string.IsNullOrWhiteSpace(birthDateBox.Text))
                {
                    try { currentBirthDate = DateTime.ParseExact(birthDateBox.Text.Trim(), "dd.MM.yyyy", null); }
                    catch { }
                }
                if (currentBirthDate != _originalUser.BirthDate)
                    hasChanges = true;

                bool allValid = ValidateFullName() && ValidatePhone();
                bool canSave = hasChanges && allValid;

                saveButton.IsEnabled = canSave;
            }
        }

        private void LoadUserData()
        {
            fullNameBox.Text = _editingUser.FullName;
            phoneBox.Text = _editingUser.Phone;
            emailBox.Text = _editingUser.Email;
            if (_editingUser.BirthDate.HasValue)
            {
                birthDateBox.Text = _editingUser.BirthDate.Value.ToString("dd.MM.yyyy");
            }

            ValidateFullName();
            ValidatePhone();
            ValidateEmail();
            ValidateBirthDate();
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

        private bool ValidatePassword()
        {
            string password = passwordBox.Password;

            if (_isNewUser && string.IsNullOrWhiteSpace(password))
            {
                passwordError.Text = "❌ Обязательное поле";
                passwordError.Foreground = Brushes.Red;
                passwordBox.BorderBrush = Brushes.Red;
                return false;
            }

            if (!string.IsNullOrWhiteSpace(password))
            {
                // Проверка: только латинские буквы и цифры
                if (!Regex.IsMatch(password, @"^[A-Za-z0-9]+$"))
                {
                    passwordError.Text = "❌ Пароль может содержать только латинские буквы и цифры";
                    passwordError.Foreground = Brushes.Red;
                    passwordBox.BorderBrush = Brushes.Red;
                    return false;
                }

                if (password.Length < 6)
                {
                    passwordError.Text = "❌ Пароль должен содержать минимум 6 символов";
                    passwordError.Foreground = Brushes.Red;
                    passwordBox.BorderBrush = Brushes.Red;
                    return false;
                }
                if (!Regex.IsMatch(password, @"[A-Z]"))
                {
                    passwordError.Text = "❌ Пароль должен содержать заглавную латинскую букву";
                    passwordError.Foreground = Brushes.Red;
                    passwordBox.BorderBrush = Brushes.Red;
                    return false;
                }
                if (!Regex.IsMatch(password, @"\d"))
                {
                    passwordError.Text = "❌ Пароль должен содержать цифру";
                    passwordError.Foreground = Brushes.Red;
                    passwordBox.BorderBrush = Brushes.Red;
                    return false;
                }
            }

            if (!_isNewUser && string.IsNullOrWhiteSpace(password))
            {
                passwordError.Text = "✓ Пароль не изменён";
                passwordError.Foreground = Brushes.Green;
                passwordBox.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
                return true;
            }

            passwordError.Text = "✓ Пароль надёжный";
            passwordError.Foreground = Brushes.Green;
            passwordBox.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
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

        private bool ValidateBirthDate()
        {
            string birthDateStr = birthDateBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(birthDateStr))
            {
                birthDateError.Text = "формат: ДД.ММ.ГГГГ, например 15.05.1990";
                birthDateError.Foreground = Brushes.Gray;
                birthDateBox.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
                return true;
            }

            if (!Regex.IsMatch(birthDateStr, @"^\d{2}\.\d{2}\.\d{4}$"))
            {
                birthDateError.Text = "❌ Введите дату в формате ДД.ММ.ГГГГ";
                birthDateError.Foreground = Brushes.Red;
                birthDateBox.BorderBrush = Brushes.Red;
                return false;
            }

            DateTime birthDate;
            if (!DateTime.TryParseExact(birthDateStr, "dd.MM.yyyy", null, System.Globalization.DateTimeStyles.None, out birthDate))
            {
                birthDateError.Text = "❌ Некорректная дата";
                birthDateError.Foreground = Brushes.Red;
                birthDateBox.BorderBrush = Brushes.Red;
                return false;
            }

            if (birthDate.Date > DateTime.Today)
            {
                birthDateError.Text = "❌ Дата рождения не может быть в будущем";
                birthDateError.Foreground = Brushes.Red;
                birthDateBox.BorderBrush = Brushes.Red;
                return false;
            }

            birthDateError.Text = "✓ Корректно";
            birthDateError.Foreground = Brushes.Green;
            birthDateBox.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
            return true;
        }

        private void FullNameBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void PhoneBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e) { }
        private void EmailBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void BirthDateBox_TextChanged(object sender, TextChangedEventArgs e) { }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateFullName())
                {
                    MessageBox.Show("Введите корректное ФИО (Фамилия Имя Отчество)", "Ошибка");
                    fullNameBox.Focus();
                    return;
                }

                if (!ValidatePhone())
                {
                    MessageBox.Show("Введите корректный номер телефона в формате +375XXXXXXXXX", "Ошибка");
                    phoneBox.Focus();
                    return;
                }

                if (_isNewUser && !ValidatePassword())
                {
                    MessageBox.Show("Введите корректный пароль (мин. 6 символов, заглавная буква, цифра)", "Ошибка");
                    passwordBox.Focus();
                    return;
                }

                if (!ValidateEmail())
                {
                    MessageBox.Show("Введите корректный email адрес", "Ошибка");
                    emailBox.Focus();
                    return;
                }

                if (!ValidateBirthDate())
                {
                    MessageBox.Show("Введите корректную дату рождения в формате ДД.ММ.ГГГГ", "Ошибка");
                    birthDateBox.Focus();
                    return;
                }

                string phone = phoneBox.Text.Trim();
                string cleanPhone = Regex.Replace(phone, @"[\s\-\(\)]", "");

                if (_isNewUser)
                {
                    var existing = await _dataService.GetUserByPhoneAsync(cleanPhone);
                    if (existing != null)
                    {
                        MessageBox.Show("Пользователь с таким телефоном уже существует", "Ошибка");
                        phoneBox.Focus();
                        return;
                    }
                }

                string password = passwordBox.Password;
                string email = emailBox.Text.Trim();
                DateTime? birthDate = null;

                if (!string.IsNullOrWhiteSpace(birthDateBox.Text))
                {
                    birthDate = DateTime.ParseExact(birthDateBox.Text.Trim(), "dd.MM.yyyy", null);
                }

                if (_isNewUser)
                {
                    var newUser = new User
                    {
                        FullName = fullNameBox.Text.Trim(),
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
                        DialogResult = true;
                        Close();
                    }
                    else
                    {
                        MessageBox.Show("Ошибка при добавлении пользователя", "Ошибка");
                    }
                }
                else
                {
                    _editingUser.FullName = fullNameBox.Text.Trim();
                    _editingUser.Phone = cleanPhone;
                    _editingUser.Email = string.IsNullOrWhiteSpace(email) ? null : email;
                    _editingUser.BirthDate = birthDate;

                    if (!string.IsNullOrWhiteSpace(password))
                    {
                        _editingUser.Password = password;
                    }

                    bool result = await _dataService.UpdateUserAsync(_editingUser);
                    if (result)
                    {
                        DialogResult = true;
                        Close();
                    }
                    else
                    {
                        MessageBox.Show("Ошибка при обновлении пользователя", "Ошибка");
                    }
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
    }
}