using System;

namespace API.Models
{
    public class Event : User
    {
        public string VenueName { get; set; } = null!;
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }

        public required Geofence Geofence { get; set; }

        public List<Stand> Stands { get; set; } = new();
    }
}