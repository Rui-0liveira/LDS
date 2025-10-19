using System;

namespace API.Models
{
    public class Event
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = null!;
        public string VenueName { get; set; } = null!;
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }

        public required Geofence Geofence { get; set; }

        public List<Stand> Stands { get; set; } = new();
    }
}