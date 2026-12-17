using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Common.Exceptions
{
	public class DuplicateValueException : Exception
	{
		public DuplicateValueException(string fieldName, string value): base($"The {fieldName} '{value}' is already used.")
		{
			FieldName = fieldName;
		}

		public string FieldName { get; }
	}
}
