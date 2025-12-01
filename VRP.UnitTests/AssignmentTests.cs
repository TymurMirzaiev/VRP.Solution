using System;
using System.Collections.Generic;
using Xunit;
using Core.Models;
using Core.Services;

namespace VRP.UnitTests;

public class AssignmentTests
{
    [Fact]
    public void TestCapacityConstraintFailure()
    {
        var moto = new MotoCourier(1, 5, (0, 0));
        var vehicles = new List<IVehicle> { moto };
        
        var order = new DeliveryOrder
        {
            Id = 1,
            PickupLocation = (10, 10),
            DeliveryLocation = (20, 20),
            PayloadSize = 10,
            TimeWindowStart = DateTime.Now.AddHours(1),
            TimeWindowEnd = DateTime.Now.AddHours(2)
        };

        var service = new OrderAssignmentService();
        var result = service.AssignOrder(vehicles, order);

        Assert.Null(result);
    }

    [Fact]
    public void TestTimeWindowFeasibility()
    {
        var pickup = (0.0, 0.0);
        var closeStart = (1.0, 0.0); // Distance 1. Travel time = 1 / 0.5 = 2 mins
        var farStart = (1000.0, 0.0); // Distance 1000. Travel time = 1000 / 0.5 = 2000 mins

        var nearCar = new CarCourier(1, 100, closeStart);
        var farCar = new CarCourier(2, 100, farStart);
        var vehicles = new List<IVehicle> { nearCar, farCar };

        var order = new DeliveryOrder
        {
            Id = 1,
            PickupLocation = pickup,
            DeliveryLocation = (10, 10),
            PayloadSize = 10,
            TimeWindowStart = DateTime.Now,
            TimeWindowEnd = DateTime.Now.AddMinutes(10) 
        };

        var service = new OrderAssignmentService();
        var result = service.AssignOrder(vehicles, order);

        Assert.NotNull(result);
        Assert.Equal(nearCar.Id, result!.Id);
    }

    [Fact]
    public void TestTypePreferenceAndProximity()
    {
        var pickup = (0.0, 0.0);
        var carStart = (10.0, 0.0);
        var motoStart = (12.0, 0.0);

        var car = new CarCourier(1, 100, carStart);
        var moto = new MotoCourier(2, 100, motoStart);
        var vehicles = new List<IVehicle> { car, moto };

        var order = new DeliveryOrder
        {
            Id = 1,
            PickupLocation = pickup,
            DeliveryLocation = (100, 100),
            PayloadSize = 10,
            TimeWindowStart = DateTime.Now,
            TimeWindowEnd = DateTime.Now.AddHours(1)
        };

        var service = new OrderAssignmentService();
        var result = service.AssignOrder(vehicles, order);

        // Moto time = 16, Car time = 20. Moto wins.
        Assert.NotNull(result);
        Assert.Equal(moto.Id, result!.Id);
    }

    [Fact]
    public void TestBusyStatusExclusion()
    {
        // Scenario: Two identical couriers, one is busy, one is free.
        var busyCar = new CarCourier(1, 100, (0, 0)) { IsBusy = true };
        var freeCar = new CarCourier(2, 100, (0, 0)) { IsBusy = false };
        var vehicles = new List<IVehicle> { busyCar, freeCar };

        var order = new DeliveryOrder
        {
            Id = 1,
            PickupLocation = (0, 0),
            DeliveryLocation = (10, 10),
            PayloadSize = 10,
            TimeWindowStart = DateTime.Now,
            TimeWindowEnd = DateTime.Now.AddHours(1)
        };

        var service = new OrderAssignmentService();
        var result = service.AssignOrder(vehicles, order);

        Assert.NotNull(result);
        Assert.Equal(freeCar.Id, result!.Id);
    }

    [Fact]
    public void TestStrictTypeRequirement()
    {
        // Scenario: Order requires Car. Available Moto is closer/faster. Available Car is further.
        // System must pick Car.
        
        var motoStart = (1.0, 0.0); // Very close
        var carStart = (10.0, 0.0); // Further away

        var moto = new MotoCourier(1, 100, motoStart);
        var car = new CarCourier(2, 100, carStart);
        var vehicles = new List<IVehicle> { moto, car };

        var order = new DeliveryOrder
        {
            Id = 1,
            PickupLocation = (0, 0),
            DeliveryLocation = (10, 10),
            PayloadSize = 10,
            RequiredVehicleType = VehicleType.Car, // Strict requirement
            TimeWindowStart = DateTime.Now,
            TimeWindowEnd = DateTime.Now.AddHours(1)
        };

        var service = new OrderAssignmentService();
        var result = service.AssignOrder(vehicles, order);

        Assert.NotNull(result);
        Assert.Equal(car.Id, result!.Id);
    }

