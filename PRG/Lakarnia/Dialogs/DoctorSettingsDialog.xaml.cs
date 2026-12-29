using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Lakarnia.Models;
using Lakarnia.Services;

namespace Lakarnia
{
    public partial class DoctorSettingsDialog : Window
    {
        private DataService _dataService;
        private Doctor _currentDoctor;
        private User _currentUser;
        private Doctor _originalDoctor;
        private User _originalUser;
        private bool _isValid = false;
        private bool _hasChanges = false;

        public DoctorSettingsDialog(DataService dataService, Doctor doctor, User user)
        {
            InitializeComponent();
            _dataService = dataService;
            _currentDoctor = doctor;
            _currentUser = user;

            // Сохраняем оригинальные данные
            _originalDoctor = new Doctor
            {
                Id = doctor.Id,
                FullName = doctor.FullName,
                Specialization = doctor.Specialization,
                CabinetNumber = doctor.CabinetNumber,
                Phone = doctor.Phone,
                Password = doctor.Password
            };

            _originalUser = new User
            {
                Id = user.Id,
                FullName = user.FullName,
                Phone = user.Phone,
                Email = user.Email,
                Password = user.Password
            };

            LoadDoctorData();
            LoadUserData();

            fullNameBox.TextChanged += (s, e) => Revalidate();
            specializationBox.TextChanged += (s, e) => Revalidate();
            cabinetBox.TextChanged += (s, e) => Revalidate();
            phoneBox.TextChanged += (s, e) => Revalidate();
            currentPasswordBox.PasswordChanged += (s, e) => Revalidate();
            newPasswordBox.PasswordChanged += (s, e) => Revalidate();
            confirmPasswordBox.PasswordChanged += (s, e) => Revalidate();

            Revalidate();
        }

        private void LoadDoctorData()
        {
            fullNameBox.Text = _currentDoctor.FullName;
            specializationBox.Text = _currentDoctor.Specialization;
            cabinetBox.Text = _currentDoctor.CabinetNumber;
            phoneBox.Text = _currentDoctor.Phone;
        }

        private void LoadUserData()
        {
            // Телефон уже загружен из Doctor, email не показываем для врача
        }

        private void Revalidate()
        {
            bool allValid = ValidateFullName() && ValidateSpecialization() && ValidateCabinet() && ValidatePhone() && ValidatePasswordChange();
            _hasChanges = HasChanges();

            _isValid = allValid;
            bool canSave = _isValid && _hasChanges;

            saveButton.IsEnabled = canSave;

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

            if (fullNameBox.Text.Trim() != _originalDoctor.FullName)
                hasChanges = true;
            if (specializationBox.Text.Trim() != _originalDoctor.Specialization)
                hasChanges = true;
            if (cabinetBox.Text.Trim() != _originalDoctor.CabinetNumber)
                hasChanges = true;

            string currentPhone = Regex.Replace(phoneBox.Text.Trim(), @"[\s\-\(\)]", "");
            if (currentPhone != _originalDoctor.Phone)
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

        private bool ValidateSpecialization()
        {
            string specialization = specializationBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(specialization))
            {
                specializationError.Text = "❌ Обязательное поле";
                specializationError.Foreground = Brushes.Red;
                specializationBox.BorderBrush = Brushes.Red;
                return false;
            }

            if (specialization.Length < 2)
            {
                specializationError.Text = "❌ Минимум 2 символа";
                specializationError.Foreground = Brushes.Red;
                specializationBox.BorderBrush = Brushes.Red;
                return false;
            }

            specializationError.Text = "✓ Корректно";
            specializationError.Foreground = Brushes.Green;
            specializationBox.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
            return true;
        }

        private bool ValidateCabinet()
        {
            string cabinet = cabinetBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(cabinet))
            {
                cabinetError.Text = "❌ Обязательное поле";
                cabinetError.Foreground = Brushes.Red;
                cabinetBox.BorderBrush = Brushes.Red;
                return false;
            }

            cabinetError.Text = "✓ Корректно";
            cabinetError.Foreground = Brushes.Green;
            cabinetBox.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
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

        private bool ValidatePasswordChange()
        {
            string currentPassword = currentPasswordBox.Password;
            string newPassword = newPasswordBox.Password;
            string confirmPassword = confirmPasswordBox.Password;

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                currentPasswordError.Text = "";
                newPasswordError.Text = "мин. 6 символов, 1 заглавная, 1 цифра";
                newPasswordError.Foreground = Brushes.Gray;
                confirmPasswordError.Text = "";
                return true;
            }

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
                if (!ValidateFullName() || !ValidateSpecialization() || !ValidateCabinet() || !ValidatePhone())
                {
                    MessageBox.Show("Заполните все обязательные поля корректно", "Ошибка");
                    return;
                }

                string newPhone = Regex.Replace(phoneBox.Text.Trim(), @"[\s\-\(\)]", "");

                // Обновляем данные врача
                _currentDoctor.FullName = fullNameBox.Text.Trim();
                _currentDoctor.Specialization = specializationBox.Text.Trim();
                _currentDoctor.CabinetNumber = cabinetBox.Text.Trim();
                _currentDoctor.Phone = newPhone;

                // Обновляем данные пользователя
                _currentUser.FullName = fullNameBox.Text.Trim();
                _currentUser.Phone = newPhone;

                string newPassword = newPasswordBox.Password;
                if (!string.IsNullOrWhiteSpace(newPassword))
                {
                    _currentDoctor.Password = newPassword;
                    _currentUser.Password = newPassword;
                }

                bool doctorResult = await _dataService.UpdateDoctorAsync(_currentDoctor);
                bool userResult = await _dataService.UpdateUserAsync(_currentUser);

                if (doctorResult && userResult)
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
        private void SpecializationBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void CabinetBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void PhoneBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void CurrentPasswordBox_PasswordChanged(object sender, RoutedEventArgs e) { }
        private void NewPasswordBox_PasswordChanged(object sender, RoutedEventArgs e) { }
        private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e) { }
    }
}