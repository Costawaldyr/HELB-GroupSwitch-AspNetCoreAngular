using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Groups.Models
{
	public record NewStudentGroup(int StudyBlockId, string Name, int Capacity);

	public record StudentGroupUpdate(string Name, int Capacity);
}
