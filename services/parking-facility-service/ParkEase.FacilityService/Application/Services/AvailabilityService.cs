using Microsoft.EntityFrameworkCore;
using ParkEase.FacilityService.Application.DTOs.Availability;
using ParkEase.FacilityService.Application.Interfaces;
using ParkEase.FacilityService.Infrastructure.Data;

namespace ParkEase.FacilityService.Application.Services;

public class AvailabilityService : IAvailabilityService
{
    private const int MaxConcurrencyRetries = 3;
    private readonly FacilityDbContext _db;
    private readonly ILogger<AvailabilityService> _logger;

    public AvailabilityService(FacilityDbContext db, ILogger<AvailabilityService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<AvailabilityResponse> GetAvailabilityAsync(Guid facilityId, CancellationToken ct = default)
    {
        var availability = await _db.ParkingAvailabilities
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.FacilityId == facilityId, ct)
            ?? throw new KeyNotFoundException($"Availability for parking facility '{facilityId}' was not found.");

        return MapToResponse(availability);
    }

    public async Task<AvailabilityResponse> UpdateAvailabilityAsync(
        Guid facilityId,
        string ownerId,
        UpdateAvailabilityRequest request,
        CancellationToken ct = default)
    {
        if (request.AvailableSpaces.HasValue == request.Delta.HasValue)
            throw new ArgumentException("Provide either AvailableSpaces or Delta, but not both.");

        for (var attempt = 1; attempt <= MaxConcurrencyRetries; attempt++)
        {
            using var transaction = _db.Database.IsRelational()
                ? await _db.Database.BeginTransactionAsync(ct)
                : null;

            var availability = await _db.ParkingAvailabilities
                .Include(a => a.Facility)
                .FirstOrDefaultAsync(a => a.FacilityId == facilityId, ct)
                ?? throw new KeyNotFoundException($"Parking facility '{facilityId}' was not found.");

            if (!string.Equals(availability.Facility.OwnerId, ownerId, StringComparison.Ordinal))
                throw new UnauthorizedAccessException("You do not have permission to update availability for this facility.");

            var nextSpaces = request.AvailableSpaces ?? (availability.AvailableSpaces + request.Delta!.Value);

            if (nextSpaces < 0)
                throw new InvalidOperationException("Available spaces cannot be negative.");

            if (nextSpaces > availability.TotalCapacity)
                throw new InvalidOperationException($"Available spaces ({nextSpaces}) cannot exceed total capacity ({availability.TotalCapacity}).");

            availability.AvailableSpaces = nextSpaces;
            availability.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _db.SaveChangesAsync(ct);
                if (transaction != null)
                    await transaction.CommitAsync(ct);

                _logger.LogInformation(
                    "Availability updated for facility {FacilityId} to {AvailableSpaces}/{TotalCapacity} by owner {OwnerId}.",
                    facilityId, availability.AvailableSpaces, availability.TotalCapacity, ownerId);

                return MapToResponse(availability);
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxConcurrencyRetries)
            {
                _logger.LogWarning("Concurrency conflict updating availability for facility {FacilityId} (attempt {Attempt}). Retrying...", facilityId, attempt);
                _db.Entry(availability).State = EntityState.Detached;
            }
        }

        throw new InvalidOperationException("Availability was modified concurrently. Please retry the request.");
    }

    private static AvailabilityResponse MapToResponse(Domain.Entities.ParkingAvailability availability) => new()
    {
        FacilityId = availability.FacilityId,
        TotalCapacity = availability.TotalCapacity,
        AvailableSpaces = availability.AvailableSpaces,
        UpdatedAt = availability.UpdatedAt
    };
}
