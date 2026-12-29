using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Lakarnia.Models;
using Lakarnia.Services;

namespace Lakarnia
{
    public partial class EditAppointmentDialog : Window
    {
        private DataService _dataService;
        private Appointment _originalAppointment;
        private List<Doctor> _doctors;
        private HashSet<DateTime> _workingDates;
        private HashSet<DateTime> _fullyBookedDates;
        private int _selectedDoctorId;
        private int _appointmentDuration = 30;
        private TimeSpan _workingStart;
        private TimeSpan _workingEnd;

        // Для отслеживания изменений
        private int _originalDoctorId;
        private DateTime? _originalDate;
        private string _originalTime;

        public EditAppointmentDialog(DataService dataService, Appointment appointment)
        {
            InitializeComponent();
            _dataService = dataService;
            _originalAppointment = appointment;

            // Сохраняем оригинальные значения
            _originalDoctorId = appointment.DoctorId;
            _originalDate = appointment.AppointmentDate;
            _originalTime = appointment.StartTime;

            _workingDates = new HashSet<DateTime>();
            _fullyBookedDates = new HashSet<DateTime>();

            // Показываем имя пациента (только для информации)
            patientNameText.Text = appointment.Patient?.FullName ?? "Неизвестно";

            // Кнопка "Сохранить" изначально неактивна
            saveButton.IsEnabled = false;

            Loaded += async (s, e) => await LoadFormData();
        }

        private async System.Threading.Tasks.Task LoadFormData()
        {
            await LoadDoctors();

            if (_doctors != null)
            {
                var doctor = _doctors.FirstOrDefault(d => d.Id == _originalAppointment.DoctorId);
                if (doctor != null)
                    doctorComboBox.SelectedItem = doctor;
            }

            await System.Threading.Tasks.Task.Delay(300);

            calendar.SelectedDate = _originalAppointment.AppointmentDate;
            UpdateSelectedDateText(_originalAppointment.AppointmentDate);

            await System.Threading.Tasks.Task.Delay(200);

            Calendar_DateSelected(null, _originalAppointment.AppointmentDate);

            for (int i = 0; i < timeComboBox.Items.Count; i++)
            {
                var item = timeComboBox.Items[i] as ComboBoxItem;
                if (item != null && item.Content.ToString() == _originalAppointment.StartTime)
                {
                    timeComboBox.SelectedIndex = i;
                    break;
                }
            }
        }

        private async System.Threading.Tasks.Task LoadDoctors()
        {
            try
            {
                _doctors = await _dataService.GetAllDoctorsAsync();
                doctorComboBox.ItemsSource = _doctors;
                doctorComboBox.DisplayMemberPath = "FullName";
                doctorComboBox.SelectedValuePath = "Id";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки врачей: {ex.Message}", "Ошибка");
            }
        }

        private void CheckForChanges()
        {
            // Получаем текущие значения
            int currentDoctorId = _selectedDoctorId;
            DateTime? currentDate = calendar.SelectedDate;
            string currentTime = (timeComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();

            bool hasChanges = false;

            if (currentDoctorId != _originalDoctorId && currentDoctorId != 0)
                hasChanges = true;

            if (currentDate != _originalDate && currentDate.HasValue)
                hasChanges = true;

            if (!string.IsNullOrEmpty(currentTime) && currentTime != _originalTime)
                hasChanges = true;

            // Проверка, что все поля валидны
            bool allFieldsValid = doctorComboBox.SelectedItem != null &&
                                   calendar.SelectedDate.HasValue &&
                                   timeComboBox.SelectedItem != null;

            saveButton.IsEnabled = hasChanges && allFieldsValid;
        }

        private async void DoctorComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedDoctor = doctorComboBox.SelectedItem as Doctor;
            if (selectedDoctor == null)
            {
                scheduleWarning.Visibility = Visibility.Collapsed;
                calendar.IsEnabled = false;
                timeComboBox.IsEnabled = false;
                dateBorder.IsEnabled = false;
                CheckForChanges();
                return;
            }

            _selectedDoctorId = selectedDoctor.Id;
            var schedules = await _dataService.GetDoctorSchedulesAsync(_selectedDoctorId);

            if (schedules == null || !schedules.Any())
            {
                scheduleWarning.Visibility = Visibility.Visible;
                scheduleWarning.Text = "❌ У выбранного врача не задано расписание!";
                calendar.IsEnabled = false;
                timeComboBox.IsEnabled = false;
                dateBorder.IsEnabled = false;
                CheckForChanges();
                return;
            }

            scheduleWarning.Visibility = Visibility.Collapsed;
            calendar.IsEnabled = true;
            dateBorder.IsEnabled = true;

            var workingDatesList = new List<DateTime>();
            for (int i = 0; i < 90; i++)
            {
                var date = DateTime.Today.AddDays(i);
                var schedule = schedules.FirstOrDefault(s => s.DayOfWeek == date.DayOfWeek);
                if (schedule != null)
                {
                    workingDatesList.Add(date);
                }
            }

            _workingDates = new HashSet<DateTime>(workingDatesList);
            await UpdateFullyBookedDates();

            calendar.SetAvailableDates(_workingDates);
            calendar.SetFullyBookedDates(_fullyBookedDates);

            timeComboBox.IsEnabled = false;
            timeComboBox.SelectedIndex = -1;

            CheckForChanges();
        }

