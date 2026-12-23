// The lines of a data file that say something: the others are empty or a remark.
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal static class DataFile
    {
        public static IEnumerable<string> Lines(IEnumerable<string> all)
        {
            return all.Select(line => line.Trim()).Where(line => line.Length > 0 && line[0] != '#');
        }
    }
}
