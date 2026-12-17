namespace SSHell.Shared
{
    public record AttackData(string Ip, TimeSpan Duration);

    public class AttackSession
    {
        public int Id { get; set; }
        public string Ip { get; set; } = "";
        public string CountryCode { get; set; } = "";
        public string Country { get; set; } = "";
        public string Region { get; set; } = "";
        public string City { get; set; } = "";
        public double Lat { get; set; } = 0;
        public double Lon { get; set; } = 0;
        public DateTime Timestamp { get; set; }
        public TimeSpan Duration { get; set; }
    }
}
