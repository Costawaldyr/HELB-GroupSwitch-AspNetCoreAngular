using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Queries
{
    public record PageRequest(int Number, int Size)
    {
        public const int FirstPageNumber = 1;
        public const int DefaultSize = 20;
        public const int MaxSize = 100;

        public int Skip => (Number - FirstPageNumber) * Size;
    }
}
