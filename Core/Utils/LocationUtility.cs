using System;
using Core.Models;

namespace Core.Utils;

public static class LocationUtility
{
    // Average speeds in arbitrary units per minute (e.g., km/min)
    // Let's assume Car = 0.5 km/min (30 km/h), Moto = 0.75 km/min (45 km/h)
    private const double CarSpeedPerMinute = 0.5;
    private const double MotoSpeedPerMinute = 0.75;

    public static double CalculateDistance((double X, double Y) point1, (double X, double Y) point2)
    {
        return Math.Sqrt(Math.Pow(point2.X - point1.X, 2) + Math.Pow(point2.Y - point1.Y, 2));
    }

    public static double EstimateTravelTime(double distance, VehicleType vehicleType)
    {
        double speed = vehicleType == VehicleType.Motorcycle ? MotoSpeedPerMinute : CarSpeedPerMinute;
        if (speed <= 0) return double.MaxValue;
        return distance / speed;
    }
}
