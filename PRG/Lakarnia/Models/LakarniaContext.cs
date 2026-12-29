using Microsoft.EntityFrameworkCore;
using Lakarnia.Models;

namespace Lakarnia
{
    public class LakarniaContext : DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<Doctor> Doctors { get; set; }
        public DbSet<Diagnosis> Diagnostics { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<DoctorSchedule> DoctorSchedules { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite("Data Source=Lakarnia.db");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Appointment -> Doctor (многие к одному)
            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Doctor)
                .WithMany(d => d.Appointments)
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Appointment -> Patient (многие к одному)
            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Patient)
                .WithMany()
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            // Appointment -> Diagnosis (многие к одному, необязательная связь)
            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Diagnosis)
                .WithMany(d => d.Appointments)
                .HasForeignKey(a => a.DiagnosisId)
                .OnDelete(DeleteBehavior.SetNull);

            // DoctorSchedule
            modelBuilder.Entity<DoctorSchedule>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.DayOfWeek).IsRequired();
                entity.Property(e => e.StartTime).IsRequired();
                entity.Property(e => e.EndTime).IsRequired();
                entity.Property(e => e.AppointmentDuration).IsRequired().HasDefaultValue(30);

                entity.HasOne(d => d.Doctor)
                    .WithMany(d => d.Schedules)
                    .HasForeignKey(d => d.DoctorId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Уникальный индекс для телефона пользователя
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Phone)
                .IsUnique();

            // Уникальный индекс для телефона врача
            modelBuilder.Entity<Doctor>()
                .HasIndex(d => d.Phone)
                .IsUnique();
        }
    }
}