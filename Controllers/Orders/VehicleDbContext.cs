using Microsoft.EntityFrameworkCore;

namespace Autobase.Controllers.Orders;

public sealed class VehicleDbContext(DbContextOptions<VehicleDbContext> options)
    : DbContext(options)
{
    public DbSet<VehicleRecord> Vehicles => Set<VehicleRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VehicleRecord>().HasKey(vehicle => vehicle.Id);

        modelBuilder.Entity<VehicleRecord>().HasData(
            new VehicleRecord
            {
                Id = "demo-vehicle-001",
                Make = "Toyota",
                Model = "Corolla",
                Year = 2021,
                Price = 18995,
                ImageUrl = "/vehicles/toyota-corolla.jpg",
                Registration = "DEMO-001",
                Mileage = 28400,
                FuelType = "Hybrid",
                Transmission = "Automatic",
                OwnerAccountReference = "1234"
            },
            new VehicleRecord
            {
                Id = "demo-vehicle-002",
                Make = "Honda",
                Model = "Civic",
                Year = 2020,
                Price = 16450,
                ImageUrl = "/vehicles/honda-civic.jpg",
                Registration = "DEMO-002",
                Mileage = 40350,
                FuelType = "Petrol",
                Transmission = "Manual",
                OwnerAccountReference = "1234"
            },
            new VehicleRecord
            {
                Id = "demo-vehicle-003",
                Make = "Mazda",
                Model = "3",
                Year = 2022,
                Price = 21490,
                ImageUrl = "/vehicles/mazda-3.jpg",
                Registration = "DEMO-003",
                Mileage = 16200,
                FuelType = "Petrol",
                Transmission = "Automatic",
                OwnerAccountReference = "1234"
            },
            new VehicleRecord
            {
                Id = "available-vehicle-001",
                Make = "Tesla",
                Model = "Model 3",
                Year = 2023,
                Price = 31995,
                ImageUrl = "/vehicles/tesla-model-3.jpg",
                Mileage = 12500,
                FuelType = "Electric",
                Transmission = "Automatic"
            },
            new VehicleRecord
            {
                Id = "available-vehicle-002",
                Make = "BMW",
                Model = "3 Series",
                Year = 2021,
                Price = 24750,
                ImageUrl = "/vehicles/bmw-3-series.jpg",
                Mileage = 22100,
                FuelType = "Petrol",
                Transmission = "Automatic"
            },
            new VehicleRecord
            {
                Id = "available-vehicle-003",
                Make = "Audi",
                Model = "A3",
                Year = 2022,
                Price = 22990,
                ImageUrl = "/vehicles/audi-a3.jpg",
                Mileage = 18750,
                FuelType = "Petrol",
                Transmission = "Automatic"
            },
            new VehicleRecord
            {
                Id = "available-vehicle-004",
                Make = "Ford",
                Model = "Fiesta",
                Year = 2020,
                Price = 11995,
                ImageUrl = "/vehicles/ford-fiesta.jpg",
                Mileage = 34200,
                FuelType = "Petrol",
                Transmission = "Manual"
            },
            new VehicleRecord
            {
                Id = "available-vehicle-005",
                Make = "Volvo",
                Model = "XC40",
                Year = 2022,
                Price = 27950,
                ImageUrl = "/vehicles/volvo-xc40.jpg",
                Mileage = 9800,
                FuelType = "Hybrid",
                Transmission = "Automatic"
            },
            new VehicleRecord
            {
                Id = "available-vehicle-006",
                Make = "Volkswagen",
                Model = "Golf",
                Year = 2021,
                Price = 19850,
                ImageUrl = "/vehicles/volkswagen-golf.jpg",
                Mileage = 26700,
                FuelType = "Diesel",
                Transmission = "Manual"
            });
    }
}

public sealed class VehicleRecord
{
    public required string Id { get; set; }
    public required string Make { get; set; }
    public required string Model { get; set; }
    public int? Year { get; set; }
    public decimal? Price { get; set; }
    public string? ImageUrl { get; set; }
    public string? Registration { get; set; }
    public int? Mileage { get; set; }
    public string? FuelType { get; set; }
    public string? Transmission { get; set; }
    public string? OwnerAccountReference { get; set; }
}
