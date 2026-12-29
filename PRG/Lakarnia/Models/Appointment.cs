using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Windows.Media;

namespace Lakarnia.Models
{
    public class Appointment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PatientId { get; set; }

        [Required]
        public int DoctorId { get; set; }

        public int? DiagnosisId { get; set; }

        [Required]
        public DateTime AppointmentDate { get; set; }

        [Required]
        public string StartTime { get; set; }

        public string EndTime { get; set; }

        // Примечания врача (жалобы, внутренние заметки)
        public string Notes { get; set; }

        // Лечение (видит пациент)
        public string Treatment { get; set; }

        public bool IsCompleted { get; set; } = false;

        [ForeignKey("PatientId")]
        public virtual User Patient { get; set; }

        [ForeignKey("DoctorId")]
        public virtual Doctor Doctor { get; set; }

        [ForeignKey("DiagnosisId")]
        public virtual Diagnosis Diagnosis { get; set; }

        // NotMapped свойства для отображения статусов
        [NotMapped]
        public bool IsDiagnosisSet { get; set; }

        [NotMapped]
        public bool IsTreatmentSet { get; set; }

        [NotMapped]
        public string DiagnosisText { get; set; }

        [NotMapped]
        public string DiagnosisStatus { get; set; }

        [NotMapped]
        public Brush DiagnosisColor { get; set; }

        [NotMapped]
        public string TreatmentStatus { get; set; }

        [NotMapped]
        public Brush TreatmentColor { get; set; }
    }
}