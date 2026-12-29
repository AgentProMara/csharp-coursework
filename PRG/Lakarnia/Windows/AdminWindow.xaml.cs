using Lakarnia.Models;
using Lakarnia.Services;
using Microsoft.Win32;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Lakarnia
{
    public partial class AdminWindow : Window
    {
        private DataService _dataService;
        private User _currentUser;
        private List<Appointment> _allAppointments;
        private List<User> _allUsers;
        private List<Doctor> _allDoctors;
        private List<User> _filteredUsers;
        private List<Doctor> _filteredDoctors;

        public AdminWindow(DataService dataService, User user)
        {
            InitializeComponent();
            _dataService = dataService;
            _currentUser = user;

            MinimizeButton.Click += (s, e) => this.WindowState = WindowState.Minimized;
            CloseButton.Click += (s, e) => this.Close();

            // Установка начального состояния кнопок (все неактивны)
            editAppointmentButton.IsEnabled = false;
            deleteAppointmentButton.IsEnabled = false;
            completeAppointmentButton.IsEnabled = false;

            editUserButton.IsEnabled = false;
            deleteUserButton.IsEnabled = false;

            editDoctorButton.IsEnabled = false;
            deleteDoctorButton.IsEnabled = false;
            editScheduleDoctorButton.IsEnabled = false;

            this.Closed += (s, e) =>
            {
                foreach (Window window in Application.Current.Windows)
                {
                    if (window is MainWindow mainWindow)
                    {
                        mainWindow.ShowAndClear();
                        mainWindow.Activate();
                        break;
                    }
                }
            };

            Loaded += async (s, e) => await LoadAllData();

            if (user != null)
                userInfoText.Text = $"Администратор: {user.FullName}";
            else
                userInfoText.Text = "Администратор";

            var timer = new System.Windows.Threading.DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += (s, e) => timeText.Text = DateTime.Now.ToString("HH:mm:ss");
            timer.Start();
        }

        // Обработчик двойного клика по строке DataGrid - предотвращает редактирование
        private void DataGridRow_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Ничего не делаем, просто предотвращаем редактирование
            e.Handled = true;
        }

        private async System.Threading.Tasks.Task LoadAllData()
        {
            await LoadAppointments();
            await LoadUsers();
            await LoadDoctors();
            await LoadStats();
            await LoadCharts();
        }

        private async System.Threading.Tasks.Task LoadAppointments()
        {
            try
            {
                _allAppointments = await _dataService.GetAllAppointmentsAsync();
                ApplyAppointmentsFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки записей: {ex.Message}", "Ошибка");
            }
        }

        private async System.Threading.Tasks.Task LoadUsers()
        {
            try
            {
                _allUsers = await _dataService.GetAllUsersAsync();
                _filteredUsers = new List<User>(_allUsers);
                ApplyUsersFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}", "Ошибка");
            }
        }
        private void UsersSearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyUsersFilter();
        private void ClearUsersSearch_Click(object sender, RoutedEventArgs e)
        {
            usersSearchBox.Text = "";
            ApplyUsersFilter();
        }
        private void ApplyDoctorsFilter()
        {
            if (_allDoctors == null) return;

            string searchText = doctorsSearchBox.Text?.ToLower().Trim() ?? "";

            if (string.IsNullOrWhiteSpace(searchText))
            {
                _filteredDoctors = new List<Doctor>(_allDoctors);
            }
            else
            {
                _filteredDoctors = _allDoctors.Where(d =>
                    d.FullName.ToLower().Contains(searchText) ||
                    d.Specialization.ToLower().Contains(searchText) ||
                    (d.Phone != null && d.Phone.ToLower().Contains(searchText))
                ).ToList();
            }

            doctorsGrid.ItemsSource = _filteredDoctors;
        }
        private void DoctorsSearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyDoctorsFilter();
        private void ClearDoctorsSearch_Click(object sender, RoutedEventArgs e)
        {
            doctorsSearchBox.Text = "";
            ApplyDoctorsFilter();
        }
        private void ApplyUsersFilter()
        {
            if (_allUsers == null) return;

            string searchText = usersSearchBox.Text?.ToLower().Trim() ?? "";

            if (string.IsNullOrWhiteSpace(searchText))
            {
                _filteredUsers = new List<User>(_allUsers);
            }
            else
            {
                _filteredUsers = _allUsers.Where(u =>
                    u.FullName.ToLower().Contains(searchText) ||
                    u.Phone.ToLower().Contains(searchText) ||
                    (u.Email != null && u.Email.ToLower().Contains(searchText))
                ).ToList();
            }

            usersGrid.ItemsSource = _filteredUsers.OrderBy(u => u.Role == "Admin" ? 0 : 1).ThenBy(u => u.Id).ToList();
        }

        public async System.Threading.Tasks.Task LoadDoctors()
        {
            try
            {
                _allDoctors = await _dataService.GetAllDoctorsAsync();
                doctorsGrid.ItemsSource = null;
                doctorsGrid.ItemsSource = _allDoctors;
                doctorsGrid.Items.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки врачей: {ex.Message}", "Ошибка");
            }
        }

        private async System.Threading.Tasks.Task LoadStats()
        {
            try
            {
                var dailyStats = await _dataService.GetDailyAppointmentsStatsAsync();
                dailyStatsGrid.ItemsSource = dailyStats.ToList();

                // Загружаем статистику по врачам
                var doctorStats = await _dataService.GetDoctorStatsAsync();
                doctorStatsGrid.ItemsSource = doctorStats.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки статистики: {ex.Message}", "Ошибка");
            }
        }

        private void ApplyAppointmentsFilter()
        {
            var filtered = _allAppointments;
            string searchText = searchBox.Text?.ToLower() ?? "";

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                filtered = filtered.Where(a =>
                    (a.Patient?.FullName?.ToLower().Contains(searchText) ?? false) ||
                    (a.Doctor?.FullName?.ToLower().Contains(searchText) ?? false) ||
                    (a.Diagnosis?.Name?.ToLower().Contains(searchText) ?? false)).ToList();
            }

            appointmentsGrid.ItemsSource = filtered.OrderByDescending(a => a.AppointmentDate);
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
            editAppointmentButton.IsEnabled = hasSelection;
            deleteAppointmentButton.IsEnabled = hasSelection;
            completeAppointmentButton.IsEnabled = hasSelection && ((Appointment)appointmentsGrid.SelectedItem).IsCompleted == false;
        }

        private void UsersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            bool hasSelection = usersGrid.SelectedItem != null;
            editUserButton.IsEnabled = hasSelection;
            deleteUserButton.IsEnabled = hasSelection;
        }

        private void DoctorsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            bool hasSelection = doctorsGrid.SelectedItem != null;
            editDoctorButton.IsEnabled = hasSelection;
            deleteDoctorButton.IsEnabled = hasSelection;
            editScheduleDoctorButton.IsEnabled = hasSelection;
        }

        private async void AddAppointment_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new AppointmentDialog(_dataService, null, 0, true);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                await LoadAllData();
                statusText.Text = "Запись добавлена";
            }
        }

        private async void EditAppointment_Click(object sender, RoutedEventArgs e)
        {
            var selected = appointmentsGrid.SelectedItem as Appointment;
            if (selected == null)
            {
                MessageBox.Show("Выберите запись для редактирования", "Внимание");
                return;
            }

            var dialog = new EditAppointmentDialog(_dataService, selected);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                await LoadAllData();
                statusText.Text = "Запись обновлена";
            }
        }

        private async void DeleteAppointmentButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = appointmentsGrid.SelectedItem as Appointment;
            if (selected == null)
            {
                MessageBox.Show("Выберите запись для удаления", "Внимание");
                return;
            }

            if (MessageBox.Show($"Удалить запись для {selected.Patient?.FullName} от {selected.AppointmentDate:dd.MM.yyyy}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                bool success = await _dataService.DeleteAppointmentAsync(selected.Id);
                if (success)
                {
                    await LoadAllData();
                    statusText.Text = "Запись удалена";
                    appointmentsGrid.SelectedItem = null;
                }
                else MessageBox.Show("Ошибка при удалении", "Ошибка");
            }
        }

        private async void CompleteAppointment_Click(object sender, RoutedEventArgs e)
        {
            var selected = appointmentsGrid.SelectedItem as Appointment;
            if (selected == null)
            {
                MessageBox.Show("Выберите запись для завершения", "Внимание");
                return;
            }

            if (selected.IsCompleted)
            {
                MessageBox.Show("Эта запись уже завершена", "Внимание");
                return;
            }

            if (MessageBox.Show($"Завершить запись для {selected.Patient?.FullName}?\nДата: {selected.AppointmentDate:dd.MM.yyyy}\nВрач: {selected.Doctor?.FullName}",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                selected.IsCompleted = true;
                bool success = await _dataService.UpdateAppointmentAsync(selected);
                if (success)
                {
                    await LoadAllData();
                    statusText.Text = "Запись завершена";
                    appointmentsGrid.SelectedItem = null;
                }
            }
        }

        private async void AddUser_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new UserDialog(_dataService, null);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                await LoadAllData();
                statusText.Text = "Пользователь добавлен";
            }
        }

        private async void EditUser_Click(object sender, RoutedEventArgs e)
        {
            var selected = usersGrid.SelectedItem as User;
            if (selected == null)
            {
                MessageBox.Show("Выберите пользователя для редактирования", "Внимание");
                return;
            }

            if (selected.Role == "Admin")
            {
                MessageBox.Show("Нельзя редактировать администратора", "Ошибка");
                return;
            }

            var dialog = new UserDialog(_dataService, selected);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                await LoadAllData();
                statusText.Text = "Пользователь обновлён";
            }
        }

        private async void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            var selected = usersGrid.SelectedItem as User;
            if (selected == null)
            {
                MessageBox.Show("Выберите пользователя для удаления", "Внимание");
                return;
            }

            if (_currentUser != null && selected.Id == _currentUser.Id)
            {
                MessageBox.Show("Нельзя удалить самого себя", "Ошибка");
                return;
            }

            if (selected.Role == "Admin")
            {
                MessageBox.Show("Нельзя удалить администратора", "Ошибка");
                return;
            }

            if (MessageBox.Show($"Удалить пользователя {selected.FullName}?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                bool success = await _dataService.DeleteUserAsync(selected.Id);
                if (success)
                {
                    await LoadAllData();
                    statusText.Text = "Пользователь удалён";
                    usersGrid.SelectedItem = null;
                }
                else MessageBox.Show("Ошибка при удалении", "Ошибка");
            }
        }

        private async void AddDoctor_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new DoctorsManagementDialog(_dataService);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                await LoadAllData();
                statusText.Text = "Врач добавлен";
            }
        }

        private async void EditDoctor_Click(object sender, RoutedEventArgs e)
        {
            var selected = doctorsGrid.SelectedItem as Doctor;
            if (selected == null)
            {
                MessageBox.Show("Выберите врача для редактирования", "Внимание");
                return;
            }

            var dialog = new DoctorsManagementDialog(_dataService, selected);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                await LoadAllData();
                statusText.Text = "Врач обновлён";
                doctorsGrid.SelectedItem = null;
            }
        }

        private async void DeleteDoctor_Click(object sender, RoutedEventArgs e)
        {
            var selected = doctorsGrid.SelectedItem as Doctor;
            if (selected == null)
            {
                MessageBox.Show("Выберите врача для удаления", "Внимание");
                return;
            }

            if (MessageBox.Show($"Удалить врача {selected.FullName}?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                bool success = await _dataService.DeleteDoctorAsync(selected.Id);
                if (success)
                {
                    await LoadAllData();
                    statusText.Text = "Врач удалён";
                    doctorsGrid.SelectedItem = null;
                }
                else MessageBox.Show("Ошибка при удалении", "Ошибка");
            }
        }

        private async void ExportExcel_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "Excel файлы (*.xlsx)|*.xlsx|Все файлы (*.*)|*.*",
                FileName = $"Записи_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (dialog.ShowDialog() == true)
            {
                await ExportService.ExportToExcelAsync(_allAppointments, dialog.FileName);
                MessageBox.Show("Экспорт завершён", "Успех");
            }
        }

        private async void ExportPdf_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "PDF файлы (*.pdf)|*.pdf|Все файлы (*.*)|*.*",
                FileName = $"Отчет_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (dialog.ShowDialog() == true)
            {
                await ExportService.ExportToPdfAsync(_allAppointments, dialog.FileName);
                MessageBox.Show("Экспорт завершён", "Успех");
            }
        }

        private void Print_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var printDialog = new PrintDialog();
                if (printDialog.ShowDialog() == true)
                {
                    var cloneGrid = new DataGrid();
                    cloneGrid.ItemsSource = appointmentsGrid.ItemsSource;
                    cloneGrid.AutoGenerateColumns = false;
                    foreach (var column in appointmentsGrid.Columns)
                    {
                        cloneGrid.Columns.Add(column);
                    }
                    printDialog.PrintVisual(cloneGrid, "Отчёт по записям");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка печати: {ex.Message}", "Ошибка");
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
                "F1 - О программе\n" +
                "F5 - Обновить данные\n" +
                "Ctrl+E - Экспорт в Excel\n" +
                "Ctrl+P - Экспорт в PDF\n" +
                "Ctrl+Shift+P - Печать\n" +
                "Ctrl+Q - Выйти из аккаунта\n" +
                "Ctrl+H - Помощь\n" +
                "Alt+F4 - Выход из программы",
                "Помощь", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Выйти из аккаунта администратора?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (Application.Current is App app)
                {
                    app.ShowMainWindow();
                }
                this.Close();
            }
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Вы уверены, что хотите выйти из программы?", "Выход",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                Application.Current.Shutdown();
            }
        }

        private async System.Threading.Tasks.Task LoadCharts()
        {
            try
            {
                var dailyStats = await _dataService.GetDailyAppointmentsStatsAsync();
                var doctorStats = await _dataService.GetDoctorStatsAsync();

                DailyChart.Model = CreateDailyChart(dailyStats);
                DoctorChart.Model = CreateDoctorChart(doctorStats);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки графиков: {ex.Message}", "Ошибка");
            }
        }

        private PlotModel CreateDailyChart(Dictionary<string, int> data)
        {
            var plotModel = new PlotModel { Title = "Записи по дням", TitleFontSize = 16, TitleFontWeight = 700 };

            var categoryAxis = new CategoryAxis { Position = AxisPosition.Bottom, Title = "Дата", Angle = -45 };
            var valueAxis = new LinearAxis { Position = AxisPosition.Left, Title = "Количество записей", Minimum = 0 };

            var series = new LineSeries
            {
                Title = "Записи",
                Color = OxyColor.FromRgb(44, 83, 100),
                MarkerType = MarkerType.Circle,
                MarkerSize = 5,
                MarkerFill = OxyColor.FromRgb(44, 83, 100),
                MarkerStroke = OxyColors.White,
                MarkerStrokeThickness = 1.5
            };

            int index = 0;
            foreach (var item in data)
            {
                categoryAxis.Labels.Add(item.Key);
                series.Points.Add(new DataPoint(index, item.Value));
                index++;
            }

            plotModel.Axes.Add(categoryAxis);
            plotModel.Axes.Add(valueAxis);
            plotModel.Series.Add(series);

            return plotModel;
        }

        private PlotModel CreateDoctorChart(Dictionary<string, int> data)
        {
            var plotModel = new PlotModel { Title = "Загрузка врачей", TitleFontSize = 16, TitleFontWeight = 700 };

            var categoryAxis = new CategoryAxis { Position = AxisPosition.Bottom, Title = "Врач", Angle = -45 };
            var valueAxis = new LinearAxis { Position = AxisPosition.Left, Title = "Количество приёмов", Minimum = 0 };

            var series = new LineSeries
            {
                Title = "Приёмы",
                Color = OxyColor.FromRgb(255, 152, 0),
                MarkerType = MarkerType.Square,
                MarkerSize = 5,
                MarkerFill = OxyColor.FromRgb(255, 152, 0),
                MarkerStroke = OxyColors.White,
                MarkerStrokeThickness = 1.5
            };

            int index = 0;
            foreach (var item in data)
            {
                var label = item.Key.Length > 20 ? item.Key.Substring(0, 17) + "..." : item.Key;
                categoryAxis.Labels.Add(label);
                series.Points.Add(new DataPoint(index, item.Value));
                index++;
            }

            plotModel.Axes.Add(categoryAxis);
            plotModel.Axes.Add(valueAxis);
            plotModel.Series.Add(series);

            return plotModel;
        }

        private async void EditDoctorSchedule_Click(object sender, RoutedEventArgs e)
        {
            var selected = doctorsGrid.SelectedItem as Doctor;
            if (selected == null)
            {
                MessageBox.Show("Выберите врача", "Внимание");
                return;
            }

            var dialog = new DoctorScheduleDialog(_dataService, selected.Id);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                // Принудительно обновляем список врачей
                await LoadDoctors();
                statusText.Text = "Расписание обновлено";
            }
        }
        public async void RefreshData()
        {
            await LoadAllData();
            statusText.Text = "Данные обновлены";
        }
    }
}