using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GroupSwitch.Data.Entities
{
    public static class NavigationGuard
    {
        public static T Loaded<T>(T? navigation, string navigationName) where T : class
        {
            return navigation ?? throw new InvalidOperationException($"Navigation '{navigationName}' was not loaded.");
        }
    }
}
