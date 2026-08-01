using Com.Scm.Nas.Geo;
using Com.Scm.Nas.Geo.Tencent;

namespace Test
{
    internal class Program
    {
        static void Main(string[] args)
        {
            //var coder = new BaiduGeocoder("CCae7e2ca4c52a6972b29f07ca8cde9d");
            //var coder = new AmapGeocoder("058f1c8cc248da835dc6439e1e20ee26");
            var coder = new TencentGeocoder("3OGBZ-2XNC3-VQZ3J-RIDBN-TKH4O-P3BJX");
            var service = new GeocoderService(coder);
            var result = service.GetLocationFromGpsAsync(32.10719680777778, 118.82814025861111).Result;
            Console.WriteLine(result.Location);
        }
    }
}
