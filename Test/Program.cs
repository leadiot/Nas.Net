using Com.Scm.Nas.Geo;
using Com.Scm.Nas.Geo.Tencent;
using Com.Scm.Nas.Sync;
using Com.Scm.Utils;
using System.Text.RegularExpressions;

namespace Test
{
    internal class Program
    {
        static void Main(string[] args)
        {
            //var time = "2026:08:04 15:30:22";
            //var isDate = IsDateTime(time);
            //Console.WriteLine(isDate);
            ////var date = Convert.ToDateTime(time);
            ////Console.WriteLine(date);
            //var date = ParseDateTime(time);
            //Console.WriteLine(date);
            try
            {
                var json = "{\"addresses\":[],\"company\":\"\",\"dates\":[],\"department\":\"\",\"emails\":[],\"first_name\":\"\",\"im_address\":[],\"last_name\":\"\",\"last_sync_time\":0,\"middle_name\":\"\",\"modify_time\":1786951726016,\"name\":\"11\",\"name_prefix\":\"\",\"name_suffix\":\"\",\"nas_id\":0,\"nickname\":\"\",\"note\":\"\",\"phones\":[{\"phone\":\"11111\",\"type\":\"MOBILE\"}],\"photo_thumb_uri\":\"\",\"photo_uri\":\"\",\"res_id\":\"local_1786949262320_1987596753\",\"source\":1,\"sync_result\":0,\"title\":\"\",\"website\":\"\",\"create_time\":1786949262334,\"row_status\":1,\"update_time\":1786951726019,\"id\":0}";
                var dto = TextUtils.AsJsonObject<SyncAppContactsDto>(json);
                Console.WriteLine(json);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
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
