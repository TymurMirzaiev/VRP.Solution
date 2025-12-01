using Core.Models;
using Core.Services;

namespace VRP.UnitTests;

public class AssignmentTests
{
    [Fact]
    public void TestCapacityConstraintFailure()
    {
        // Scenario: Create a single MotoCourier with capacity 5. Create an order with a payload size of 10.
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

        // Assertion: Assert that the assignment service returns a result indicating no vehicle found.
        Assert.Null(result);
    }

    [Fact]
    public void TestTimeWindowFeasibility()
    {
        // Scenario: Create two identical CarCouriers. 
        // Place one very close to a pickup point and the other very far away. 
        // The far courier's estimated travel time pushes its arrival past the TimeWindowEnd.
        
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
            // Window allows for 10 minutes travel time
            TimeWindowStart = DateTime.Now,
            TimeWindowEnd = DateTime.Now.AddMinutes(10) 
        };

        var service = new OrderAssignmentService();
        var result = service.AssignOrder(vehicles, order);

        // Assertion: Assert that the assignment service assigns the order only to the near courier
        Assert.NotNull(result);
        Assert.Equal(nearCar.Id, result!.Id);
    }

    [Fact]
    public void TestTypePreferenceAndProximity()
    {
        // Scenario: Create one CarCourier (A) and one MotoCourier (B). 
        // Both are available and meet all hard constraints. 
        // The CarCourier (A) is slightly closer to the pickup location than the MotoCourier (B).
        // However, Moto is faster (0.75 vs 0.5).
        
        // Let's set distances such that Car is closer by distance, but Moto arrives sooner due to speed.
        // Car Speed = 0.5 units/min. Moto Speed = 0.75 units/min.
        
        // Car at distance 10. Time = 10 / 0.5 = 20 mins.
        // Moto at distance 12. Time = 12 / 0.75 = 16 mins.
        
        // So Car is closer (10 < 12), but Moto is faster (16 < 20).
        // The scoring logic prioritizes "Shortest estimated travel time".
        // So Moto should be selected.
        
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

        // Assertion: The assignment logic should select the vehicle with the best score (lowest travel time).
        // Moto time = 16, Car time = 20. Moto wins.
        Assert.NotNull(result);
        Assert.Equal(moto.Id, result!.Id);
    }
}
