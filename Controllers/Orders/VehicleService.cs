namespace Autobase.Controllers.Orders;

public interface IVehicleService
{
    VehicleListResponse GetForAccount(string accountReference, CancellationToken cancellationToken);
}

public sealed class VehicleService : IVehicleService
{
    private const string DemoAccountReference = "1234";

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<VehicleResponse>> VehiclesByAccount =
        new Dictionary<string, IReadOnlyList<VehicleResponse>>(StringComparer.Ordinal)
        {
            [DemoAccountReference] =
            [
                new(
                    "demo-vehicle-001",
                    "Toyota",
                    "Corolla",
                    2021,
                    null,
                    null,
                    "DEMO-001",
                    28400,
                    "Hybrid",
                    "Automatic"),
                new(
                    "demo-vehicle-002",
                    "Honda",
                    "Civic",
                    2020,
                    null,
                    null,
                    "DEMO-002",
                    40350,
                    "Petrol",
                    "Manual"),
                new(
                    "demo-vehicle-003",
                    "Mazda",
                    "3",
                    2022,
                    null,
                    null,
                    "DEMO-003",
                    16200,
                    "Petrol",
                    "Automatic")
            ]
        };

    public VehicleListResponse GetForAccount(
        string accountReference,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var vehicles = VehiclesByAccount.TryGetValue(accountReference, out var accountVehicles)
            ? accountVehicles
            : Array.Empty<VehicleResponse>();
        return new VehicleListResponse(vehicles);
    }
}
