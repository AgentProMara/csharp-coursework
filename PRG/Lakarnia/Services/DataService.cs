using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Lakarnia.Models;

namespace Lakarnia.Services
{
    public class DataService
    {
        private LakarniaContext _context;
        public event EventHandler DataChanged;

        public DataService()
        {
            _context = new LakarniaContext();
        }

        // Users
        public async Task<List<User>> GetAllUsersAsync()
        {
            return await _context.Users.ToListAsync();
        }

        public async Task<User> GetUserByPhoneAsync(string phone)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Phone == phone);
        }

        public async Task<User> GetUserByIdAsync(int id)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<User> GetUserByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return null;
            return await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<bool> AddUserAsync(User user)
        {
            try
            {
                _context.Users.Add(user);
                await _context.SaveChangesAsync();
                DataChanged?.Invoke(this, EventArgs.Empty);
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка добавления пользователя: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> UpdateUserAsync(User user)
        {
            try
            {
                _context.Entry(user).State = EntityState.Modified;
                await _context.SaveChangesAsync();
                DataChanged?.Invoke(this, EventArgs.Empty);
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления пользователя: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeleteUserAsync(int userId)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);
                if (user != null)
                {
                    _context.Users.Remove(user);
                    await _context.SaveChangesAsync();
                    DataChanged?.Invoke(this, EventArgs.Empty);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка удаления пользователя: {ex.Message}");
                return false;
            }
        }

        // Doctors
        public async Task<List<Doctor>> GetAllDoctorsAsync()
        {
            var doctors = await _context.Doctors.Where(d => d.IsActive).ToListAsync();

            foreach (var doctor in doctors)
            {
                var schedules = await GetDoctorSchedulesAsync(doctor.Id);

                if (schedules != null && schedules.Any())
                {
                    var scheduleTexts = new List<string>();
                    foreach (var s in schedules)
                    {
                        string dayName = GetDayName(s.DayOfWeek);
                        scheduleTexts.Add($"{dayName}: {s.StartTime:hh\\:mm}-{s.EndTime:hh\\:mm}");
                    }
                    doctor.WorkSchedule = string.Join(", ", scheduleTexts);
                }
                else
                {
                    doctor.WorkSchedule = "Не указано";
                }
            }

            return doctors;
        }

        private string GetDayName(DayOfWeek day)
        {
            switch (day)
            {
                case DayOfWeek.Monday: return "Пн";
                case DayOfWeek.Tuesday: return "Вт";
                case DayOfWeek.Wednesday: return "Ср";
                case DayOfWeek.Thursday: return "Чт";
                case DayOfWeek.Friday: return "Пт";
                case DayOfWeek.Saturday: return "Сб";
                case DayOfWeek.Sunday: return "Вс";
                default: return day.ToString();
            }
        }

        public async Task<Doctor> GetDoctorByIdWithSchedulesAsync(int id)
        {
            return await _context.Doctors
                .Include(d => d.Schedules)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<bool> UpdateDoctorAsync(Doctor doctor)
        {
            try
            {
                using (var context = new LakarniaContext())
                {
                    var existingDoctor = await context.Doctors
                        .Include(d => d.Schedules)
                        .FirstOrDefaultAsync(d => d.Id == doctor.Id);

                    if (existingDoctor != null)
                    {
                        existingDoctor.FullName = doctor.FullName;
                        existingDoctor.Specialization = doctor.Specialization;
                        existingDoctor.Phone = doctor.Phone;
                        existingDoctor.CabinetNumber = doctor.CabinetNumber;
                        existingDoctor.IsActive = doctor.IsActive;

                        if (!string.IsNullOrWhiteSpace(doctor.Password))
                        {
                            existingDoctor.Password = doctor.Password;
                        }

                        // Сохраняем существующее расписание (не трогаем его)
                        // WorkSchedule будет обновлено отдельно при сохранении расписания

                        await context.SaveChangesAsync();
                    }
                }

                DataChanged?.Invoke(this, EventArgs.Empty);
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления врача: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeleteDoctorAsync(int doctorId)
        {
            try
            {
                var doctor = await _context.Doctors.FindAsync(doctorId);
                if (doctor != null)
                {
                    doctor.IsActive = false;
                    await _context.SaveChangesAsync();
                    DataChanged?.Invoke(this, EventArgs.Empty);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка удаления врача: {ex.Message}");
                return false;
            }
        }

        // Appointments
        public async Task<List<Appointment>> GetAllAppointmentsAsync()
        {
            return await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.Diagnosis)
                .ToListAsync();
        }

        public async Task<List<Appointment>> GetAppointmentsByPatientIdAsync(int patientId)
        {
            return await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.Diagnosis)
                .Where(a => a.PatientId == patientId)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();
        }

        public async Task<List<Appointment>> GetAppointmentsByDoctorIdAsync(int doctorId)
        {
            return await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Include(a => a.Diagnosis)
                .Where(a => a.DoctorId == doctorId)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();
        }

        public async Task<bool> IsTimeSlotAvailableAsync(int doctorId, DateTime date, string time, int? excludeAppointmentId = null)
        {
            var query = _context.Appointments
                .Where(a => a.DoctorId == doctorId &&
                            a.AppointmentDate.Date == date.Date &&
                            a.StartTime == time);

            if (excludeAppointmentId.HasValue)
            {
                query = query.Where(a => a.Id != excludeAppointmentId.Value);
            }

            return !await query.AnyAsync();
        }

        public async Task<bool> AddAppointmentAsync(Appointment appointment)
        {
            try
            {
                // Проверяем, существует ли уже запись на это время
                var existingAppointment = await _context.Appointments
                    .FirstOrDefaultAsync(a => a.DoctorId == appointment.DoctorId &&
                                               a.AppointmentDate.Date == appointment.AppointmentDate.Date &&
                                               a.StartTime == appointment.StartTime);

                if (existingAppointment != null)
                {
                    System.Diagnostics.Debug.WriteLine($"❌ Время {appointment.StartTime} на дату {appointment.AppointmentDate:yyyy-MM-dd} уже занято");
                    return false;
                }

                // Получаем расписание врача для расчета EndTime
                var schedule = await _context.DoctorSchedules
                    .FirstOrDefaultAsync(s => s.DoctorId == appointment.DoctorId &&
                                               s.DayOfWeek == appointment.AppointmentDate.DayOfWeek);

                if (schedule != null && TimeSpan.TryParse(appointment.StartTime, out TimeSpan startTime))
                {
                    var endTime = startTime.Add(TimeSpan.FromMinutes(schedule.AppointmentDuration));
                    appointment.EndTime = endTime.ToString(@"hh\:mm");
                }

                _context.Appointments.Add(appointment);
                await _context.SaveChangesAsync();

                System.Diagnostics.Debug.WriteLine($"✅ Запись успешно сохранена: Пациент {appointment.PatientId}, Врач {appointment.DoctorId}, {appointment.AppointmentDate:yyyy-MM-dd} {appointment.StartTime}");

                DataChanged?.Invoke(this, EventArgs.Empty);
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Ошибка добавления записи: {ex.Message}");
                return false;
            }
        }
        public async Task<bool> IsTimeSlotFreeAsync(int doctorId, DateTime date, string time)
        {
            var existing = await _context.Appointments
                .FirstOrDefaultAsync(a => a.DoctorId == doctorId &&
                                           a.AppointmentDate.Date == date.Date &&
                                           a.StartTime == time);
            return existing == null;
        }

        public async Task<bool> UpdateAppointmentAsync(Appointment appointment)
        {
            try
            {
                _context.Entry(appointment).State = EntityState.Modified;
                await _context.SaveChangesAsync();
                DataChanged?.Invoke(this, EventArgs.Empty);
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка обновления записи: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeleteAppointmentAsync(int appointmentId)
        {
            try
            {
                var appointment = await _context.Appointments.FindAsync(appointmentId);
                if (appointment != null)
                {
                    _context.Appointments.Remove(appointment);
                    await _context.SaveChangesAsync();
                    DataChanged?.Invoke(this, EventArgs.Empty);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка удаления записи: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> CancelAppointmentAsync(int appointmentId)
        {
            return await DeleteAppointmentAsync(appointmentId);
        }

        public async Task<bool> UpdateAppointmentDiagnosisAsync(int appointmentId, int diagnosisId, string notes)
        {
            try
            {
                var appointment = await _context.Appointments.FindAsync(appointmentId);
                if (appointment != null)
                {
                    appointment.DiagnosisId = diagnosisId;
                    appointment.Notes = notes;
                    await _context.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch { return false; }
        }

        // Diagnoses
        public async Task<List<Diagnosis>> GetAllDiagnosesAsync()
        {
            return await _context.Diagnostics.Where(d => d.IsActive).ToListAsync();
        }

        // Doctor Schedule Methods
        public bool IsDoctorAvailableAt(int doctorId, DateTime appointmentDateTime)
        {
            try
            {
                using (var context = new LakarniaContext())
                {
                    var dayOfWeek = appointmentDateTime.DayOfWeek;
                    var timeOfDay = appointmentDateTime.TimeOfDay;

                    var schedule = context.DoctorSchedules
                        .FirstOrDefault(s => s.DoctorId == doctorId && s.DayOfWeek == dayOfWeek);

                    if (schedule == null)
                        return false;

                    return timeOfDay >= schedule.StartTime && timeOfDay <= schedule.EndTime;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка проверки доступности врача: {ex.Message}");
                return false;
            }
        }

        public async Task<List<DoctorSchedule>> GetDoctorSchedulesAsync(int doctorId)
        {
            return await _context.DoctorSchedules
                .Where(s => s.DoctorId == doctorId)
                .ToListAsync();
        }

        public async Task<bool> SaveDoctorSchedulesAsync(int doctorId, List<DoctorSchedule> newSchedules)
        {
            try
            {
                var oldSchedules = _context.DoctorSchedules.Where(s => s.DoctorId == doctorId);
                _context.DoctorSchedules.RemoveRange(oldSchedules);

                foreach (var schedule in newSchedules)
                {
                    schedule.Id = 0;
                    schedule.DoctorId = doctorId;
                    _context.DoctorSchedules.Add(schedule);
                }

                // Обновляем WorkSchedule у врача для отображения в таблице
                var doctor = await _context.Doctors.FindAsync(doctorId);
                if (doctor != null)
                {
                    if (newSchedules.Any())
                    {
                        var scheduleTexts = newSchedules.Select(s => $"{GetDayName(s.DayOfWeek)}: {s.StartTime:hh\\:mm}-{s.EndTime:hh\\:mm}");
                        doctor.WorkSchedule = string.Join(", ", scheduleTexts);
                    }
                    else
                    {
                        doctor.WorkSchedule = "Не указано";
                    }
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка сохранения расписания: {ex.Message}");
                return false;
            }
        }

        public async Task<string> GetDoctorWorkScheduleAsync(int doctorId)
        {
            var doctor = await _context.Doctors.FindAsync(doctorId);
            return doctor?.WorkSchedule ?? "Расписание не задано";
        }

        public async Task<bool> DeleteDoctorScheduleAsync(int scheduleId)
        {
            try
            {
                var schedule = await _context.DoctorSchedules.FindAsync(scheduleId);
                if (schedule != null)
                {
                    _context.DoctorSchedules.Remove(schedule);
                    await _context.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка удаления расписания: {ex.Message}");
                return false;
            }
        }

        public async Task<List<string>> GetAvailableTimeSlotsAsync(int doctorId, DateTime date)
        {
            var schedule = await _context.DoctorSchedules
                .FirstOrDefaultAsync(s => s.DoctorId == doctorId && s.DayOfWeek == date.DayOfWeek);

            if (schedule == null)
                return new List<string>();

            var existingAppointments = await _context.Appointments
                .Where(a => a.DoctorId == doctorId && a.AppointmentDate.Date == date.Date)
                .Select(a => a.StartTime)
                .ToListAsync();

            var availableSlots = new List<string>();
            var start = schedule.StartTime;
            var end = schedule.EndTime;

            for (var time = start; time < end; time = time.Add(TimeSpan.FromHours(1)))
            {
                var timeStr = time.ToString(@"hh\:mm");
                if (!existingAppointments.Contains(timeStr))
                {
                    availableSlots.Add(timeStr);
                }
            }

            return availableSlots;
        }

        // Statistics
        public async Task<Dictionary<string, int>> GetDailyAppointmentsStatsAsync()
        {
            var appointments = await GetAllAppointmentsAsync();
            return appointments
                .GroupBy(a => a.AppointmentDate.Date)
                .OrderByDescending(g => g.Key)
                .Take(7)
                .ToDictionary(g => g.Key.ToString("dd.MM.yyyy"), g => g.Count());
        }

        public async Task<Dictionary<string, int>> GetDoctorStatsAsync()
        {
            var appointments = await GetAllAppointmentsAsync();
            return appointments
                .Where(a => a.Doctor != null)
                .GroupBy(a => a.Doctor.FullName)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        // Получить рабочие дни врача (даты, когда он работает)
        public async Task<List<DateTime>> GetDoctorWorkingDaysAsync(int doctorId, int daysAhead = 90)
        {
            var schedules = await GetDoctorSchedulesAsync(doctorId);
            if (!schedules.Any()) return new List<DateTime>();

            var workingDays = new List<DateTime>();
            var startDate = DateTime.Today;

            for (int i = 0; i < daysAhead; i++)
            {
                var date = startDate.AddDays(i);
                var schedule = schedules.FirstOrDefault(s => s.DayOfWeek == date.DayOfWeek);
                if (schedule != null)
                {
                    workingDays.Add(date);
                }
            }

            return workingDays;
        }

        // Класс для результата проверки доступности времени
        public class TimeSlotAvailability
        {
            public bool IsAvailable { get; set; }
            public string Reason { get; set; }
            public int Duration { get; set; }
        }

        // Проверить доступность временного слота
        public async Task<TimeSlotAvailability> CheckTimeSlotAvailabilityAsync(int doctorId, DateTime date, string time, int? excludeAppointmentId = null)
        {
            var result = new TimeSlotAvailability { IsAvailable = false };

            // Получаем расписание врача на этот день недели
            var schedule = await _context.DoctorSchedules
                .FirstOrDefaultAsync(s => s.DoctorId == doctorId && s.DayOfWeek == date.DayOfWeek);

            if (schedule == null)
            {
                result.Reason = "❌ врач не работает в этот день";
                return result;
            }

            result.Duration = schedule.AppointmentDuration;

            // Проверяем, что время входит в рабочие часы
            if (!TimeSpan.TryParse(time, out TimeSpan timeSpan))
            {
                result.Reason = "❌ неверный формат времени";
                return result;
            }

            if (timeSpan < schedule.StartTime)
            {
                result.Reason = $"❌ рабочий день начинается в {schedule.StartTime:hh\\:mm}";
                return result;
            }

            if (timeSpan.Add(TimeSpan.FromMinutes(schedule.AppointmentDuration)) > schedule.EndTime)
            {
                result.Reason = $"❌ приём должен закончиться до {schedule.EndTime:hh\\:mm}";
                return result;
            }

            // Проверяем, не занято ли это время
            var existingAppointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.DoctorId == doctorId &&
                                           a.AppointmentDate.Date == date.Date &&
                                           a.StartTime == time &&
                                           (excludeAppointmentId == null || a.Id != excludeAppointmentId));

            if (existingAppointment != null)
            {
                result.Reason = "⏰ это время уже занято";
                return result;
            }

            result.IsAvailable = true;
            result.Reason = $"✅ свободно (длительность приёма: {schedule.AppointmentDuration} мин)";
            return result;
        }

        public async Task<Doctor> GetDoctorByPhoneAsync(string phone)
        {
            return await _context.Doctors.FirstOrDefaultAsync(d => d.Phone == phone && d.IsActive);
        }

        public async Task<bool> AddDoctorAsync(Doctor doctor)
        {
            try
            {
                _context.Doctors.Add(doctor);
                await _context.SaveChangesAsync();
                DataChanged?.Invoke(this, EventArgs.Empty);
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка добавления врача: {ex.Message}");
                return false;
            }
        }

        public async Task<Doctor> GetDoctorByIdAsync(int id)
        {
            using (var context = new LakarniaContext())
            {
                var doctor = await context.Doctors
                    .Include(d => d.Schedules)
                    .FirstOrDefaultAsync(d => d.Id == id);

                if (doctor != null)
                {
                    if (doctor.Schedules != null && doctor.Schedules.Any())
                    {
                        var orderedSchedules = doctor.Schedules.OrderBy(s => s.DayOfWeek);
                        var scheduleTexts = orderedSchedules.Select(s => $"{GetDayName(s.DayOfWeek)}: {s.StartTime:hh\\:mm}-{s.EndTime:hh\\:mm}");
                        doctor.WorkSchedule = string.Join(", ", scheduleTexts);
                    }
                    else
                    {
                        doctor.WorkSchedule = "Расписание не указано";
                    }
                }

                return doctor;
            }
        }
        public async Task<Doctor> RefreshDoctorAsync(int doctorId)
        {
            // Отсоединяем существующие отслеживаемые сущности
            var tracked = _context.ChangeTracker.Entries<Doctor>()
                .FirstOrDefault(e => e.Entity.Id == doctorId);
            if (tracked != null)
            {
                _context.Entry(tracked.Entity).State = EntityState.Detached;
            }

            // Загружаем свежие данные
            return await _context.Doctors
                .Include(d => d.Schedules)
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == doctorId);
        }
        public async Task<bool> UpdateAppointmentDiagnosisTextAsync(int appointmentId, string diagnosisText, string notes)
        {
            try
            {
                var appointment = await _context.Appointments.FindAsync(appointmentId);
                if (appointment != null)
                {
                    appointment.DiagnosisText = diagnosisText;
                    appointment.Notes = notes;  // Примечания врача (жалобы)
                    appointment.DiagnosisId = null;
                    await _context.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch { return false; }
        }
        public async Task<bool> UpdateAppointmentTreatmentAsync(int appointmentId, string treatment)
        {
            try
            {
                var appointment = await _context.Appointments.FindAsync(appointmentId);
                if (appointment != null)
                {
                    appointment.Treatment = treatment;
                    await _context.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch { return false; }
        }
    }
}