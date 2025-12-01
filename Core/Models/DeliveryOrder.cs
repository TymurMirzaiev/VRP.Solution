using System;

namespace Core.Models;

public class DeliveryOrder
{
    public int Id { get; set; }
    public (double X, double Y) PickupLocation { get; set; }
    public (double X, double Y) DeliveryLocation { get; set; }
    public DateTime TimeWindowStart { get; set; }
    public DateTime TimeWindowEnd { get; set; }
    public VehicleType? RequiredVehicleType { get; set; } // Nullable if no preference
    public double PayloadSize { get; set; }
}
