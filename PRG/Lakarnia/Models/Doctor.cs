using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lakarnia.Models
{
    public class Doctor
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string FullName { get; set; }

        [Required]
        [MaxLength(100)]
        public string Specialization { get; set; }

        [MaxLength(20)]
        public string Phone { get; set; }

        [MaxLength(50)]
        public string WorkSchedule { get; set; }

        [MaxLength(10)]
        public string CabinetNumber { get; set; }

        [Required]
        [MaxLength(100)]
        public string Password { get; set; }

        public bool IsActive { get; set; }

        public virtual ICollection<Appointment> Appointments { get; set; }
        public virtual ICollection<DoctorSchedule> Schedules { get; set; }

        public Doctor()
        {
            Appointments = new List<Appointment>();
            Schedules = new List<DoctorSchedule>();
            IsActive = true;
        }
    }
}