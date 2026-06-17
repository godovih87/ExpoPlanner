using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExpoPlanner.Models
{
    public class Stand
    {
        [Key]
        public int StandId { get; set; }

        public int PavilionId { get; set; }

        public int? ParticipantId { get; set; }

        public decimal X { get; set; }

        public decimal Y { get; set; }

        public decimal Width { get; set; }

        public decimal Height { get; set; }

        public decimal Rotation { get; set; } = 0;

        // Флаги коммуникаций
        public bool NeedElectricity { get; set; }
        public bool NeedWater { get; set; }
        public bool NeedInternet { get; set; }

        // Navigation properties
        [ForeignKey("PavilionId")]
        public Pavilion? Pavilion { get; set; }

        [ForeignKey("ParticipantId")]
        public Participant? Participant { get; set; }
    }
}