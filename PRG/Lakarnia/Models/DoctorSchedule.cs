using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lakarnia.Models
{
    public class DoctorSchedule
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int DoctorId { get; set; }

        [Required]
        public DayOfWeek DayOfWeek { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        // Длительность приёма в минутах (по умолчанию 30 минут)
        [Required]
        public int AppointmentDuration { get; set; } = 30;

        // Navigation property
        [ForeignKey("DoctorId")]
        public virtual Doctor Doctor { get; set; }
    }
}