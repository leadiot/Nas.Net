namespace Com.Scm.Nas.Exif
{
    public class GpsData
    {
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public double? Altitude { get; set; }
        public string LatitudeRef { get; set; }
        public string LongitudeRef { get; set; }
        public string AltitudeRef { get; set; }
        public string Location { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string Province { get; set; }
        public string Country { get; set; }
    }
}