    [Fact]
    public void TestWaitTimeScoring()
    {
        // Scenario: 
        // Vehicle A arrives at T+10. Window starts at T+10. Wait = 0. Total Score = 10.
        // Vehicle B arrives at T+5. Window starts at T+10. Wait = 5. Total Score = 5 (travel) + 2.5 (wait penalty) = 7.5.
        // Vehicle B should be preferred because it's faster overall, even with wait penalty.
        
        // Let's adjust to make Wait Penalty significant.
        // Vehicle A: Distance 20. Speed 0.5. Travel = 40. Arrival T+40. Window Start T+40. Score = 40.
        // Vehicle B: Distance 10. Speed 0.5. Travel = 20. Arrival T+20. Window Start T+40. Wait = 20.
        // Score B = 20 + (20 * 0.5) = 30.
        // B (30) < A (40). B wins.
        
        // What if Wait Penalty is high? Say we want to discourage early arrival?
        // Current logic: Wait * 0.5.
        
        var pickup = (0, 0);
        var farStart = (20.0, 0.0); // Car A
        var nearStart = (10.0, 0.0); // Car B

        var carA = new CarCourier(1, 100, farStart);
        var carB = new CarCourier(2, 100, nearStart);
        var vehicles = new List<IVehicle> { carA, carB };

        var order = new DeliveryOrder
        {
            Id = 1,
            PickupLocation = pickup,
            DeliveryLocation = (100, 100),
            PayloadSize = 10,
            TimeWindowStart = DateTime.Now.AddMinutes(40), // Window starts in 40 mins
            TimeWindowEnd = DateTime.Now.AddMinutes(100)
        };

        var service = new OrderAssignmentService();
        var result = service.AssignOrder(vehicles, order);

        // Car A arrives at T+40. Wait 0. Score 40.
        // Car B arrives at T+20. Wait 20. Score 20 + 10 = 30.
        // Car B should be selected.
        Assert.NotNull(result);
        Assert.Equal(carB.Id, result!.Id);
    }

    [Fact]
    public void TestExactCapacityMatch()
    {
        // Scenario: Order payload equals vehicle capacity. Should pass.
        var vehicle = new CarCourier(1, 10, (0, 0)); // Capacity 10
        var vehicles = new List<IVehicle> { vehicle };

        var order = new DeliveryOrder
        {
            Id = 1,
            PickupLocation = (0, 0),
            DeliveryLocation = (10, 10),
            PayloadSize = 10, // Exact match
            TimeWindowStart = DateTime.Now,
            TimeWindowEnd = DateTime.Now.AddHours(1)
        };

        var service = new OrderAssignmentService();
        var result = service.AssignOrder(vehicles, order);

        Assert.NotNull(result);
        Assert.Equal(vehicle.Id, result!.Id);
    }

    [Fact]
    public void TestBoundaryTimeWindow()
    {
        // Scenario: Vehicle arrives exactly at TimeWindowEnd. Should pass (inclusive).
        // Distance 10. Speed 0.5. Travel Time = 20 mins.
        // Window End = Now + 20 mins.
        
        var vehicle = new CarCourier(1, 100, (10, 0));
        var vehicles = new List<IVehicle> { vehicle };

        var order = new DeliveryOrder
        {
            Id = 1,
            PickupLocation = (0, 0),
            DeliveryLocation = (10, 10),
            PayloadSize = 10,
            TimeWindowStart = DateTime.Now,
            TimeWindowEnd = DateTime.Now.AddMinutes(20) // Exact arrival time
        };

        var service = new OrderAssignmentService();
        var result = service.AssignOrder(vehicles, order);

        Assert.NotNull(result);
        Assert.Equal(vehicle.Id, result!.Id);
    }

    [Fact]
    public void TestMixedConstraintFailures()
    {
        // Scenario: 3 Vehicles.
        // 1. Busy (Fails Availability)
        // 2. Too Small (Fails Capacity)
        // 3. Wrong Type (Fails Type)
        // Result: No assignment.
        
        var busyCar = new CarCourier(1, 100, (0, 0)) { IsBusy = true };
        var smallCar = new CarCourier(2, 5, (0, 0)); // Capacity 5
        var moto = new MotoCourier(3, 100, (0, 0)); // Wrong Type

        var vehicles = new List<IVehicle> { busyCar, smallCar, moto };

        var order = new DeliveryOrder
        {
            Id = 1,
            PickupLocation = (0, 0),
            DeliveryLocation = (10, 10),
            PayloadSize = 10, // Needs > 5
            RequiredVehicleType = VehicleType.Car, // Needs Car
            TimeWindowStart = DateTime.Now,
            TimeWindowEnd = DateTime.Now.AddHours(1)
        };

        var service = new OrderAssignmentService();
        var result = service.AssignOrder(vehicles, order);

        Assert.Null(result);
    }
}
