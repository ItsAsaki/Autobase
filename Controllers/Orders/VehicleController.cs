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
}

/// <summary>A vehicle returned by the vehicle inventory API.</summary>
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
