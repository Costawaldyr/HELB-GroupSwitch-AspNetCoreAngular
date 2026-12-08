using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Entities
{
    [Index(nameof(Code), IsUnique = true)]
    public class VirtualCategory
    {
        public const int CodeMaxLength = 20;
        public const int NameMaxLength = 100;

        public int Id { get; set; }

        [MaxLength(CodeMaxLength)]
        public string Code { get; set; } = string.Empty;

        [MaxLength(NameMaxLength)]
        public string Name { get; set; } = string.Empty;

        public List<Student> Students { get; set; } = new();
    }
}
