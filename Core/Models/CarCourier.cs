using System;

namespace Core.Models;

public class CarCourier : IVehicle
{
    public int Id { get; set; }
    public VehicleType Type => VehicleType.Car;
    public (double X, double Y) CurrentLocation { get; set; }
    public bool IsBusy { get; set; }
    public int MaxCapacity { get; set; }

    public CarCourier(int id, int maxCapacity, (double X, double Y) startLocation)
    {
        Id = id;
        MaxCapacity = maxCapacity;
        CurrentLocation = startLocation;
        IsBusy = false;
    }
}