        private async System.Threading.Tasks.Task UpdateFullyBookedDates()
        {
            _fullyBookedDates.Clear();

            if (_selectedDoctorId == 0) return;

            var schedules = await _dataService.GetDoctorSchedulesAsync(_selectedDoctorId);
            if (schedules == null || !schedules.Any()) return;

            var scheduleByDay = schedules.ToDictionary(s => s.DayOfWeek, s => s);

            for (int i = 0; i < 90; i++)
            {
                var date = DateTime.Today.AddDays(i);
                if (!scheduleByDay.ContainsKey(date.DayOfWeek)) continue;

                var schedule = scheduleByDay[date.DayOfWeek];
                var existingAppointments = await _dataService.GetAppointmentsByDoctorIdAsync(_selectedDoctorId);
                var appointmentsOnDate = existingAppointments.Where(a => a.AppointmentDate.Date == date.Date && a.Id != _originalAppointment.Id).ToList();

                int totalSlots = 0;
                var start = schedule.StartTime;
                var end = schedule.EndTime;

                for (var time = start; time < end; time = time.Add(TimeSpan.FromMinutes(_appointmentDuration)))
                {
                    totalSlots++;
                }

                if (appointmentsOnDate.Count >= totalSlots && totalSlots > 0)
                {
                    _fullyBookedDates.Add(date.Date);
                }
            }
        }

        private void UpdateSelectedDateText(DateTime? date)
        {
            if (date.HasValue)
            {
                selectedDateText.Text = date.Value.ToString("dd MMMM yyyy");
                selectedDateText.Foreground = new SolidColorBrush(Colors.Black);
            }
            else
            {
                selectedDateText.Text = "дата не выбрана";
                selectedDateText.Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102));
            }
        }

        private async void Calendar_DateSelected(object sender, DateTime selectedDate)
        {
            UpdateSelectedDateText(selectedDate);

            if (_selectedDoctorId == 0) return;

            var schedules = await _dataService.GetDoctorSchedulesAsync(_selectedDoctorId);
            var schedule = schedules?.FirstOrDefault(s => s.DayOfWeek == selectedDate.DayOfWeek);

            if (schedule == null)
            {
                timeComboBox.IsEnabled = false;
                CheckForChanges();
                return;
            }

            _workingStart = schedule.StartTime;
            _workingEnd = schedule.EndTime;

            var existingAppointments = await _dataService.GetAppointmentsByDoctorIdAsync(_selectedDoctorId);
            var bookedTimes = existingAppointments
                .Where(a => a.AppointmentDate.Date == selectedDate.Date && a.Id != _originalAppointment.Id)
                .Select(a => a.StartTime)
                .ToHashSet();

            timeComboBox.Items.Clear();

            for (var time = _workingStart; time < _workingEnd; time = time.Add(TimeSpan.FromMinutes(_appointmentDuration)))
            {
                var timeStr = time.ToString(@"hh\:mm");
                if (!bookedTimes.Contains(timeStr))
                {
                    timeComboBox.Items.Add(new ComboBoxItem { Content = timeStr });
                }
            }

            if (timeComboBox.Items.Count > 0)
            {
                timeComboBox.IsEnabled = true;
                // Пытаемся выбрать текущее время, если оно доступно
                bool found = false;
                for (int i = 0; i < timeComboBox.Items.Count; i++)
                {
                    var item = timeComboBox.Items[i] as ComboBoxItem;
                    if (item != null && item.Content.ToString() == _originalAppointment.StartTime)
                    {
                        timeComboBox.SelectedIndex = i;
                        found = true;
                        break;
                    }
                }
                if (!found && timeComboBox.Items.Count > 0)
                    timeComboBox.SelectedIndex = 0;
            }
            else
            {
                timeComboBox.IsEnabled = false;
            }

            CheckForChanges();
        }

        private void TimeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            CheckForChanges();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var selectedDoctor = doctorComboBox.SelectedItem as Doctor;
                if (selectedDoctor == null)
                {
                    MessageBox.Show("Выберите врача", "Ошибка");
                    return;
                }

                if (!calendar.SelectedDate.HasValue)
                {
                    MessageBox.Show("Выберите дату", "Ошибка");
                    return;
                }

                var selectedTime = timeComboBox.SelectedItem as ComboBoxItem;
                if (selectedTime == null)
                {
                    MessageBox.Show("Выберите время", "Ошибка");
                    return;
                }

                DateTime selectedDate = calendar.SelectedDate.Value;
                string selectedTimeStr = selectedTime.Content.ToString();

                // Проверяем, не занято ли новое время (исключая текущую запись)
                bool isFree = await _dataService.IsTimeSlotFreeAsync(selectedDoctor.Id, selectedDate, selectedTimeStr);

                if (!isFree && (selectedDate != _originalAppointment.AppointmentDate || selectedTimeStr != _originalAppointment.StartTime))
                {
                    MessageBox.Show("Это время уже занято другим пациентом. Выберите другое время.", "Ошибка");
                    return;
                }

                // Обновляем запись
                _originalAppointment.DoctorId = selectedDoctor.Id;
                _originalAppointment.AppointmentDate = selectedDate;
                _originalAppointment.StartTime = selectedTimeStr;

                bool success = await _dataService.UpdateAppointmentAsync(_originalAppointment);

                if (success)
                {
                    MessageBox.Show("Запись успешно обновлена!", "Успех");
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Ошибка при сохранении изменений", "Ошибка");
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