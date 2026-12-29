using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace Lakarnia.Models
{
    public static class DatabaseInitializer
    {
        public static void Initialize(LakarniaContext context)
        {
            context.Database.EnsureCreated();

            if (context.Users.Any())
                return;

            // Администратор
            var admin = new User
            {
                FullName = "Администратор системы",
                Phone = "+375296666666",
                Password = "Admin123",
                Email = "admin@lakarnia.by",
                BirthDate = new DateTime(1980, 1, 1),
                Role = "Admin",
                RegistrationDate = DateTime.Now,
                IsActive = true
            };
            context.Users.Add(admin);

            context.SaveChanges();

            // Тестовый пациент
            var patient = new User
            {
                FullName = "Тестовый Пациент Марат",
                Phone = "+375291234567",
                Password = "Patient123",
                Email = "patient@test.by",
                BirthDate = new DateTime(1990, 5, 15),
                Role = "Patient",
                RegistrationDate = DateTime.Now,
                IsActive = true
            };
            context.Users.Add(patient);

            // Тестовый врач
            var doctor = new Doctor
            {
                FullName = "Тестовый Врач Олег",
                Specialization = "Терапевт",
                Phone = "+375293334455",
                Password = "Doctor123",
                CabinetNumber = "101",
                WorkSchedule = "Не указано",
                IsActive = true
            };
            context.Doctors.Add(doctor);

            context.SaveChanges();

            // Инициализация диагнозов
            if (!context.Diagnostics.Any())
            {
                var diagnoses = new[]
                {
                    new Diagnosis { Name = "ОРВИ", Description = "Острая респираторная вирусная инфекция", IsActive = true },
                    new Diagnosis { Name = "Грипп", Description = "Вирусное заболевание", IsActive = true },
                    new Diagnosis { Name = "Гипертония", Description = "Повышенное артериальное давление", IsActive = true },
                    new Diagnosis { Name = "Бронхит", Description = "Воспаление бронхов", IsActive = true },
                    new Diagnosis { Name = "Гастрит", Description = "Воспаление желудка", IsActive = true }
                };
                context.Diagnostics.AddRange(diagnoses);
                context.SaveChanges();
            }
        }

        public static void EnsureDoctorScheduleTableExists(LakarniaContext context)
        {
            try
            {
                context.Database.ExecuteSqlRaw(@"
                    CREATE TABLE IF NOT EXISTS DoctorSchedules (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        DoctorId INTEGER NOT NULL,
                        DayOfWeek INTEGER NOT NULL,
                        StartTime TEXT NOT NULL,
                        EndTime TEXT NOT NULL,
                        AppointmentDuration INTEGER NOT NULL DEFAULT 30,
                        FOREIGN KEY (DoctorId) REFERENCES Doctors(Id) ON DELETE CASCADE
                    );
                ");

                context.Database.ExecuteSqlRaw(@"
                    CREATE UNIQUE INDEX IF NOT EXISTS IX_DoctorSchedules_DoctorId_DayOfWeek 
                    ON DoctorSchedules(DoctorId, DayOfWeek);
                ");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка создания таблицы DoctorSchedules: {ex.Message}");
            }
        }
    }
}