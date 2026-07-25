using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace Com.Scm.Nas.Exif
{
    public static class ExifReader
    {
        public static ExifData ReadExif(string imagePath)
        {
            using var image = SixLabors.ImageSharp.Image.Load(imagePath);
            return ReadExif(image);
        }

        public static ExifData ReadExif(SixLabors.ImageSharp.Image image)
        {
            var exif = new ExifData();
            var profile = image.Metadata.ExifProfile;

            if (profile != null)
            {
                exif.Make = GetTagValue(profile, "Make");
                exif.Model = GetTagValue(profile, "Model");
                exif.DateTime = GetTagValue(profile, "DateTime");
                exif.DateTimeOriginal = GetTagValue(profile, "DateTimeOriginal");
                exif.DateTimeDigitized = GetTagValue(profile, "DateTimeDigitized");
                exif.Software = GetTagValue(profile, "Software");
                exif.Artist = GetTagValue(profile, "Artist");
                exif.Copyright = GetTagValue(profile, "Copyright");
                exif.LensModel = GetTagValue(profile, "LensModel");

                exif.Orientation = ParseInt(GetTagValue(profile, "Orientation"));
                exif.ImageWidth = ParseInt(GetTagValue(profile, "PixelXDimension"));
                exif.ImageHeight = ParseInt(GetTagValue(profile, "PixelYDimension"));
                exif.ISO = ParseInt(GetTagValue(profile, "ISOSpeedRatings"));

                ParseRational(GetTagValue(profile, "ExposureTime"), out int? expNum, out int? expDen);
                exif.ExposureTimeNumerator = expNum;
                exif.ExposureTimeDenominator = expDen;
                exif.FNumber = ParseRationalFloat(GetTagValue(profile, "FNumber"));
                exif.FocalLength = ParseRationalFloat(GetTagValue(profile, "FocalLength"));

                exif.Gps = ReadGpsData(profile);
            }

            return exif;
        }

        private static string GetTagValue(ExifProfile profile, string tagName)
        {
            foreach (var value in profile.Values)
            {
                if (value.Tag.ToString() == tagName)
                {
                    return value.ToString();
                }
            }
            return null;
        }

        private static int? ParseInt(string value)
        {
            if (!string.IsNullOrEmpty(value) && int.TryParse(value.Trim(), out int result))
                return result;
            return null;
        }

        private static float? ParseRationalFloat(string value)
        {
            if (string.IsNullOrEmpty(value))
                return null;

            var parts = value.Split('/');
            if (parts.Length == 2 && int.TryParse(parts[0].Trim(), out int num) && int.TryParse(parts[1].Trim(), out int den) && den != 0)
                return (float)num / den;

            return null;
        }

        private static void ParseRational(string value, out int? numerator, out int? denominator)
        {
            numerator = null;
            denominator = null;

            if (string.IsNullOrEmpty(value))
                return;

            var parts = value.Split('/');
            if (parts.Length == 2)
            {
                if (int.TryParse(parts[0].Trim(), out int num))
                    numerator = num;
                if (int.TryParse(parts[1].Trim(), out int den))
                    denominator = den;
            }
        }

        public static GpsData ReadGpsData(ExifProfile profile)
        {
            var gps = new GpsData();

            var latRef = GetTagValue(profile, "GPSLatitudeRef");
            var lngRef = GetTagValue(profile, "GPSLongitudeRef");
            var altRef = GetTagValue(profile, "GPSAltitudeRef");

            double? lat = null;
            double? lng = null;
            double? alt = null;

            foreach (var value in profile.Values)
            {
                if (value.Tag == ExifTag.GPSLatitude)
                    lat = ParseGpsCoordinate(value);
                else if (value.Tag == ExifTag.GPSLongitude)
                    lng = ParseGpsCoordinate(value);
                else if (value.Tag == ExifTag.GPSAltitude)
                    alt = ParseGpsAltitude(value);
            }

            if (lat.HasValue && latRef != null)
            {
                gps.Latitude = lat.Value;
                gps.LatitudeRef = latRef;
                if (latRef == "S")
                    gps.Latitude = -gps.Latitude;
            }

            if (lng.HasValue && lngRef != null)
            {
                gps.Longitude = lng.Value;
                gps.LongitudeRef = lngRef;
                if (lngRef == "W")
                    gps.Longitude = -gps.Longitude;
            }

            if (alt.HasValue)
            {
                gps.Altitude = alt.Value;
                gps.AltitudeRef = altRef;
                if (altRef == "1")
                    gps.Altitude = -gps.Altitude;
            }

            return gps;
        }

        private static double ParseGpsCoordinate(IExifValue value)
        {
            try
            {
                var innerValue = GetInnerValue(value);
                if (innerValue != null)
                {
                    var array = innerValue as Array;
                    if (array != null && array.Length >= 3)
                    {
                        double degrees = ParseRationalFromObject(array.GetValue(0));
                        double minutes = ParseRationalFromObject(array.GetValue(1));
                        double seconds = ParseRationalFromObject(array.GetValue(2));
                        return degrees + minutes / 60 + seconds / 3600;
                    }
                }

                var str = value.ToString();
                if (!string.IsNullOrEmpty(str) && !str.Contains("ExifRational"))
                {
                    var parts = str.Split(',');
                    if (parts.Length >= 3)
                    {
                        double degrees = ParseRationalValue(parts[0].Trim());
                        double minutes = ParseRationalValue(parts[1].Trim());
                        double seconds = ParseRationalValue(parts[2].Trim());
                        return degrees + minutes / 60 + seconds / 3600;
                    }
                }
            }
            catch { }

            return 0;
        }

        private static double ParseGpsAltitude(IExifValue value)
        {
            try
            {
                var innerValue = GetInnerValue(value);
                if (innerValue != null)
                {
                    var array = innerValue as Array;
                    if (array != null && array.Length > 0)
                    {
                        return ParseRationalFromObject(array.GetValue(0));
                    }
                    return ParseRationalFromObject(innerValue);
                }

                return ParseRationalValue(value.ToString());
            }
            catch
            {
                return 0;
            }
        }

        private static object GetInnerValue(IExifValue value)
        {
            try
            {
                var prop = value.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (prop != null)
                    return prop.GetValue(value);
            }
            catch { }
            return null;
        }

        private static double ParseRationalFromObject(object obj)
        {
            try
            {
                if (obj == null)
                    return 0;

                var type = obj.GetType();
                var numeratorProp = type.GetProperty("Numerator", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                var denominatorProp = type.GetProperty("Denominator", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                if (numeratorProp != null && denominatorProp != null)
                {
                    var num = Convert.ToDouble(numeratorProp.GetValue(obj));
                    var den = Convert.ToDouble(denominatorProp.GetValue(obj));
                    if (den != 0)
                        return num / den;
                }
            }
            catch { }

            try
            {
                return double.Parse(obj.ToString(), CultureInfo.InvariantCulture);
            }
            catch
            {
                return 0;
            }
        }

        private static double ParseRationalValue(string value)
        {
            try
            {
                var parts = value.Split('/');
                if (parts.Length == 2)
                {
                    return double.Parse(parts[0], CultureInfo.InvariantCulture) /
                           double.Parse(parts[1], CultureInfo.InvariantCulture);
                }
                return double.Parse(value, CultureInfo.InvariantCulture);
            }
            catch
            {
                return 0;
            }
        }

        public static async Task<GpsData> GetLocationFromGpsAsync(double latitude, double longitude)
        {
            var gps = new GpsData
            {
                Latitude = latitude,
                Longitude = longitude,
                LatitudeRef = latitude >= 0 ? "N" : "S",
                LongitudeRef = longitude >= 0 ? "E" : "W"
            };

            TryLocalLocationLookup(latitude, longitude, gps);

            try
            {
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(5);
                client.DefaultRequestHeaders.Add("User-Agent", "Nas.Image/1.0");

                var url = $"https://nominatim.openstreetmap.org/reverse?lat={latitude}&lon={longitude}&format=json&addressdetails=1&language=zh";
                var response = await client.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var result = JsonSerializer.Deserialize<NominatimResult>(json);

                    if (result != null)
                    {
                        gps.Location = result.DisplayName;
                        gps.Address = result.Address?.Road;
                        gps.City = result.Address?.City ?? result.Address?.Town ?? result.Address?.Village;
                        gps.Province = result.Address?.State;
                        gps.Country = result.Address?.Country;
                    }
                }
            }
            catch { }

            return gps;
        }

        private static void TryLocalLocationLookup(double latitude, double longitude, GpsData gps)
        {
            if (latitude > 39 && latitude < 41 && longitude > 116 && longitude < 117)
            {
                gps.Country = "中国";
                gps.Province = "北京市";
                gps.City = "北京市";
                gps.Location = "北京天安门广场附近";
            }
            else if (latitude > 31 && latitude < 32 && longitude > 121 && longitude < 122)
            {
                gps.Country = "中国";
                gps.Province = "上海市";
                gps.City = "上海市";
                gps.Location = "上海外滩附近";
            }
            else if (latitude > 23 && latitude < 24 && longitude > 113 && longitude < 114)
            {
                gps.Country = "中国";
                gps.Province = "广东省";
                gps.City = "广州市";
                gps.Location = "广州塔附近";
            }
            else if (latitude > 30 && latitude < 31 && longitude > 120 && longitude < 121)
            {
                gps.Country = "中国";
                gps.Province = "浙江省";
                gps.City = "杭州市";
                gps.Location = "杭州西湖附近";
            }
            else if (latitude > 29 && latitude < 30 && longitude > 106 && longitude < 107)
            {
                gps.Country = "中国";
                gps.Province = "重庆市";
                gps.City = "重庆市";
                gps.Location = "重庆解放碑附近";
            }
        }

        public static async Task<ExifData> ReadExifWithLocationAsync(string imagePath)
        {
            var exif = ReadExif(imagePath);

            if (exif.Gps != null && exif.Gps.Latitude.HasValue && exif.Gps.Longitude.HasValue)
            {
                exif.Gps = await GetLocationFromGpsAsync(exif.Gps.Latitude.Value, exif.Gps.Longitude.Value);
            }

            return exif;
        }
    }
}