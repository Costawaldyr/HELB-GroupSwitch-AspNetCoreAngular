using GroupSwitch.Data.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Entities
{
    [Index(nameof(StudentNumber), IsUnique = true)]
    [Index(nameof(UserId), IsUnique = true)]
    public class Student
    {
        public const int StudentNumberMaxLength = 20;

        public int Id { get; set; }

        [MaxLength(StudentNumberMaxLength)]
        public string StudentNumber { get; set; } = string.Empty;

        public Guid UserId { get; set; }
        public User? User { get; set; }

        public List<Assignment> Assignments { get; set; } = new();
        public List<VirtualCategory> VirtualCategories { get; set; } = new();
        public List<ChangeRequest> ChangeRequests { get; set; } = new();
    }
}
