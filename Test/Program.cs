using Com.Scm.Nas.Geo;
using Com.Scm.Nas.Geo.Tencent;
using System.Text.RegularExpressions;

namespace Test
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var time = "2026:08:04 15:30:22";
            var isDate = IsDateTime(time);
            Console.WriteLine(isDate);
            //var date = Convert.ToDateTime(time);
            //Console.WriteLine(date);
            var date = ParseDateTime(time);
            Console.WriteLine(date);
        }

        public static bool IsDateTime(string s)
        {
            return Regex.IsMatch(s, "^\\d{4}[:]\\d{1,2}[:]\\d{1,2}\\s\\d{2}[-:]\\d{1,2}[-:]\\d{1,2}$");
        }

        public static DateTime ParseDateTime(string time)
        {
            var arr = time.Split(' ');
            var date = arr[0].Replace(':', '-');
            return DateTime.ParseExact(date + ' ' + arr[1], "yyyy-MM-dd HH:mm:ss", null);
        }
    }
}
