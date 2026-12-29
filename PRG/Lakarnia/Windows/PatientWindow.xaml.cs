using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Lakarnia.Models;
using Lakarnia.Services;
using Lakarnia.Dialogs;

namespace Lakarnia
{
    public partial class PatientWindow : Window
    {
        private DataService _dataService;
        private User _currentUser;
        private List<Appointment> _userAppointments;
        private List<Appointment> _filteredAppointments;
        private List<Doctor> _doctors;
        private List<Doctor> _filteredDoctors;
        private System.Timers.Timer _clockTimer;
        public PatientWindow(DataService dataService, User user)
        {
            InitializeComponent();
            _dataService = dataService;
            _currentUser = user;

            MinimizeButton.Click += (s, e) => this.WindowState = WindowState.Minimized;
            CloseButton.Click += (s, e) => CloseButton_Click(s, e);

            Loaded += async (s, e) => await InitializePatientWindow();

            this.KeyDown += (s, e) =>
            {
                if (e.Key == Key.F5)
                    Refresh_Click(s, e);
                else if (e.Key == Key.E && Keyboard.Modifiers == ModifierKeys.Control)
                    ExportMyAppointments_Click(s, e);
                else if (e.Key == Key.N && Keyboard.Modifiers == ModifierKeys.Control)
                    NewAppointment_Click(s, e);
                else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
                    Settings_Click(s, e);
                else if (e.Key == Key.Q && Keyboard.Modifiers == ModifierKeys.Control)
                    Logout_Click(s, e);
                else if (e.Key == Key.F1)
                    About_Click(s, e);
                else if (e.Key == Key.H && Keyboard.Modifiers == ModifierKeys.Control)
                    Help_Click(s, e);
            };

            StartClock();

            // Кнопка отмены изначально неактивна
            cancelAppointmentButton.IsEnabled = false;
        }

        private async Task InitializePatientWindow()
        {
            try
            {
                await LoadUserAppointments();
                await LoadDoctors();
                UpdateStatusBar();
                UpdateUserInfo();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StartClock()
        {
            _clockTimer = new System.Timers.Timer(1000);
            _clockTimer.Elapsed += (s, e) =>
            {
                Dispatcher.Invoke(() =>
                {
                    timeText.Text = DateTime.Now.ToString("HH:mm:ss");
                });
            };
            _clockTimer.Start();
        }

        private void UpdateStatusBar()
        {
            if (statusText != null)
            {
                int activeCount = _userAppointments?.Count(a => !a.IsCompleted) ?? 0;
                int completedCount = _userAppointments?.Count(a => a.IsCompleted) ?? 0;
                statusText.Text = $"Активных: {activeCount} | Выполнено: {completedCount}";
            }
        }

        private void UpdateUserInfo()
        {
            if (userInfoText != null)
            {
                userInfoText.Text = $"Пациент: {_currentUser.FullName}";
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Выйти из аккаунта?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                _clockTimer?.Stop();
                if (Application.Current is App app)
                {
                    app.ShowMainWindow();
                }
                this.Close();
            }
        }

        private async Task LoadUserAppointments()
        {
            try
            {
                _userAppointments = await _dataService.GetAppointmentsByPatientIdAsync(_currentUser.Id);
                _filteredAppointments = new List<Appointment>(_userAppointments);
                myAppointmentsGrid.ItemsSource = _filteredAppointments;
                UpdateStatusBar();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки записей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadDoctors()
        {
            try
            {
                _doctors = await _dataService.GetAllDoctorsAsync();
                _filteredDoctors = new List<Doctor>(_doctors);
                doctorsGrid.ItemsSource = _filteredDoctors;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки врачей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SearchAppointmentsBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_userAppointments == null) return;

            string searchText = searchAppointmentsBox.Text?.ToLower().Trim() ?? "";

            if (string.IsNullOrWhiteSpace(searchText))
            {
                _filteredAppointments = new List<Appointment>(_userAppointments);
            }
            else
            {
                _filteredAppointments = _userAppointments.Where(a =>
                    (a.Doctor != null && a.Doctor.FullName.ToLower().Contains(searchText)) ||
                    (a.Treatment != null && a.Treatment.ToLower().Contains(searchText))
                ).ToList();
            }
            myAppointmentsGrid.ItemsSource = _filteredAppointments;
        }

        private void ClearAppointmentsSearch_Click(object sender, RoutedEventArgs e)
        {
            searchAppointmentsBox.Text = "";
            SearchAppointmentsBox_TextChanged(sender, null);
        }

        private void DoctorsSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_doctors == null) return;

            string searchText = doctorsSearchBox.Text?.ToLower().Trim() ?? "";

            if (string.IsNullOrWhiteSpace(searchText))
            {
                _filteredDoctors = new List<Doctor>(_doctors);
            }
            else
            {
                _filteredDoctors = _doctors.Where(d =>
                    d.FullName.ToLower().Contains(searchText) ||
                    d.Specialization.ToLower().Contains(searchText)
                ).ToList();
            }
            doctorsGrid.ItemsSource = _filteredDoctors;
        }

        private void AppointmentsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = myAppointmentsGrid.SelectedItem as Appointment;
            cancelAppointmentButton.IsEnabled = selected != null && !selected.IsCompleted;
            qrCodeButton.IsEnabled = selected != null;
        }

        private void DataGridRow_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
        }

