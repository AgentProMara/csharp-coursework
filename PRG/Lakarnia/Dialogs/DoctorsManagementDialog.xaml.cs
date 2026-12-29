using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Lakarnia.Models;
using Lakarnia.Services;

namespace Lakarnia
{
    public partial class DoctorsManagementDialog : Window
    {
        private DataService _dataService;
        private Doctor _editingDoctor;
        private Doctor _originalDoctor; // Для отслеживания изменений
        private bool _isNewDoctor;

        public DoctorsManagementDialog(DataService dataService, Doctor doctor = null)
        {
            InitializeComponent();
            _dataService = dataService;
            _editingDoctor = doctor;
            _isNewDoctor = (doctor == null);

            if (!_isNewDoctor)
            {
                TitleText.Text = "✏️ Редактирование врача";
                // Сохраняем оригинальные данные
                _originalDoctor = new Doctor
                {
                    Id = doctor.Id,
                    FullName = doctor.FullName,
                    Specialization = doctor.Specialization,
                    Phone = doctor.Phone,
                    CabinetNumber = doctor.CabinetNumber,
                    Password = doctor.Password,
                    IsActive = doctor.IsActive
                };
                LoadDoctorData();
            }
            else
            {
                TitleText.Text = "➕ Добавление врача";
                _originalDoctor = null;
            }

            fullNameBox.TextChanged += (s, e) => { ValidateFullName(); CheckForChanges(); };
            specializationBox.TextChanged += (s, e) => { ValidateSpecialization(); CheckForChanges(); };
            phoneBox.TextChanged += (s, e) => { ValidatePhone(); CheckForChanges(); };
            passwordBox.PasswordChanged += (s, e) => { ValidatePassword(); CheckForChanges(); };
            cabinetBox.TextChanged += (s, e) => { ValidateCabinet(); CheckForChanges(); };

            // Изначально кнопка неактивна
            saveButton.IsEnabled = false;
        }

        private void CheckForChanges()
        {
            if (_isNewDoctor)
            {
                bool allValid = ValidateFullName() && ValidateSpecialization() &&
                                 ValidatePhone() && ValidatePassword() && ValidateCabinet();
                saveButton.IsEnabled = allValid;
            }
            else
            {
                bool hasChanges = false;

                if (fullNameBox.Text.Trim() != _originalDoctor.FullName)
                    hasChanges = true;
                if (specializationBox.Text.Trim() != _originalDoctor.Specialization)
                    hasChanges = true;
                if (Regex.Replace(phoneBox.Text.Trim(), @"[\s\-\(\)]", "") != _originalDoctor.Phone)
                    hasChanges = true;
                if (!string.IsNullOrWhiteSpace(passwordBox.Password) && passwordBox.Password != _originalDoctor.Password)
                    hasChanges = true;
                if (cabinetBox.Text.Trim() != _originalDoctor.CabinetNumber)
                    hasChanges = true;

                bool allValid = ValidateFullName() && ValidateSpecialization() &&
                                 ValidatePhone() && ValidateCabinet();
                bool canSave = hasChanges && allValid;

                saveButton.IsEnabled = canSave;
            }
        }

        private void LoadDoctorData()
        {
            fullNameBox.Text = _editingDoctor.FullName;
            specializationBox.Text = _editingDoctor.Specialization;
            phoneBox.Text = _editingDoctor.Phone;
            cabinetBox.Text = _editingDoctor.CabinetNumber;

            ValidateFullName();
            ValidateSpecialization();
            ValidatePhone();
            ValidateCabinet();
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

            if (specialization.Length < 3)
            {
                specializationError.Text = "❌ Специализация должна содержать минимум 3 символа";
                specializationError.Foreground = Brushes.Red;
                specializationBox.BorderBrush = Brushes.Red;
                return false;
            }

            if (Regex.IsMatch(specialization, @"\d"))
            {
                specializationError.Text = "❌ Специализация не может содержать цифры";
                specializationError.Foreground = Brushes.Red;
                specializationBox.BorderBrush = Brushes.Red;
                return false;
            }

            specializationError.Text = "✓ Корректно";
            specializationError.Foreground = Brushes.Green;
            specializationBox.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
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

            if (_isNewDoctor && string.IsNullOrWhiteSpace(password))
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

            if (!_isNewDoctor && string.IsNullOrWhiteSpace(password))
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

            if (!Regex.IsMatch(cabinet, @"^\d{1,3}$"))
            {
                cabinetError.Text = "❌ Номер кабинета должен содержать только цифры (1-3 цифры)";
                cabinetError.Foreground = Brushes.Red;
                cabinetBox.BorderBrush = Brushes.Red;
                return false;
            }

            cabinetError.Text = "✓ Корректно";
            cabinetError.Foreground = Brushes.Green;
            cabinetBox.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 196, 222));
            return true;
        }

        private void FullNameBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void SpecializationBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void PhoneBox_TextChanged(object sender, TextChangedEventArgs e) { }
        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e) { }
        private void CabinetBox_TextChanged(object sender, TextChangedEventArgs e) { }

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

                if (!ValidateSpecialization())
                {
                    MessageBox.Show("Введите корректную специализацию (только буквы)", "Ошибка");
                    specializationBox.Focus();
                    return;
                }

                if (!ValidatePhone())
                {
                    MessageBox.Show("Введите корректный номер телефона в формате +375XXXXXXXXX", "Ошибка");
                    phoneBox.Focus();
                    return;
                }

                if (_isNewDoctor && !ValidatePassword())
                {
                    MessageBox.Show("Введите корректный пароль (мин. 6 символов, заглавная буква, цифра)", "Ошибка");
                    passwordBox.Focus();
                    return;
                }

                if (!ValidateCabinet())
                {
                    MessageBox.Show("Введите корректный номер кабинета (только цифры)", "Ошибка");
                    cabinetBox.Focus();
                    return;
                }

                string phone = phoneBox.Text.Trim();
                string cleanPhone = Regex.Replace(phone, @"[\s\-\(\)]", "");

                if (_isNewDoctor)
                {
                    var existingDoctor = await _dataService.GetDoctorByPhoneAsync(cleanPhone);
                    if (existingDoctor != null)
                    {
                        MessageBox.Show("Врач с таким номером телефона уже существует", "Ошибка");
                        phoneBox.Focus();
                        return;
                    }
                }

                var doctor = _editingDoctor ?? new Doctor();
                doctor.FullName = fullNameBox.Text.Trim();
                doctor.Specialization = specializationBox.Text.Trim();
                doctor.Phone = cleanPhone;
                doctor.CabinetNumber = cabinetBox.Text.Trim();
                doctor.IsActive = true;

                string password = passwordBox.Password;
                if (!string.IsNullOrWhiteSpace(password))
                {
                    doctor.Password = password;
                }

                bool success;
                if (_isNewDoctor)
                {
                    success = await _dataService.AddDoctorAsync(doctor);
                }
                else
                {
                    success = await _dataService.UpdateDoctorAsync(doctor);
                }

                if (success)
                {
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Ошибка при сохранении", "Ошибка");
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