using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace GroupSwitch.Data.Entities
{
    [Index(nameof(StudyBlockId), nameof(AcademicYear), nameof(WeekNumber), IsUnique = true)]
    public class ScheduleCoverage
    {
        public const int AcademicYearMaxLength = 20;

        public int Id { get; set; }

        // A retrieval covers a whole promotion (study block) for one week.
        public StudyBlock? StudyBlock { get; set; }
        public int StudyBlockId { get; set; }

        [MaxLength(AcademicYearMaxLength)]
        public string AcademicYear { get; set; } = string.Empty;

        public int WeekNumber { get; set; }
        public DateTime LastVerifiedAtUtc { get; set; }
        public int SessionCount { get; set; }
        public int LastImportRunId { get; set; }
    }
}