        private void ViewDiagnosis_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var appointment = button?.Tag as Appointment;

            if (appointment == null) return;

            string treatment = appointment.Treatment ?? "Лечение не назначено";
            string doctorName = appointment.Doctor?.FullName ?? "Врач не указан";
            string date = appointment.AppointmentDate.ToString("dd.MM.yyyy");

            MessageBox.Show(
                $"🏥 ЛЕЧЕНИЕ\n\n" +
                $"Дата приёма: {date}\n" +
                $"Врач: {doctorName}\n\n" +
                $"💊 Назначенное лечение:\n{treatment}",
                "Лечение",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private async void NewAppointment_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new AppointmentDialog(_dataService, null, _currentUser.Id, false);
                dialog.Owner = this;
                var result = dialog.ShowDialog();

                if (result == true)
                {
                    await LoadUserAppointments();
                    statusText.Text = "Запись успешно создана!";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании записи: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void CancelAppointment_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var selectedAppointment = myAppointmentsGrid.SelectedItem as Appointment;
                if (selectedAppointment == null)
                {
                    MessageBox.Show("Выберите запись для отмены", "Предупреждение",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (selectedAppointment.IsCompleted)
                {
                    MessageBox.Show("Нельзя отменить выполненную запись", "Предупреждение",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var result = MessageBox.Show($"Отменить запись к {selectedAppointment.Doctor?.FullName} на {selectedAppointment.AppointmentDate:dd.MM.yyyy}?",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    bool success = await _dataService.CancelAppointmentAsync(selectedAppointment.Id);
                    if (success)
                    {
                        await LoadUserAppointments();
                        statusText.Text = "Запись отменена!";
                    }
                    else
                    {
                        MessageBox.Show("Не удалось отменить запись", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при отмене записи: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadUserAppointments();
                await LoadDoctors();
                UpdateStatusBar();
                statusText.Text = "Данные обновлены";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void Settings_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new UserSettingsDialog(_dataService, _currentUser);
                dialog.Owner = this;
                var result = dialog.ShowDialog();

                if (result == true)
                {
                    _currentUser = await _dataService.GetUserByIdAsync(_currentUser.Id);
                    await LoadUserAppointments();
                    UpdateUserInfo();
                    UpdateStatusBar();
                    statusText.Text = "Профиль обновлен!";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии настроек: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void ExportMyAppointments_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_userAppointments == null || _userAppointments.Count == 0)
                {
                    MessageBox.Show("Нет записей для экспорта", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Excel files (*.xlsx)|*.xlsx|CSV files (*.csv)|*.csv",
                    DefaultExt = "xlsx",
                    FileName = $"MyAppointments_{_currentUser.FullName}_{DateTime.Now:yyyyMMdd}"
                };

                if (dialog.ShowDialog() == true)
                {
                    await ExportService.ExportToExcelAsync(_userAppointments, dialog.FileName);
                    MessageBox.Show($"Экспорт выполнен в файл: {dialog.FileName}", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Выйти из аккаунта?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _clockTimer?.Stop();

                if (Application.Current is App app)
                {
                    app.ShowMainWindow();
                }
                else
                {
                    var mainWindow = new MainWindow();
                    mainWindow.Show();
                }

                Close();
            }
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Завершить работу программы?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _clockTimer?.Stop();
                Application.Current.Shutdown();
            }
        }

        private void About_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "🏥 ЛЯКАРНЯ\nВерсия 1.0\n\n" +
                "Учреждение здравоохранения\n" +
                "Современная медицина, забота о каждом\n\n" +
                "© 2026 Все права защищены",
                "О программе", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Help_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Справка по программе Лякарня\n\n" +
                "Горячие клавиши:\n" +
                "F5 - Обновить данные\n" +
                "Ctrl+N - Новая запись\n" +
                "Ctrl+E - Экспорт записей\n" +
                "Ctrl+S - Настройки профиля\n" +
                "Ctrl+Q - Выход из аккаунта\n" +
                "Ctrl+H - Помощь\n" +
                "F1 - О программе\n" +
                "Alt+F4 - Выход из программы\n\n" +
                "Возможности:\n" +
                "- Просмотр своих записей\n" +
                "- Запись к врачам\n" +
                "- Отмена записей\n" +
                "- Редактирование профиля\n" +
                "- Экспорт данных",
                "Помощь", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        protected override void OnClosed(EventArgs e)
        {
            _clockTimer?.Stop();
            _clockTimer?.Dispose();
            base.OnClosed(e);
        }

        private void ClearDoctorsSearch_Click(object sender, RoutedEventArgs e)
        {
            doctorsSearchBox.Text = "";
            DoctorsSearchBox_TextChanged(sender, null);
        }

        private async void ViewDoctorSchedule_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var doctor = button?.Tag as Doctor;

            if (doctor == null) return;

            try
            {
                var dialog = new DoctorScheduleViewDialog(_dataService, doctor.Id);
                dialog.Owner = this;
                dialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии расписания: {ex.Message}", "Ошибка");
            }
        }
        private void QrCode_Click(object sender, RoutedEventArgs e)
        {
            var selected = myAppointmentsGrid.SelectedItem as Appointment;
            if (selected == null) return;

            var dialog = new Dialogs.QrCodeDialog(selected);
            dialog.Owner = this;
            dialog.ShowDialog();
        }
    }
}