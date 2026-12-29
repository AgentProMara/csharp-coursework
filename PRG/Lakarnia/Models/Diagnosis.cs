using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Lakarnia.Models
{
    public class Diagnosis
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; }

        [MaxLength(500)]
        public string Description { get; set; }

        public bool IsActive { get; set; }

        public virtual ICollection<Appointment> Appointments { get; set; }

        public Diagnosis()
        {
            Appointments = new List<Appointment>();
            IsActive = true;
        }
    }
}