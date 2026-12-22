using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Entities
{
    public class StudentGroup
    {
        public const int NameMaxLength = 100;

        public int Id { get; set; }

        [MaxLength(NameMaxLength)]
        public string Name { get; set; } = string.Empty;

        public int? Capacity { get; set; }

        public int? StudyBlockId { get; set; }
        public StudyBlock? StudyBlock { get; set; }

        // Groups come from Hyperplanning sub-groups (1, 2, A, B...) and always belong to the block they were read in.

        public List<ScheduledSession> Sessions { get; set; } = new();
        public List<Assignment> Assignments { get; set; } = new();
    }
}
