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
    public partial class AppointmentDialog : Window
    {
        private DataService _dataService;
        private Appointment _editingAppointment;
        private int _patientId;
        private List<User> _patients;
        private List<Doctor> _doctors;
        private HashSet<DateTime> _workingDates;
        private HashSet<DateTime> _fullyBookedDates;
        private int _selectedDoctorId;
        private bool _isAdmin;
        private TimeSpan _workingStart;
        private TimeSpan _workingEnd;
        private int _appointmentDuration = 30;

        // Для отслеживания изменений при редактировании
        private int _originalPatientId;
        private int _originalDoctorId;
        private DateTime? _originalDate;
        private string _originalTime;

        public AppointmentDialog(DataService dataService, Appointment appointment = null, int patientId = 0, bool isAdmin = false)
        {
            InitializeComponent();
            _dataService = dataService;
            _editingAppointment = appointment;
            _patientId = patientId;
            _isAdmin = isAdmin;
            _workingDates = new HashSet<DateTime>();
            _fullyBookedDates = new HashSet<DateTime>();

            // Изначально календарь и время неактивны
            calendar.IsEnabled = false;
            timeComboBox.IsEnabled = false;

            // Кнопка "Сохранить" изначально неактивна
            saveButton.IsEnabled = false;
            saveButton.Background = new SolidColorBrush(Color.FromRgb(176, 196, 222));
            saveButton.Opacity = 0.6;

            // Настройка видимости для пациента
            if (_isAdmin)
            {
                UserLabel.Visibility = Visibility.Visible;
                userComboBox.Visibility = Visibility.Visible;
                userHint.Visibility = Visibility.Visible;
                userHint.Text = "выберите пациента";
                userHint.Style = (Style)FindResource("HintText");
                doctorComboBox.IsEnabled = false;
                doctorHint.Text = "сначала выберите пациента";
                doctorHint.Style = (Style)FindResource("HintText");
                dateTimeHint.Text = "сначала выберите пациента";
                dateTimeHint.Style = (Style)FindResource("HintText");
            }
            else
            {
                UserLabel.Visibility = Visibility.Collapsed;
                userComboBox.Visibility = Visibility.Collapsed;
                userHint.Visibility = Visibility.Collapsed;
                doctorComboBox.IsEnabled = true;
                doctorHint.Text = "выберите врача";
                doctorHint.Style = (Style)FindResource("HintText");
                dateTimeHint.Text = "сначала выберите врача";
                dateTimeHint.Style = (Style)FindResource("HintText");
            }

            if (_editingAppointment != null)
            {
                TitleText.Text = "✏️ Редактирование записи";
            }

            Loaded += async (s, e) => await LoadFormData();
        }

        private async System.Threading.Tasks.Task LoadFormData()
        {
            if (_isAdmin)
            {
                await LoadPatients();
            }
            await LoadDoctors();

            if (_editingAppointment != null)
            {
                await LoadAppointmentData();
            }
        }

        private async System.Threading.Tasks.Task LoadPatients()
        {
            try
            {
                _patients = await _dataService.GetAllUsersAsync();
                userComboBox.ItemsSource = _patients.Where(u => u.Role == "Patient" && u.IsActive).ToList();
                userComboBox.DisplayMemberPath = "FullName";
                userComboBox.SelectedValuePath = "Id";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пациентов: {ex.Message}", "Ошибка");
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

        private void UserComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedUser = userComboBox.SelectedItem as User;
            if (selectedUser != null)
            {
                _patientId = selectedUser.Id;
                userHint.Style = (Style)FindResource("SuccessHintText");
                userHint.Text = "✅ пациент выбран";

                doctorComboBox.IsEnabled = true;
                doctorHint.Style = (Style)FindResource("HintText");
                doctorHint.Text = "выберите врача";

                dateTimeHint.Style = (Style)FindResource("HintText");
                dateTimeHint.Text = "сначала выберите врача";

                dateBorder.IsEnabled = false;
            }

            UpdateSaveButtonState();
        }

        private async void DoctorComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedDoctor = doctorComboBox.SelectedItem as Doctor;
            if (selectedDoctor == null)
            {
                scheduleWarning.Visibility = Visibility.Collapsed;
                scheduleWarning.Text = "";
                calendar.IsEnabled = false;
                timeComboBox.IsEnabled = false;
                dateBorder.IsEnabled = false;
                dateTimeHint.Style = (Style)FindResource("HintText");
                dateTimeHint.Text = "сначала выберите врача";
                doctorHint.Style = (Style)FindResource("HintText");
                doctorHint.Text = "выберите врача";
                UpdateSaveButtonState();
                return;
            }

            _selectedDoctorId = selectedDoctor.Id;
            var schedules = await _dataService.GetDoctorSchedulesAsync(_selectedDoctorId);

            if (schedules == null || !schedules.Any())
            {
                scheduleWarning.Visibility = Visibility.Visible;
                scheduleWarning.Text = "❌ У выбранного врача не задано расписание! Обратитесь к администратору.";
                calendar.IsEnabled = false;
                timeComboBox.IsEnabled = false;
                dateBorder.IsEnabled = false;
                dateTimeHint.Style = (Style)FindResource("ErrorHintText");
                dateTimeHint.Text = "у выбранного врача не задано расписание";
                doctorHint.Style = (Style)FindResource("SuccessHintText");
                doctorHint.Text = "✅ врач выбран";
                UpdateSaveButtonState();
                return;
            }

            scheduleWarning.Visibility = Visibility.Collapsed;
            scheduleWarning.Text = "";
            calendar.IsEnabled = true;
            dateBorder.IsEnabled = true;

            doctorHint.Style = (Style)FindResource("SuccessHintText");
            doctorHint.Text = "✅ врач выбран";

            dateTimeHint.Style = (Style)FindResource("HintText");
            dateTimeHint.Text = "выберите дату в календаре";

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

            UpdateSaveButtonState();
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
            UpdateSelectedDateText(selectedDate);

            if (_selectedDoctorId == 0) return;

            var schedules = await _dataService.GetDoctorSchedulesAsync(_selectedDoctorId);
            var schedule = schedules?.FirstOrDefault(s => s.DayOfWeek == selectedDate.DayOfWeek);

            if (schedule == null)
            {
                timeComboBox.IsEnabled = false;
                dateTimeHint.Style = (Style)FindResource("ErrorHintText");
                dateTimeHint.Text = "❌ врач не работает в этот день";
                if (_editingAppointment != null)
                    CheckForChanges();
                else
                    UpdateSaveButtonState();
                return;
            }

            _workingStart = schedule.StartTime;
            _workingEnd = schedule.EndTime;

            var existingAppointments = await _dataService.GetAppointmentsByDoctorIdAsync(_selectedDoctorId);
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
                dateTimeHint.Style = (Style)FindResource("SuccessHintText");
                dateTimeHint.Text = "✅ можно выбрать дату и время";
                timeStatusText.Text = "";
            }
            else
            {
                timeComboBox.IsEnabled = false;
                dateTimeHint.Style = (Style)FindResource("ErrorHintText");
                dateTimeHint.Text = "❌ на эту дату все записи заняты";
            }

            // ВАЖНО: для редактирования вызываем CheckForChanges, для новой записи UpdateSaveButtonState
            if (_editingAppointment != null)
                CheckForChanges();
            else
                UpdateSaveButtonState();
        }

        private void TimeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_editingAppointment != null)
                CheckForChanges();
            else
                UpdateSaveButtonState();
        }

        private async System.Threading.Tasks.Task LoadAppointmentData()
        {
            if (_editingAppointment == null) return;

            // Сохраняем оригинальные значения ДО загрузки
            _originalPatientId = _editingAppointment.PatientId;
            _originalDoctorId = _editingAppointment.DoctorId;
            _originalDate = _editingAppointment.AppointmentDate;
            _originalTime = _editingAppointment.StartTime;

            if (_isAdmin && _editingAppointment.PatientId > 0 && _patients != null)
            {
                var patient = _patients.FirstOrDefault(p => p.Id == _editingAppointment.PatientId);
                if (patient != null)
                {
                    userComboBox.SelectedItem = patient;
                    userHint.Style = (Style)FindResource("SuccessHintText");
                    userHint.Text = "✅ пациент выбран";
                }
            }

            if (_editingAppointment.DoctorId > 0 && _doctors != null)
            {
                var doctor = _doctors.FirstOrDefault(d => d.Id == _editingAppointment.DoctorId);
                if (doctor != null)
                {
                    doctorComboBox.SelectedItem = doctor;
                }
            }

            await System.Threading.Tasks.Task.Delay(500);

            calendar.SelectedDate = _editingAppointment.AppointmentDate;
            UpdateSelectedDateText(_editingAppointment.AppointmentDate);

            await System.Threading.Tasks.Task.Delay(100);

            Calendar_DateSelected(null, _editingAppointment.AppointmentDate);

            for (int i = 0; i < timeComboBox.Items.Count; i++)
            {
                var item = timeComboBox.Items[i] as ComboBoxItem;
                if (item != null && item.Content.ToString() == _editingAppointment.StartTime)
                {
                    timeComboBox.SelectedIndex = i;
                    break;
                }
            }

            // При редактировании кнопка "Сохранить" изначально неактивна
            saveButton.IsEnabled = false;
            saveButton.Background = new SolidColorBrush(Color.FromRgb(176, 196, 222));
            saveButton.Opacity = 0.6;
        }

        private void CheckForChanges()
        {
            // Только для режима редактирования
            if (_editingAppointment == null) return;

            // Получаем текущие значения
            int currentPatientId = _patientId;
            if (_isAdmin && userComboBox.SelectedItem != null)
            {
                currentPatientId = ((User)userComboBox.SelectedItem).Id;
            }

            int currentDoctorId = _selectedDoctorId;
            DateTime? currentDate = calendar.SelectedDate;
            string currentTime = (timeComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();

            System.Diagnostics.Debug.WriteLine($"=== CheckForChanges ===");
            System.Diagnostics.Debug.WriteLine($"Original: Patient={_originalPatientId}, Doctor={_originalDoctorId}, Date={_originalDate}, Time={_originalTime}");
            System.Diagnostics.Debug.WriteLine($"Current:  Patient={currentPatientId}, Doctor={currentDoctorId}, Date={currentDate}, Time={currentTime}");

            bool hasChanges = false;

            if (_isAdmin && currentPatientId != _originalPatientId && currentPatientId != 0)
            {
                System.Diagnostics.Debug.WriteLine($"-> Изменён пациент");
                hasChanges = true;
            }

            if (currentDoctorId != _originalDoctorId && currentDoctorId != 0)
            {
                System.Diagnostics.Debug.WriteLine($"-> Изменён врач");
                hasChanges = true;
            }

            if (currentDate != _originalDate && currentDate.HasValue)
            {
                System.Diagnostics.Debug.WriteLine($"-> Изменена дата");
                hasChanges = true;
            }

            if (!string.IsNullOrEmpty(currentTime) && currentTime != _originalTime)
            {
                System.Diagnostics.Debug.WriteLine($"-> Изменено время");
                hasChanges = true;
            }

            // Проверка, что все поля валидны
            bool allFieldsValid = CheckAllFieldsValid();

            saveButton.IsEnabled = hasChanges && allFieldsValid;

            System.Diagnostics.Debug.WriteLine($"hasChanges={hasChanges}, allFieldsValid={allFieldsValid}, saveEnabled={saveButton.IsEnabled}");

            if (saveButton.IsEnabled)
            {
                saveButton.Background = new SolidColorBrush(Color.FromRgb(44, 83, 100));
                saveButton.Opacity = 1;
            }
            else
            {
                saveButton.Background = new SolidColorBrush(Color.FromRgb(176, 196, 222));
                saveButton.Opacity = 0.6;
            }
        }

        private bool CheckAllFieldsValid()
        {
            bool patientSelected = !_isAdmin || (_isAdmin && userComboBox.SelectedItem != null);
            if (!_isAdmin && _patientId == 0)
                patientSelected = false;

            bool doctorSelected = doctorComboBox.SelectedItem != null;
            bool dateSelected = calendar.SelectedDate.HasValue;
            bool timeSelected = timeComboBox.SelectedItem != null && timeComboBox.IsEnabled == true;
            bool hasSchedule = calendar.IsEnabled == true;

            return patientSelected && doctorSelected && dateSelected && timeSelected && hasSchedule;
        }

        private void UpdateSaveButtonState()
        {
            // Для редактирования используем логику отслеживания изменений
            if (_editingAppointment != null)
            {
                CheckForChanges();
                return;
            }

            // Для новой записи: проверяем, что все поля выбраны
            bool canSave = false;

            bool patientSelected = !_isAdmin || (_isAdmin && userComboBox.SelectedItem != null);
            if (!_isAdmin && _patientId == 0)
                patientSelected = false;

            bool doctorSelected = doctorComboBox.SelectedItem != null;
            bool dateSelected = calendar.SelectedDate.HasValue;
            bool timeSelected = timeComboBox.SelectedItem != null && timeComboBox.IsEnabled == true;
            bool hasSchedule = calendar.IsEnabled == true;

            canSave = patientSelected && doctorSelected && dateSelected && timeSelected && hasSchedule;

            saveButton.IsEnabled = canSave;

            if (canSave)
            {
                saveButton.Background = new SolidColorBrush(Color.FromRgb(44, 83, 100));
                saveButton.Opacity = 1;
            }
            else
            {
                saveButton.Background = new SolidColorBrush(Color.FromRgb(176, 196, 222));
                saveButton.Opacity = 0.6;
            }
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. Проверка пациента
                int patientId = _patientId;
                if (_isAdmin)
                {
                    var selectedPatient = userComboBox.SelectedItem as User;
                    if (selectedPatient == null)
                    {
                        MessageBox.Show("Выберите пациента", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    patientId = selectedPatient.Id;
                }
                else if (patientId == 0)
                {
                    MessageBox.Show("Ошибка: не выбран пациент", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 2. Проверка врача
                var selectedDoctor = doctorComboBox.SelectedItem as Doctor;
                if (selectedDoctor == null)
                {
                    MessageBox.Show("Выберите врача", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 3. Проверка даты
                if (!calendar.SelectedDate.HasValue)
                {
                    MessageBox.Show("Выберите дату в календаре", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 4. Проверка времени
                var selectedTimeItem = timeComboBox.SelectedItem as ComboBoxItem;
                if (selectedTimeItem == null)
                {
                    MessageBox.Show("Выберите время", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                DateTime selectedDate = calendar.SelectedDate.Value;
                string selectedTime = selectedTimeItem.Content.ToString();

                // 5. Проверка расписания врача
                var schedules = await _dataService.GetDoctorSchedulesAsync(selectedDoctor.Id);
                var schedule = schedules?.FirstOrDefault(s => s.DayOfWeek == selectedDate.DayOfWeek);

                if (schedule == null)
                {
                    MessageBox.Show("Врач не работает в выбранный день", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 6. Проверка, не занято ли время
                bool isFree = await _dataService.IsTimeSlotFreeAsync(selectedDoctor.Id, selectedDate, selectedTime);

                if (!isFree)
                {
                    MessageBox.Show("Это время уже занято. Пожалуйста, выберите другое время.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 7. Создание и сохранение записи
                var appointment = _editingAppointment ?? new Appointment();
                appointment.PatientId = patientId;
                appointment.DoctorId = selectedDoctor.Id;
                appointment.AppointmentDate = selectedDate;
                appointment.StartTime = selectedTime;
                appointment.IsCompleted = false;

                // Рассчитываем время окончания
                if (TimeSpan.TryParse(selectedTime, out TimeSpan startTime))
                {
                    var endTime = startTime.Add(TimeSpan.FromMinutes(schedule.AppointmentDuration));
                    appointment.EndTime = endTime.ToString(@"hh\:mm");
                }

                bool success;
                if (_editingAppointment == null)
                {
                    success = await _dataService.AddAppointmentAsync(appointment);
                }
                else
                {
                    appointment.Id = _editingAppointment.Id;
                    success = await _dataService.UpdateAppointmentAsync(appointment);
                }

                if (success)
                {
                    MessageBox.Show("Запись успешно сохранена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Не удалось сохранить запись. Возможно, выбранное время уже занято другим пациентом.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}