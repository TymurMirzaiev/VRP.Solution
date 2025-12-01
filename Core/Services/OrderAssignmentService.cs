using System;
using System.Collections.Generic;
using System.Linq;
using Core.Models;
using Core.Utils;

namespace Core.Services;

public class OrderAssignmentService
{
    public IVehicle? AssignOrder(List<IVehicle> vehicles, DeliveryOrder order)
    {
        // 1. Filter vehicles based on hard constraints
        var eligibleVehicles = FilterVehicles(vehicles, order);

        if (!eligibleVehicles.Any())
        {
            return null;
        }

        // 2. Score eligible vehicles
        var scoredVehicles = eligibleVehicles.Select(v => new
        {
            Vehicle = v,
            Score = CalculateScore(v, order)
        }).ToList();

        // 3. Select best vehicle (lowest score)
        // We filter out vehicles with double.MaxValue score (meaning they failed soft constraints like time window significantly)
        var bestCandidate = scoredVehicles
            .Where(x => x.Score < double.MaxValue)
            .OrderBy(x => x.Score)
            .FirstOrDefault();

        if (bestCandidate == null)
        {
            return null;
        }

        // 4. Update status
        bestCandidate.Vehicle.IsBusy = true;
        // In a real system we would update the schedule/route here.
        
        return bestCandidate.Vehicle;
    }

    private List<IVehicle> FilterVehicles(List<IVehicle> vehicles, DeliveryOrder order)
    {
        return vehicles.Where(v =>
        {
            // Availability
            if (v.IsBusy) return false;

            // Capacity
            if (v.MaxCapacity < order.PayloadSize) return false;

            // Type Requirement
            if (order.RequiredVehicleType.HasValue && v.Type != order.RequiredVehicleType.Value)
                return false;

            return true;
        }).ToList();
    }

    private double CalculateScore(IVehicle vehicle, DeliveryOrder order)
    {
        double distanceToPickup = LocationUtility.CalculateDistance(vehicle.CurrentLocation, order.PickupLocation);
        double travelTime = LocationUtility.EstimateTravelTime(distanceToPickup, vehicle.Type);
        
        // Assuming current time is effectively "now" for the assignment, or we can treat travelTime as duration.
        // If we don't have a "CurrentTime" in the system, we assume the vehicle starts moving "now".
        // Let's assume the simulation starts at a reference time, but for this simple logic, 
        // we can check if (Now + TravelTime) fits in [Start, End].
        // Since we don't have a global clock passed in, let's assume we are planning for *relative* arrival.
        // However, the Order has DateTime TimeWindow. 
        // We need to know "Now". Let's assume we can use DateTime.Now or pass it in. 
        // For deterministic testing, it's better to pass it in or assume the order's window is relative to "now".
        // BUT, the requirements say TimeWindowStart/End are DateTime.
        // Let's assume the vehicle is available *now*.
        
        DateTime estimatedArrivalTime = DateTime.Now.AddMinutes(travelTime); // Using AddMinutes as our speed is in units/min

        // Time Window Feasibility
        if (estimatedArrivalTime > order.TimeWindowEnd)
        {
            return double.MaxValue; // Arriving late is unacceptable (or very bad)
        }

        double score = travelTime; // Base score is travel time (minimize travel time)

        // Penalize early arrival?
        // If we arrive before TimeWindowStart, we have to wait.
        // Wait time = TimeWindowStart - EstimatedArrivalTime
        if (estimatedArrivalTime < order.TimeWindowStart)
        {
            double waitTime = (order.TimeWindowStart - estimatedArrivalTime).TotalMinutes;
            score += waitTime * 0.5; // Penalty for waiting, but less than travel time penalty? 
                                     // Actually, waiting is just wasted time, maybe 1:1 penalty or less.
                                     // Let's add it to the score.
        }

        return score;
    }
}
