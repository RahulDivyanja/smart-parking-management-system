namespace ParkEase.AuthService.Domain.Constants;

public static class Roles
{
    public const string Driver = "Driver";
    public const string ParkingOwner = "ParkingOwner";
    public const string Admin = "Admin";

    public static readonly IReadOnlyList<string> All = new[] { Driver, ParkingOwner, Admin };
}
