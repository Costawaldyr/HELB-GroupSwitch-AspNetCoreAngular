using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.FileManager.Exceptions
{
	public class InvalidCsvFormatException : Exception
	{
		public InvalidCsvFormatException(string expectedHeader) : base($"Invalid CSV header. Expected: {expectedHeader}")
		{
		}
	}
}
