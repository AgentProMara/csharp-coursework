using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Lakarnia.Models;
using Lakarnia.Services;

namespace Lakarnia
{
    public partial class DoctorWindow : Window
    {
        private DataService _dataService;
        private Doctor _currentDoctor;
        private List<Appointment> _allAppointments;
        private List<Appointment> _filteredAppointments;
        private List<Diagnosis> _diagnoses;
        private System.Timers.Timer _clockTimer;

        public DoctorWindow(DataService dataService, Doctor doctor)
        {
            InitializeComponent();
            _dataService = dataService;
            _currentDoctor = doctor;

            MinimizeButton.Click += (s, e) => this.WindowState = WindowState.Minimized;
            CloseButton.Click += (s, e) => CloseButton_Click(s, e);

            Loaded += async (s, e) => await InitializeDoctorWindow();

            this.KeyDown += (s, e) =>
            {
                if (e.Key == Key.F5)
                    Refresh_Click(s, e);
                else if (e.Key == Key.E && Keyboard.Modifiers == ModifierKeys.Control)
                    ExportAppointments_Click(s, e);
                else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
                    Settings_Click(s, e);
                else if (e.Key == Key.Q && Keyboard.Modifiers == ModifierKeys.Control)
                    Logout_Click(s, e);
                else if (e.Key == Key.F1)
                    About_Click(s, e);
                else if (e.Key == Key.H && Keyboard.Modifiers == ModifierKeys.Control)
                    Help_Click(s, e);
                else if (e.Key == Key.N && Keyboard.Modifiers == ModifierKeys.Control)
                    NewAppointment_Click(s, e);
            };

            StartClock();
            UpdateDoctorInfo();
        }

