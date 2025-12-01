using System;

namespace Core.Models;

public interface IVehicle
{
    int Id { get; }
    VehicleType Type { get; }
    (double X, double Y) CurrentLocation { get; set; }
    bool IsBusy { get; set; }
    int MaxCapacity { get; }
}
