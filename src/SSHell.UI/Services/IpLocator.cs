namespace SSHell.UI.Services
{
    using CsvHelper;
    using CsvHelper.Configuration;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;

    public class IpLocator
    {
        public sealed class IpLocationMap : ClassMap<IpLocation>
        {
            public IpLocationMap()
            {
                Map(m => m.IpFrom).Index(0);
                Map(m => m.IpTo).Index(1);
                Map(m => m.CountryCode).Index(2);
                Map(m => m.Country).Index(3);
                Map(m => m.Region).Index(4);
                Map(m => m.City).Index(5);
                Map(m => m.Lat).Index(6);
                Map(m => m.Lon).Index(7);
            }
        }

        public class IpLocation
        {
            public long IpFrom;
            public long IpTo;
            public required string CountryCode;
            public required string Country;
            public required string Region;
            public required string City;
            public double Lat;
            public double Lon;
        }

        private readonly List<IpLocation> locations;
        public IpLocator(string filePath)
        {
            if (!File.Exists(filePath))
            {
                locations = [];
                return;
            }

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = false,
                IgnoreBlankLines = true,
                TrimOptions = TrimOptions.Trim,
            };

            using var reader = new StreamReader(filePath);
            using var csv = new CsvReader(reader, config);
            csv.Context.RegisterClassMap<IpLocationMap>();
            locations = csv.GetRecords<IpLocation>().ToList();
        }

        public IpLocation Lookup(string ip)
        {
            long ipNum = IpToNumber(ip);
            int low = 0, high = locations.Count - 1;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                var entry = locations[mid];
                if (ipNum < entry.IpFrom) high = mid - 1;
                else if (ipNum > entry.IpTo) low = mid + 1;
                else return entry;
            }

            return new IpLocation()
            {
                IpFrom = ipNum,
                IpTo = ipNum,
                CountryCode = "Unknown",
                Country = "Unknown",
                Region = "Unknown",
                City = "Unknown",
            };
        }

        private static long IpToNumber(string ip)
        {
            var segments = ip.Split('.').Select(byte.Parse).ToArray();
            return (long)segments[0] << 24 | (long)segments[1] << 16 | (long)segments[2] << 8 | segments[3];
        }
    }
}

