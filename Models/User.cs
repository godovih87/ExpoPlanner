using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ExpoPlanner.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }
        public string Login { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty; // "Admin" или "Manager"
        public string FullName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
