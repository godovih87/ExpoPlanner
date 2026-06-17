using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ExpoPlanner.Models
{
    public class Column
    {
        [Key]
        public int ColumnId { get; set; }
        public int PavilionId { get; set; }
        public decimal X { get; set; }
        public decimal Y { get; set; }
        public decimal Width { get; set; }
        public decimal Height { get; set; }

        public Pavilion? Pavilion { get; set; }
    }
}
