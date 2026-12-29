using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Lakarnia.Models
{
    public class GuestCard
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string FullName { get; set; }

        public DateTime BirthDate { get; set; }

        [MaxLength(20)]
        public string PassportNumber { get; set; }

        [MaxLength(500)]
        public string Diagnosis { get; set; }

        public DateTime ArrivalDate { get; set; }

        public DateTime DepartureDate { get; set; }

        [MaxLength(200)]
        public string RoomNumber { get; set; }

        public int UserId { get; set; }

        public virtual User User { get; set; }
        public virtual ICollection<Appointment> Appointments { get; set; }

        public GuestCard()
        {
            Appointments = new List<Appointment>();
        }
    }
}