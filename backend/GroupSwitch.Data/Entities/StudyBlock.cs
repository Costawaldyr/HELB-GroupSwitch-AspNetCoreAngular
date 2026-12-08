using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Entities
{
    [Index(nameof(Name), IsUnique = true)]
    public class StudyBlock
    {
        public const int NameMaxLength = 50;

        public int Id { get; set; }

        [MaxLength(NameMaxLength)]
        public string Name { get; set; } = string.Empty;

        public List<StudentGroup> Groups { get; set; } = new();
    }
}
