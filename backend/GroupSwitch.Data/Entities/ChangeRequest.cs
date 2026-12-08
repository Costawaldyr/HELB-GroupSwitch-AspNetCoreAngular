using GroupSwitch.Data.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Entities
{
    public class ChangeRequest
    {
        public const int ReasonMaxLength = 1000;

        public int Id { get; set; }

        public int StudentId { get; set; }
        public Student? Student { get; set; }

        public int AssignmentId { get; set; }
        public Assignment? Assignment { get; set; }

        public int FromGroupId { get; set; }
        public StudentGroup? FromGroup { get; set; }

        public int ToGroupId { get; set; }
        public StudentGroup? ToGroup { get; set; }

        [MaxLength(ReasonMaxLength)]
        public string Reason { get; set; } = string.Empty;

        public ChangeRequestStatus Status { get; set; } = ChangeRequestStatus.Pending;

        public DateTime CreatedAtUtc { get; set; }
        public DateTime? DecidedAtUtc { get; set; }
    }
}
