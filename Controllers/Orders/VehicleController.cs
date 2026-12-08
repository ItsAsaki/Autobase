using System.Security.Claims;
using Autobase.Controllers.HttpTemplates;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Autobase.Controllers.Orders;

[ApiController]
[Authorize]
public sealed class VehicleController(IVehicleService vehicleService) : ControllerBase
{
    /// <summary>Returns the vehicles available to the signed-in account.</summary>
    [EndpointSummary("Get vehicles for the signed-in account")]
    [EndpointDescription("Returns the signed-in account's vehicle inventory.")]
    [HttpGet(GetTemplates.OrderVehicle)]
    [ProducesResponseType(typeof(VehicleListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<VehicleListResponse> Get(CancellationToken cancellationToken)
    {
        var accountReference = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(accountReference))
        {
            return Unauthorized();
        }

        return Ok(vehicleService.GetForAccount(accountReference, cancellationToken));
    }

    [HttpGet("order/vehicle/available")]
    [ProducesResponseType(typeof(VehicleListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<VehicleListResponse> GetAvailable(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(User.FindFirstValue(ClaimTypes.NameIdentifier)))
            return Unauthorized();

        return Ok(vehicleService.GetAvailable(cancellationToken));
    }

    [HttpPost(GetTemplates.OrderVehicleBuy)]
    [ProducesResponseType(typeof(VehicleListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<VehicleListResponse> Buy(
        BuyVehicleRequest request,
        CancellationToken cancellationToken)
    {
        var accountReference = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(accountReference))
            return Unauthorized();

        var result = vehicleService.Buy(accountReference, request.VehicleId, cancellationToken);
        return result.Status switch
        {
            VehicleOperationStatus.InvalidRequest => BadRequest(result.Message),
            VehicleOperationStatus.VehicleNotFound => NotFound(result.Message),
            _ => Ok(result.Response)
        };
    }

    [HttpPost(GetTemplates.OrderVehicleSell)]
    [ProducesResponseType(typeof(VehicleListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<VehicleListResponse> Sell(
        SellVehicleRequest request,
        CancellationToken cancellationToken)
    {
        var accountReference = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(accountReference))
            return Unauthorized();

        var result = vehicleService.Sell(accountReference, request.VehicleId, cancellationToken);
        return result.Status switch
        {
            VehicleOperationStatus.InvalidRequest => BadRequest(result.Message),
            VehicleOperationStatus.VehicleNotFound => NotFound(result.Message),
            _ => Ok(result.Response)
        };
    }
}

/// <summary>A vehicle returned by the vehicle inventory API.</summary>
/// <param name="Id">Unique vehicle identifier.</param>
/// <param name="Make">Vehicle manufacturer, for example Toyota or Honda.</param>
/// <param name="Model">Vehicle model, for example Corolla or Civic.</param>
/// <param name="Year">Vehicle model year.</param>
/// <param name="Price">Optional listed price.</param>
/// <param name="ImageUrl">Optional vehicle photo URL.</param>
/// <param name="Registration">Optional registration or plate identifier.</param>
/// <param name="Mileage">Optional odometer reading in miles.</param>
/// <param name="FuelType">Optional fuel or powertrain type.</param>
/// <param name="Transmission">Optional gearbox type.</param>
public sealed record VehicleResponse(
    string Id,
    string Make,
    string Model,
    int? Year,
    decimal? Price,
    string? ImageUrl,
    string? Registration,
    int? Mileage,
    string? FuelType,
    string? Transmission);

/// <summary>The vehicles available to an account.</summary>
public sealed record VehicleListResponse(IReadOnlyList<VehicleResponse> Vehicles);

public sealed record BuyVehicleRequest(string VehicleId);
public sealed record SellVehicleRequest(string VehicleId);