        private async System.Threading.Tasks.Task InitializeDoctorWindow()
        {
            try
            {
                await LoadAppointments();
                await LoadDiagnoses();
                await LoadSchedule();
                UpdateStatusBar();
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

        private void UpdateDoctorInfo()
        {
            if (doctorInfoText != null)
            {
                doctorInfoText.Text = $"Доктор: {_currentDoctor.FullName} | {_currentDoctor.Specialization} | Каб. {_currentDoctor.CabinetNumber}";
            }
        }

        private void UpdateStatusBar()
        {
            if (statusText != null)
            {
                int activeCount = _allAppointments?.Count(a => !a.IsCompleted) ?? 0;
                int completedCount = _allAppointments?.Count(a => a.IsCompleted) ?? 0;
                statusText.Text = $"Активных: {activeCount} | Завершено: {completedCount} | Всего: {_allAppointments?.Count ?? 0}";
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

        private async System.Threading.Tasks.Task LoadAppointments()
        {
            try
            {
                _allAppointments = await _dataService.GetAppointmentsByDoctorIdAsync(_currentDoctor.Id);

                // Добавляем свойства для отображения статуса диагноза и лечения
                foreach (var app in _allAppointments)
                {
                    // IsDiagnosisSet - есть ли диагноз
                    app.IsDiagnosisSet = (app.DiagnosisId.HasValue && app.DiagnosisId > 0) || !string.IsNullOrWhiteSpace(app.DiagnosisText);
                    // IsTreatmentSet - есть ли лечение (проверяем поле Treatment)
                    app.IsTreatmentSet = !string.IsNullOrWhiteSpace(app.Treatment);

                    // Устанавливаем статусы для отображения в таблице
                    app.DiagnosisStatus = app.IsDiagnosisSet ? "✅ назначен" : "❌ не назначен";
                    app.DiagnosisColor = app.IsDiagnosisSet ? Brushes.Green : Brushes.Red;
                    app.TreatmentStatus = app.IsTreatmentSet ? "✅ назначено" : "❌ не назначено";
                    app.TreatmentColor = app.IsTreatmentSet ? Brushes.Green : Brushes.Red;
                }

                _filteredAppointments = new List<Appointment>(_allAppointments);
                ApplyAppointmentsFilter();
                UpdateStatusBar();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки записей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async System.Threading.Tasks.Task LoadDiagnoses()
        {
            try
            {
                _diagnoses = await _dataService.GetAllDiagnosesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки диагнозов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async System.Threading.Tasks.Task LoadSchedule()
        {
            try
            {
                var schedules = await _dataService.GetDoctorSchedulesAsync(_currentDoctor.Id);
                if (schedules != null && schedules.Any())
                {
                    var scheduleItems = schedules.OrderBy(s => s.DayOfWeek).Select(s => new
                    {
                        DayName = GetDayName(s.DayOfWeek),
                        TimeRange = $"{s.StartTime:hh\\:mm} - {s.EndTime:hh\\:mm}",
                        Duration = s.AppointmentDuration
                    }).ToList();
                    scheduleItemsControl.ItemsSource = scheduleItems;
                    scheduleInfoText.Text = $"Расписание на {scheduleItems.Count} дней";
                }
                else
                {
                    scheduleItemsControl.ItemsSource = null;
                    scheduleInfoText.Text = "❌ Расписание не задано. Нажмите кнопку 'Редактировать расписание'";
                }
            }
            catch (Exception ex)
            {
                scheduleItemsControl.ItemsSource = null;
                scheduleInfoText.Text = $"Ошибка загрузки: {ex.Message}";
            }
        }

        private string GetDayName(DayOfWeek day)
        {
            switch (day)
            {
                case DayOfWeek.Monday: return "Понедельник";
                case DayOfWeek.Tuesday: return "Вторник";
                case DayOfWeek.Wednesday: return "Среда";
                case DayOfWeek.Thursday: return "Четверг";
                case DayOfWeek.Friday: return "Пятница";
                case DayOfWeek.Saturday: return "Суббота";
                case DayOfWeek.Sunday: return "Воскресенье";
                default: return day.ToString();
            }
        }

        private void ApplyAppointmentsFilter()
        {
            var filtered = _allAppointments;
            string searchText = searchBox.Text?.ToLower() ?? "";

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                filtered = filtered.Where(a =>
                    (a.Patient?.FullName?.ToLower().Contains(searchText) ?? false)).ToList();
            }

            appointmentsGrid.ItemsSource = filtered.OrderByDescending(a => a.AppointmentDate).ThenBy(a => a.StartTime);
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyAppointmentsFilter();

        private void ClearSearch_Click(object sender, RoutedEventArgs e)
        {
            searchBox.Text = "";
            ApplyAppointmentsFilter();
        }

        private void AppointmentsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            bool hasSelection = appointmentsGrid.SelectedItem != null;
            var selected = appointmentsGrid.SelectedItem as Appointment;

            bool canEdit = hasSelection && selected != null && !selected.IsCompleted;

            setDiagnosisButton.IsEnabled = canEdit;
            setTreatmentButton.IsEnabled = canEdit;
            completeAppointmentButton.IsEnabled = canEdit;
        }

        private void DataGridRow_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
        }

        private async void NewAppointment_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new DoctorAppointmentDialog(_dataService, _currentDoctor);
                dialog.Owner = this;
                if (dialog.ShowDialog() == true)
                {
                    await LoadAppointments();
                    statusText.Text = "Запись создана!";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании записи: {ex.Message}", "Ошибка");
            }
        }

        private async void SetDiagnosis_Click(object sender, RoutedEventArgs e)
        {
            var selected = appointmentsGrid.SelectedItem as Appointment;
            if (selected == null || selected.IsCompleted)
            {
                MessageBox.Show("Выберите активную запись", "Внимание");
                return;
            }

            var dialog = new DiagnosisDialog(_dataService, selected, _diagnoses);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                await LoadAppointments();
                statusText.Text = "Диагноз поставлен!";
            }
        }

        private async void SetTreatment_Click(object sender, RoutedEventArgs e)
        {
            var selected = appointmentsGrid.SelectedItem as Appointment;
            if (selected == null || selected.IsCompleted)
            {
                MessageBox.Show("Выберите активную запись", "Внимание");
                return;
            }

            var dialog = new TreatmentDialog(_dataService, selected);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                await LoadAppointments();
                statusText.Text = "Лечение назначено!";
            }
        }

        private async void CompleteAppointment_Click(object sender, RoutedEventArgs e)
        {
            var selected = appointmentsGrid.SelectedItem as Appointment;
            if (selected == null || selected.IsCompleted) return;

            if (MessageBox.Show($"Завершить приём пациента {selected.Patient?.FullName}?\nДата: {selected.AppointmentDate:dd.MM.yyyy}",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                selected.IsCompleted = true;
                bool success = await _dataService.UpdateAppointmentAsync(selected);
                if (success)
                {
                    await LoadAppointments();
                    statusText.Text = "Приём завершён!";
                }
                else
                {
                    MessageBox.Show("Ошибка при завершении приёма", "Ошибка");
                }
            }
        }

        private async void EditScheduleButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new DoctorScheduleDialog(_dataService, _currentDoctor.Id);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                await LoadSchedule();
                statusText.Text = "Расписание обновлено!";
                MessageBox.Show("Расписание успешно обновлено", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadAppointments();
                await LoadSchedule();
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
                var user = await _dataService.GetUserByIdAsync(_currentDoctor.Id);
                if (user != null)
                {
                    var dialog = new DoctorSettingsDialog(_dataService, _currentDoctor, user);
                    dialog.Owner = this;
                    var result = dialog.ShowDialog();

                    if (result == true)
                    {
                        _currentDoctor = await _dataService.GetDoctorByIdAsync(_currentDoctor.Id);
                        UpdateDoctorInfo();
                        statusText.Text = "Профиль обновлён!";
                    }
                }
                else
                {
                    MessageBox.Show("Не удалось загрузить данные пользователя", "Ошибка");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии настроек: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void ExportAppointments_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_allAppointments == null || _allAppointments.Count == 0)
                {
                    MessageBox.Show("Нет записей для экспорта", "Информация",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Excel files (*.xlsx)|*.xlsx|CSV files (*.csv)|*.csv",
                    DefaultExt = "xlsx",
                    FileName = $"DoctorAppointments_{_currentDoctor.FullName}_{DateTime.Now:yyyyMMdd}"
                };

                if (dialog.ShowDialog() == true)
                {
                    await ExportService.ExportToExcelAsync(_allAppointments, dialog.FileName);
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
                "Кабинет врача\n\n" +
                "© 2026 Все права защищены",
                "О программе", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Help_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Справка по программе Лякарня - Кабинет врача\n\n" +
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
                "- Просмотр записей к врачу\n" +
                "- Создание новых записей\n" +
                "- Постановка диагноза\n" +
                "- Назначение лечения\n" +
                "- Завершение приёма\n" +
                "- Редактирование расписания\n" +
                "- Экспорт данных",
                "Помощь", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        protected override void OnClosed(EventArgs e)
        {
            _clockTimer?.Stop();
            _clockTimer?.Dispose();
            base.OnClosed(e);
        }
    }
}