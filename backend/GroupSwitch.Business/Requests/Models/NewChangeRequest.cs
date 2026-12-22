using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Requests.Models
{
	public record NewChangeRequest(int StudentId, int StudyBlockId, int TargetGroupId, string Reason);
}
