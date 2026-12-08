namespace Autobase.Controllers.Orders;

public interface IVehicleService
{
    VehicleListResponse GetForAccount(string accountReference, CancellationToken cancellationToken);
    VehicleListResponse GetAvailable(CancellationToken cancellationToken);
    VehicleOperationResult Buy(string accountReference, string vehicleId, CancellationToken cancellationToken);
    VehicleOperationResult Sell(string accountReference, string vehicleId, CancellationToken cancellationToken);
}

public enum VehicleOperationStatus
{
    Success,
    InvalidRequest,
    VehicleNotFound
}

public sealed record VehicleOperationResult(
    VehicleOperationStatus Status,
    string? Message,
    VehicleListResponse Response);

public sealed class VehicleService(
    VehicleDbContext database,
    Autobase.Controllers.Accounts.AccountRepository accountRepository) : IVehicleService
{
    private const string DemoAccountReference = "1234";

    public VehicleListResponse GetForAccount(
        string accountReference,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var vehicles = database.Vehicles
            .Where(vehicle => vehicle.OwnerAccountReference == accountReference)
            .ToList()
            .Select(ToResponse)
            .ToList();
        return new VehicleListResponse(vehicles);
    }

    public VehicleListResponse GetAvailable(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var vehicles = database.Vehicles
            .Where(vehicle => vehicle.OwnerAccountReference == null)
            .ToList()
            .Select(ToResponse)
            .ToList();
        return new VehicleListResponse(vehicles);
    }

    public VehicleOperationResult Buy(
        string accountReference,
        string vehicleId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(vehicleId))
            return Failure(VehicleOperationStatus.InvalidRequest, "A vehicle must be selected.");

        var vehicle = database.Vehicles.FirstOrDefault(candidate =>
            candidate.Id == vehicleId && candidate.OwnerAccountReference == null);
        if (vehicle is null)
            return Failure(VehicleOperationStatus.VehicleNotFound, "That vehicle is no longer available.");
        if (!accountRepository.TrySpendMoney(accountReference, vehicle.Price ?? 0))
            return Failure(
                VehicleOperationStatus.InvalidRequest,
                $"You need {(vehicle.Price ?? 0).ToString("N0")} to buy this vehicle.");

        vehicle.OwnerAccountReference = accountReference;
        var suffixLength = Math.Min(4, vehicle.Id.Length);
        vehicle.Registration ??= $"AB{vehicle.Id.Substring(vehicle.Id.Length - suffixLength)}";
        database.SaveChanges();
        return Success(GetForAccount(accountReference, cancellationToken));
    }

    public VehicleOperationResult Sell(
        string accountReference,
        string vehicleId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(vehicleId))
            return Failure(VehicleOperationStatus.InvalidRequest, "Select a vehicle from your inventory.");

        var vehicle = database.Vehicles.FirstOrDefault(candidate =>
            candidate.Id == vehicleId &&
            candidate.OwnerAccountReference == accountReference);
        if (vehicle is null)
        {
            return Failure(
                VehicleOperationStatus.VehicleNotFound,
                "Only vehicles in your inventory can be sold.");
        }

        vehicle.OwnerAccountReference = null;
        vehicle.Registration = null;
        accountRepository.AddMoney(accountReference, vehicle.Price ?? 0);
        database.SaveChanges();
        return Success(GetForAccount(accountReference, cancellationToken));
    }

    private static VehicleOperationResult Success(VehicleListResponse response) =>
        new(VehicleOperationStatus.Success, null, response);

    private static VehicleOperationResult Failure(
        VehicleOperationStatus status,
        string message) =>
        new(status, message, new VehicleListResponse(Array.Empty<VehicleResponse>()));

    private static VehicleResponse ToResponse(VehicleRecord vehicle) =>
        new(
            vehicle.Id,
            vehicle.Make,
            vehicle.Model,
            vehicle.Year,
            vehicle.Price,
            vehicle.ImageUrl,
            vehicle.Registration,
            vehicle.Mileage,
            vehicle.FuelType,
            vehicle.Transmission);

    public static string DemoAccountReferenceValue => DemoAccountReference;
}
