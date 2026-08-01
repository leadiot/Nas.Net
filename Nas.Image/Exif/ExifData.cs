using Com.Scm.Nas.Geo;

namespace Com.Scm.Nas.Exif
{
    public class ExifData
    {
        public string Make { get; set; }
        public string Model { get; set; }
        public string DateTime { get; set; }
        public string DateTimeOriginal { get; set; }
        public string DateTimeDigitized { get; set; }
        public int? ImageWidth { get; set; }
        public int? ImageHeight { get; set; }
        public int? Orientation { get; set; }
        public int? ExposureTimeNumerator { get; set; }
        public int? ExposureTimeDenominator { get; set; }
        public string ExposureTime => ExposureTimeNumerator.HasValue && ExposureTimeDenominator.HasValue
            ? $"{ExposureTimeNumerator.Value}/{ExposureTimeDenominator.Value}"
            : null;
        public float? FNumber { get; set; }
        public int? ISO { get; set; }
        public float? FocalLength { get; set; }
        public string LensModel { get; set; }
        public string Software { get; set; }
        public string Artist { get; set; }
        public string Copyright { get; set; }
        public GpsData Gps { get; set; }
    }
}
