using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExpoPlanner.Models
{
    public class Exit
    {
        [Key]
        public int ExitId { get; set; }

        public int PavilionId { get; set; }

        public string Type { get; set; } = "Regular";

        public decimal X { get; set; }

        public decimal Y { get; set; }

        public decimal Width { get; set; } = 2;

        public decimal Height { get; set; } = 1;

        public decimal Rotation { get; set; } = 0;

        [ForeignKey("PavilionId")]
        public Pavilion? Pavilion { get; set; }
    }
}