using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Queries
{
    public record StudentFilter(string? SearchTerm, int? StudyBlockId, int? VirtualCategoryId, bool? IsAssigned);
}
