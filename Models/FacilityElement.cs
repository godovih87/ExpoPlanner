using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExpoPlanner.Models
{
    public class FacilityElement
    {
        [Key]
        public int ElementId { get; set; }

        public int PavilionId { get; set; }

        public string Name { get; set; } = "Элемент";

        public decimal X { get; set; }

        public decimal Y { get; set; }

        public decimal Width { get; set; } = 2;

        public decimal Height { get; set; } = 2;

        public decimal Rotation { get; set; } = 0;

        public string Color { get; set; } = "#3498DB";

        [ForeignKey("PavilionId")]
        public Pavilion? Pavilion { get; set; }
    }
}