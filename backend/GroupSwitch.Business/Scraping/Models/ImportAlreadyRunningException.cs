using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Business.Scraping.Models
{
    public class ImportAlreadyRunningException : Exception
    {
        private const string DefaultMessage = "An import is already running.";

        public ImportAlreadyRunningException() : base(DefaultMessage)
        {
        }
    }
}
