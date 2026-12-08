using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Entities
{
    [Index(nameof(StudentId), nameof(StudyBlockId), IsUnique = true)]
    public class Assignment
    {
        public int Id { get; set; }

        public int StudentId { get; set; }
        public Student? Student { get; set; }

        public int StudentGroupId { get; set; }
        public StudentGroup? StudentGroup { get; set; }

        public int StudyBlockId { get; set; }
        public StudyBlock? StudyBlock { get; set; }
    }
}
