using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ExpoPlanner.Models
{
    public class ConnectionPoint
    {
        [Key]
        public int PointId { get; set; }
        public int PavilionId { get; set; }
        public decimal X { get; set; }
        public decimal Y { get; set; }
        public string Type { get; set; } = string.Empty; // Electricity, Water, Internet

        public Pavilion? Pavilion { get; set; }
    }
}
