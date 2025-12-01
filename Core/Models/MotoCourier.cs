using System;

namespace Core.Models;

public class MotoCourier : IVehicle
{
    public int Id { get; set; }
    public VehicleType Type => VehicleType.Motorcycle;
    public (double X, double Y) CurrentLocation { get; set; }
    public bool IsBusy { get; set; }
    public int MaxCapacity { get; set; }
    
    // Moto is generally faster in traffic, we can represent this as a speed multiplier in calculations
    // For now, we just model the class.

    public MotoCourier(int id, int maxCapacity, (double X, double Y) startLocation)
    {
        Id = id;
        MaxCapacity = maxCapacity;
        CurrentLocation = startLocation;
        IsBusy = false;
    }
}
