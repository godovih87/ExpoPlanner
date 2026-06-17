using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ExpoPlanner.Models
{
    public class Pavilion
    {
        [Key]
        public int PavilionId { get; set; }

        public string Name { get; set; } = string.Empty;

        public decimal Width { get; set; }

        public decimal Height { get; set; }

        public int CreatedBy { get; set; }  // ← Убедитесь, что это int, а не CreatedByUserId

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties
        [ForeignKey("CreatedBy")]
        public User? Creator { get; set; }

        public List<Stand> Stands { get; set; } = new();
        public List<ConnectionPoint> ConnectionPoints { get; set; } = new();
        public List<Column> Columns { get; set; } = new();
    }
}
