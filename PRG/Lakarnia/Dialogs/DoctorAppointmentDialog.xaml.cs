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
    public partial class DoctorAppointmentDialog : Window
    {
        private DataService _dataService;
        private Doctor _currentDoctor;
        private List<User> _allPatients;
        private HashSet<DateTime> _workingDates;
        private HashSet<DateTime> _fullyBookedDates;
        private int _selectedPatientId;
        private TimeSpan _workingStart;
        private TimeSpan _workingEnd;
        private int _appointmentDuration = 30;
        private bool _hasSchedule = false;

        public DoctorAppointmentDialog(DataService dataService, Doctor doctor)
        {
            InitializeComponent();
            _dataService = dataService;
            _currentDoctor = doctor;
            _workingDates = new HashSet<DateTime>();
            _fullyBookedDates = new HashSet<DateTime>();

            calendar.IsEnabled = false;
            timeComboBox.IsEnabled = false;
            saveButton.IsEnabled = false;

            Loaded += async (s, e) => await LoadPatients();
        }

        private async System.Threading.Tasks.Task LoadPatients()
        {
            try
            {
                var allUsers = await _dataService.GetAllUsersAsync();
                _allPatients = allUsers.Where(u => u.Role == "Patient" && u.IsActive).ToList();
                patientComboBox.ItemsSource = _allPatients;
                patientComboBox.DisplayMemberPath = "FullName";
                patientComboBox.SelectedValuePath = "Id";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пациентов: {ex.Message}", "Ошибка");
            }
        }

        private async void PatientComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedPatient = patientComboBox.SelectedItem as User;
            if (selectedPatient == null)
            {
                calendar.IsEnabled = false;
                timeComboBox.IsEnabled = false;
                dateBorder.IsEnabled = false;
                saveButton.IsEnabled = false;
                patientHint.Text = "выберите пациента";
                patientHint.Foreground = new SolidColorBrush(Color.FromRgb(107, 165, 201));
                return;
            }

            _selectedPatientId = selectedPatient.Id;
            patientHint.Text = $"✅ пациент выбран: {selectedPatient.FullName}";
            patientHint.Foreground = Brushes.Green;

            // Проверяем наличие расписания у врача
            await CheckDoctorSchedule();
        }

        private async System.Threading.Tasks.Task CheckDoctorSchedule()
        {
            var schedules = await _dataService.GetDoctorSchedulesAsync(_currentDoctor.Id);

            if (schedules == null || !schedules.Any())
            {
                // Нет расписания - блокируем всё и показываем сообщение
                _hasSchedule = false;
                calendar.IsEnabled = false;
                timeComboBox.IsEnabled = false;
                dateBorder.IsEnabled = false;
                saveButton.IsEnabled = false;

                patientHint.Text = $"⚠️ У вас не задано расписание! Составьте расписание во вкладке 'Моё расписание'.";
                patientHint.Foreground = Brushes.Red;
                dateTimeHint.Text = "❌ расписание не задано";
                dateTimeHint.Foreground = Brushes.Red;
                return;
            }

            _hasSchedule = true;
            await LoadDoctorSchedule(schedules);
            calendar.IsEnabled = true;
            dateBorder.IsEnabled = true;
            dateTimeHint.Text = "выберите дату в календаре";
            dateTimeHint.Foreground = new SolidColorBrush(Color.FromRgb(107, 165, 201));
        }

        private async System.Threading.Tasks.Task LoadDoctorSchedule(List<DoctorSchedule> schedules)
        {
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
        }

        private async System.Threading.Tasks.Task UpdateFullyBookedDates()
        {
            _fullyBookedDates.Clear();

            var schedules = await _dataService.GetDoctorSchedulesAsync(_currentDoctor.Id);
            if (schedules == null || !schedules.Any()) return;

            var scheduleByDay = schedules.ToDictionary(s => s.DayOfWeek, s => s);

            for (int i = 0; i < 90; i++)
            {
                var date = DateTime.Today.AddDays(i);
                if (!scheduleByDay.ContainsKey(date.DayOfWeek)) continue;

                var schedule = scheduleByDay[date.DayOfWeek];
                var existingAppointments = await _dataService.GetAppointmentsByDoctorIdAsync(_currentDoctor.Id);
                var appointmentsOnDate = existingAppointments.Where(a => a.AppointmentDate.Date == date.Date).ToList();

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
            if (!_hasSchedule)
            {
                dateTimeHint.Text = "❌ расписание не задано";
                dateTimeHint.Foreground = Brushes.Red;
                return;
            }

            UpdateSelectedDateText(selectedDate);

            var schedules = await _dataService.GetDoctorSchedulesAsync(_currentDoctor.Id);
            var schedule = schedules?.FirstOrDefault(s => s.DayOfWeek == selectedDate.DayOfWeek);

            if (schedule == null)
            {
                timeComboBox.IsEnabled = false;
                dateTimeHint.Text = "❌ вы не работаете в этот день";
                dateTimeHint.Foreground = Brushes.Red;
                return;
            }

            _workingStart = schedule.StartTime;
            _workingEnd = schedule.EndTime;

            var existingAppointments = await _dataService.GetAppointmentsByDoctorIdAsync(_currentDoctor.Id);
            var bookedTimes = existingAppointments
                .Where(a => a.AppointmentDate.Date == selectedDate.Date)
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
                timeComboBox.SelectedIndex = 0;
                dateTimeHint.Text = "✅ можно выбрать дату и время";
                dateTimeHint.Foreground = Brushes.Green;
            }
            else
            {
                timeComboBox.IsEnabled = false;
                dateTimeHint.Text = "❌ на эту дату все записи заняты";
                dateTimeHint.Foreground = Brushes.Red;
            }

            UpdateSaveButtonState();
        }

        private void TimeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateSaveButtonState();
        }

        private void UpdateSaveButtonState()
        {
            bool patientSelected = _selectedPatientId != 0;
            bool hasValidSchedule = _hasSchedule;
            bool dateSelected = calendar.SelectedDate.HasValue;
            bool timeSelected = timeComboBox.SelectedItem != null && timeComboBox.IsEnabled;

            saveButton.IsEnabled = patientSelected && hasValidSchedule && dateSelected && timeSelected;
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!saveButton.IsEnabled) return;

            try
            {
                if (_selectedPatientId == 0)
                {
                    MessageBox.Show("Выберите пациента", "Ошибка");
                    return;
                }

                if (!_hasSchedule)
                {
                    MessageBox.Show("У вас не задано расписание! Обратитесь к администратору.", "Ошибка");
                    return;
                }

                if (!calendar.SelectedDate.HasValue)
                {
                    MessageBox.Show("Выберите дату", "Ошибка");
                    return;
                }

                var selectedTimeItem = timeComboBox.SelectedItem as ComboBoxItem;
                if (selectedTimeItem == null)
                {
                    MessageBox.Show("Выберите время", "Ошибка");
                    return;
                }

                DateTime selectedDate = calendar.SelectedDate.Value;
                string selectedTime = selectedTimeItem.Content.ToString();

                var schedules = await _dataService.GetDoctorSchedulesAsync(_currentDoctor.Id);
                var schedule = schedules?.FirstOrDefault(s => s.DayOfWeek == selectedDate.DayOfWeek);

                if (schedule == null)
                {
                    MessageBox.Show("Вы не работаете в выбранный день", "Ошибка");
                    return;
                }

                bool isFree = await _dataService.IsTimeSlotFreeAsync(_currentDoctor.Id, selectedDate, selectedTime);
                if (!isFree)
                {
                    MessageBox.Show("Это время уже занято. Выберите другое время.", "Ошибка");
                    return;
                }

                var appointment = new Appointment
                {
                    PatientId = _selectedPatientId,
                    DoctorId = _currentDoctor.Id,
                    AppointmentDate = selectedDate,
                    StartTime = selectedTime,
                    IsCompleted = false
                };

                if (TimeSpan.TryParse(selectedTime, out TimeSpan startTime))
                {
                    var endTime = startTime.Add(TimeSpan.FromMinutes(schedule.AppointmentDuration));
                    appointment.EndTime = endTime.ToString(@"hh\:mm");
                }

                bool success = await _dataService.AddAppointmentAsync(appointment);

                if (success)
                {
                    MessageBox.Show("Запись успешно создана!", "Успех");
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Не удалось сохранить запись. Возможно, время уже занято.", "Ошибка");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}