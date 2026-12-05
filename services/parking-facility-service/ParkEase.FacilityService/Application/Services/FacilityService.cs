using Microsoft.EntityFrameworkCore;
using ParkEase.FacilityService.Application.DTOs.Common;
using ParkEase.FacilityService.Application.DTOs.Facilities;
using ParkEase.FacilityService.Application.DTOs.OperatingHours;
using ParkEase.FacilityService.Application.DTOs.Rates;
using ParkEase.FacilityService.Application.Interfaces;
using ParkEase.FacilityService.Domain.Entities;
using ParkEase.FacilityService.Domain.Enums;
using ParkEase.FacilityService.Infrastructure.Data;

namespace ParkEase.FacilityService.Application.Services;

public class FacilityService : IFacilityService
{
    private readonly FacilityDbContext _db;
    private readonly ILogger<FacilityService> _logger;

    public FacilityService(FacilityDbContext db, ILogger<FacilityService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<FacilityResponse> CreateFacilityAsync(string ownerId, CreateFacilityRequest request, CancellationToken ct = default)
    {
        ValidateOperatingHours(request.OperatingHours);

        var now = DateTime.UtcNow;
        var facility = new ParkingFacility
        {
            OwnerId = ownerId,
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Address = request.Address.Trim(),
            City = request.City.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            ContactPhone = request.ContactPhone.Trim(),
            ContactEmail = request.ContactEmail.Trim(),
            ApprovalStatus = ApprovalStatus.Pending,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            Availability = new ParkingAvailability
            {
                TotalCapacity = request.TotalCapacity,
                AvailableSpaces = request.TotalCapacity,
                UpdatedAt = now
            },
            Rates = new List<ParkingRate>
            {
                new()
                {
                    HourlyRate = request.HourlyRate,
                    Currency = string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency.Trim().ToUpperInvariant(),
                    DailyMaxRate = request.DailyMaxRate,
                    IsActive = true,
                    CreatedAt = now,
                    UpdatedAt = now
                }
            },
            OperatingHours = request.OperatingHours.Select(h => new FacilityOperatingHour
            {
                DayOfWeek = h.DayOfWeek,
                OpenTime = h.OpenTime,
                CloseTime = h.CloseTime,
                IsClosed = h.IsClosed,
                CreatedAt = now,
                UpdatedAt = now
            }).ToList()
        };

        _db.ParkingFacilities.Add(facility);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Facility {FacilityId} created by owner {OwnerId} with status Pending.", facility.Id, ownerId);
        return MapToResponse(facility);
    }

    public async Task<FacilityResponse> GetFacilityByIdAsync(Guid id, string? requesterId, bool isAdmin, CancellationToken ct = default)
    {
        var facility = await LoadFacilityWithDetailsAsync(id, asNoTracking: true, ct)
            ?? throw new KeyNotFoundException($"Parking facility '{id}' was not found.");

        var isPubliclyVisible = facility.ApprovalStatus == ApprovalStatus.Approved && facility.IsActive;
        var isOwner = !string.IsNullOrEmpty(requesterId) && facility.OwnerId == requesterId;

        if (!isPubliclyVisible && !isOwner && !isAdmin)
            throw new KeyNotFoundException($"Parking facility '{id}' was not found.");

        return MapToResponse(facility);
    }

    public async Task<PagedResponse<FacilityResponse>> GetFacilitiesByOwnerAsync(string ownerId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.ParkingFacilities
            .AsNoTracking()
            .Include(f => f.Availability)
            .Include(f => f.Rates.Where(r => r.IsActive))
            .Include(f => f.OperatingHours)
            .Where(f => f.OwnerId == ownerId)
            .OrderByDescending(f => f.CreatedAt);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResponse<FacilityResponse>
        {
            Items = items.Select(f => MapToResponse(f)).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<PagedResponse<FacilityResponse>> SearchFacilitiesAsync(FacilitySearchQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var baseQuery = _db.ParkingFacilities
            .AsNoTracking()
            .Include(f => f.Availability)
            .Include(f => f.Rates.Where(r => r.IsActive))
            .Include(f => f.OperatingHours)
            .Where(f => f.ApprovalStatus == ApprovalStatus.Approved && f.IsActive);

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim().ToLower();
            baseQuery = baseQuery.Where(f => f.City.ToLower().Contains(city));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            baseQuery = baseQuery.Where(f =>
                f.Name.ToLower().Contains(term) ||
                f.Address.ToLower().Contains(term) ||
                f.City.ToLower().Contains(term) ||
                f.Description.ToLower().Contains(term));
        }

        if (query.MinAvailableSpaces.HasValue)
        {
            baseQuery = baseQuery.Where(f => f.Availability != null && f.Availability.AvailableSpaces >= query.MinAvailableSpaces.Value);
        }

        if (query.MinRate.HasValue)
        {
            baseQuery = baseQuery.Where(f => f.Rates.Any(r => r.IsActive && r.HourlyRate >= query.MinRate.Value));
        }

        if (query.MaxRate.HasValue)
        {
            baseQuery = baseQuery.Where(f => f.Rates.Any(r => r.IsActive && r.HourlyRate <= query.MaxRate.Value));
        }

        var candidates = await baseQuery.ToListAsync(ct);

        var hasGeoFilter = query.Latitude.HasValue && query.Longitude.HasValue;
        var radiusKm = query.RadiusKm ?? 10.0;
        var nowUtc = DateTime.UtcNow;

        var projected = candidates.Select(f =>
        {
            double? distance = hasGeoFilter
                ? CalculateHaversineDistanceKm((double)query.Latitude!.Value, (double)query.Longitude!.Value, (double)f.Latitude, (double)f.Longitude)
                : null;
            return (Facility: f, DistanceKm: distance);
        });

        if (hasGeoFilter)
        {
            projected = projected.Where(x => x.DistanceKm <= radiusKm);
        }

        if (query.OpenNow == true)
        {
            projected = projected.Where(x => IsOpenAt(x.Facility.OperatingHours, nowUtc));
        }

        var desc = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        var sorted = (query.SortBy?.ToLowerInvariant()) switch
        {
            "distance" when hasGeoFilter => desc
                ? projected.OrderByDescending(x => x.DistanceKm)
                : projected.OrderBy(x => x.DistanceKm),
            "rate" => desc
                ? projected.OrderByDescending(x => x.Facility.Rates.FirstOrDefault(r => r.IsActive)?.HourlyRate ?? 0m)
                : projected.OrderBy(x => x.Facility.Rates.FirstOrDefault(r => r.IsActive)?.HourlyRate ?? 0m),
            "availablespaces" => desc
                ? projected.OrderByDescending(x => x.Facility.Availability?.AvailableSpaces ?? 0)
                : projected.OrderBy(x => x.Facility.Availability?.AvailableSpaces ?? 0),
            "name" => desc
                ? projected.OrderByDescending(x => x.Facility.Name)
                : projected.OrderBy(x => x.Facility.Name),
            _ => desc
                ? projected.OrderByDescending(x => x.Facility.CreatedAt)
                : projected.OrderBy(x => x.Facility.CreatedAt)
        };

        var filteredList = sorted.ToList();
        var totalCount = filteredList.Count;
        var pagedItems = filteredList
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => MapToResponse(x.Facility, x.DistanceKm))
            .ToList();

        return new PagedResponse<FacilityResponse>
        {
            Items = pagedItems,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<FacilityResponse> UpdateFacilityAsync(Guid id, string ownerId, UpdateFacilityRequest request, CancellationToken ct = default)
    {
        var facility = await LoadFacilityWithDetailsAsync(id, asNoTracking: false, ct)
            ?? throw new KeyNotFoundException($"Parking facility '{id}' was not found.");

        EnsureOwnership(facility, ownerId);

        facility.Name = request.Name.Trim();
        facility.Description = request.Description.Trim();
        facility.Address = request.Address.Trim();
        facility.City = request.City.Trim();
        facility.Latitude = request.Latitude;
        facility.Longitude = request.Longitude;
        facility.ContactPhone = request.ContactPhone.Trim();
        facility.ContactEmail = request.ContactEmail.Trim();
        if (request.IsActive.HasValue)
            facility.IsActive = request.IsActive.Value;

        if (request.TotalCapacity.HasValue && facility.Availability != null)
        {
            var occupied = facility.Availability.TotalCapacity - facility.Availability.AvailableSpaces;
            if (request.TotalCapacity.Value < occupied)
                throw new InvalidOperationException($"Cannot reduce total capacity below currently occupied spaces ({occupied}).");

            facility.Availability.TotalCapacity = request.TotalCapacity.Value;
            facility.Availability.AvailableSpaces = request.TotalCapacity.Value - occupied;
            facility.Availability.UpdatedAt = DateTime.UtcNow;
        }

        facility.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Facility {FacilityId} updated by owner {OwnerId}.", id, ownerId);
        return MapToResponse(facility);
    }

    public async Task DeleteFacilityAsync(Guid id, string requesterId, bool isAdmin, CancellationToken ct = default)
    {
        var facility = await _db.ParkingFacilities.FirstOrDefaultAsync(f => f.Id == id, ct)
            ?? throw new KeyNotFoundException($"Parking facility '{id}' was not found.");

        if (!isAdmin)
            EnsureOwnership(facility, requesterId);

        facility.IsActive = false;
        facility.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Facility {FacilityId} deactivated by user {UserId}.", id, requesterId);
    }

    public async Task<RateResponse> GetRatesAsync(Guid facilityId, CancellationToken ct = default)
    {
        var rate = await _db.ParkingRates
            .AsNoTracking()
            .Where(r => r.FacilityId == facilityId && r.IsActive)
            .OrderByDescending(r => r.UpdatedAt)
            .FirstOrDefaultAsync(ct)
            ?? throw new KeyNotFoundException($"Rates for parking facility '{facilityId}' were not found.");

        return new RateResponse
        {
            Id = rate.Id,
            FacilityId = rate.FacilityId,
            HourlyRate = rate.HourlyRate,
            Currency = rate.Currency,
            DailyMaxRate = rate.DailyMaxRate,
            IsActive = rate.IsActive,
            UpdatedAt = rate.UpdatedAt
        };
    }

    public async Task<RateResponse> UpdateRatesAsync(Guid facilityId, string ownerId, UpdateRateRequest request, CancellationToken ct = default)
    {
        var facility = await _db.ParkingFacilities
            .Include(f => f.Rates)
            .FirstOrDefaultAsync(f => f.Id == facilityId, ct)
            ?? throw new KeyNotFoundException($"Parking facility '{facilityId}' was not found.");

        EnsureOwnership(facility, ownerId);

        if (request.DailyMaxRate.HasValue && request.DailyMaxRate.Value < request.HourlyRate)
            throw new ArgumentException("Daily max rate cannot be less than hourly rate.");

        var now = DateTime.UtcNow;
        foreach (var existing in facility.Rates.Where(r => r.IsActive))
        {
            existing.IsActive = false;
            existing.UpdatedAt = now;
        }

        var newRate = new ParkingRate
        {
            FacilityId = facilityId,
            HourlyRate = request.HourlyRate,
            Currency = request.Currency.Trim().ToUpperInvariant(),
            DailyMaxRate = request.DailyMaxRate,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.ParkingRates.Add(newRate);
        facility.UpdatedAt = now;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Rates updated for facility {FacilityId} by owner {OwnerId}.", facilityId, ownerId);

        return new RateResponse
        {
            Id = newRate.Id,
            FacilityId = newRate.FacilityId,
            HourlyRate = newRate.HourlyRate,
            Currency = newRate.Currency,
            DailyMaxRate = newRate.DailyMaxRate,
            IsActive = newRate.IsActive,
            UpdatedAt = newRate.UpdatedAt
        };
    }

    public async Task<IReadOnlyList<OperatingHourDto>> GetOperatingHoursAsync(Guid facilityId, CancellationToken ct = default)
    {
        var exists = await _db.ParkingFacilities.AnyAsync(f => f.Id == facilityId, ct);
        if (!exists)
            throw new KeyNotFoundException($"Parking facility '{facilityId}' was not found.");

        var hours = await _db.FacilityOperatingHours
            .AsNoTracking()
            .Where(h => h.FacilityId == facilityId)
            .OrderBy(h => h.DayOfWeek)
            .ToListAsync(ct);

        return hours.Select(h => new OperatingHourDto
        {
            DayOfWeek = h.DayOfWeek,
            OpenTime = h.OpenTime,
            CloseTime = h.CloseTime,
            IsClosed = h.IsClosed
        }).ToList();
    }

    public async Task<IReadOnlyList<OperatingHourDto>> UpdateOperatingHoursAsync(Guid facilityId, string ownerId, UpdateOperatingHoursRequest request, CancellationToken ct = default)
    {
        ValidateOperatingHours(request.OperatingHours);

        var facility = await _db.ParkingFacilities
            .Include(f => f.OperatingHours)
            .FirstOrDefaultAsync(f => f.Id == facilityId, ct)
            ?? throw new KeyNotFoundException($"Parking facility '{facilityId}' was not found.");

        EnsureOwnership(facility, ownerId);

        _db.FacilityOperatingHours.RemoveRange(facility.OperatingHours);

        var now = DateTime.UtcNow;
        var updatedHours = request.OperatingHours.Select(h => new FacilityOperatingHour
        {
            FacilityId = facilityId,
            DayOfWeek = h.DayOfWeek,
            OpenTime = h.OpenTime,
            CloseTime = h.CloseTime,
            IsClosed = h.IsClosed,
            CreatedAt = now,
            UpdatedAt = now
        }).ToList();

        _db.FacilityOperatingHours.AddRange(updatedHours);
        facility.UpdatedAt = now;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Operating hours updated for facility {FacilityId} by owner {OwnerId}.", facilityId, ownerId);

        return updatedHours.OrderBy(h => h.DayOfWeek).Select(h => new OperatingHourDto
        {
            DayOfWeek = h.DayOfWeek,
            OpenTime = h.OpenTime,
            CloseTime = h.CloseTime,
            IsClosed = h.IsClosed
        }).ToList();
    }

    public async Task<PagedResponse<FacilityResponse>> GetPendingFacilitiesAsync(int page, int pageSize, CancellationToken ct = default)
        => await GetFacilitiesByStatusAsync(ApprovalStatus.Pending, page, pageSize, ct);

    public async Task<PagedResponse<FacilityResponse>> GetAllFacilitiesForAdminAsync(string? status, int page, int pageSize, CancellationToken ct = default)
    {
        ApprovalStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ApprovalStatus>(status, ignoreCase: true, out var parsed))
                throw new ArgumentException($"Invalid approval status '{status}'. Allowed values: Pending, Approved, Rejected.");
            parsedStatus = parsed;
        }

        return await GetFacilitiesByStatusAsync(parsedStatus, page, pageSize, ct);
    }

    public async Task<FacilityResponse> ApproveFacilityAsync(Guid id, string adminUserId, CancellationToken ct = default)
    {
        var facility = await LoadFacilityWithDetailsAsync(id, asNoTracking: false, ct)
            ?? throw new KeyNotFoundException($"Parking facility '{id}' was not found.");

        facility.ApprovalStatus = ApprovalStatus.Approved;
        facility.RejectionReason = null;
        facility.ReviewedBy = adminUserId;
        facility.ReviewedAt = DateTime.UtcNow;
        facility.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Facility {FacilityId} approved by admin {AdminId}.", id, adminUserId);

        return MapToResponse(facility);
    }

    public async Task<FacilityResponse> RejectFacilityAsync(Guid id, string adminUserId, RejectFacilityRequest request, CancellationToken ct = default)
    {
        var facility = await LoadFacilityWithDetailsAsync(id, asNoTracking: false, ct)
            ?? throw new KeyNotFoundException($"Parking facility '{id}' was not found.");

        facility.ApprovalStatus = ApprovalStatus.Rejected;
        facility.RejectionReason = request.Reason.Trim();
        facility.ReviewedBy = adminUserId;
        facility.ReviewedAt = DateTime.UtcNow;
        facility.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Facility {FacilityId} rejected by admin {AdminId}.", id, adminUserId);

        return MapToResponse(facility);
    }

    private async Task<PagedResponse<FacilityResponse>> GetFacilitiesByStatusAsync(ApprovalStatus? status, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.ParkingFacilities
            .AsNoTracking()
            .Include(f => f.Availability)
            .Include(f => f.Rates.Where(r => r.IsActive))
            .Include(f => f.OperatingHours)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(f => f.ApprovalStatus == status.Value);

        query = query.OrderByDescending(f => f.CreatedAt);

        var totalCount = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return new PagedResponse<FacilityResponse>
        {
            Items = items.Select(f => MapToResponse(f)).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    private Task<ParkingFacility?> LoadFacilityWithDetailsAsync(Guid id, bool asNoTracking, CancellationToken ct)
    {
        var query = _db.ParkingFacilities
            .Include(f => f.Availability)
            .Include(f => f.Rates.Where(r => r.IsActive))
            .Include(f => f.OperatingHours)
            .AsQueryable();

        if (asNoTracking)
            query = query.AsNoTracking();

        return query.FirstOrDefaultAsync(f => f.Id == id, ct);
    }

    private static void EnsureOwnership(ParkingFacility facility, string ownerId)
    {
        if (!string.Equals(facility.OwnerId, ownerId, StringComparison.Ordinal))
            throw new UnauthorizedAccessException("You do not have permission to modify this parking facility.");
    }

    private static void ValidateOperatingHours(IEnumerable<OperatingHourDto> hours)
    {
        var list = hours.ToList();
        if (list.Select(h => h.DayOfWeek).Distinct().Count() != list.Count)
            throw new ArgumentException("Duplicate DayOfWeek entries are not allowed in operating hours.");

        foreach (var hour in list.Where(h => !h.IsClosed))
        {
            if (hour.CloseTime <= hour.OpenTime)
                throw new ArgumentException($"CloseTime must be after OpenTime for {hour.DayOfWeek}.");
        }
    }

    private static bool IsOpenAt(IEnumerable<FacilityOperatingHour> hours, DateTime utcNow)
    {
        var today = hours.FirstOrDefault(h => h.DayOfWeek == utcNow.DayOfWeek);
        if (today == null || today.IsClosed)
            return false;

        var time = utcNow.TimeOfDay;
        return time >= today.OpenTime && time <= today.CloseTime;
    }

    private static double CalculateHaversineDistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double EarthRadiusKm = 6371.0;
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return Math.Round(EarthRadiusKm * c, 2);
    }

    private static double ToRadians(double deg) => deg * (Math.PI / 180.0);

    private static FacilityResponse MapToResponse(ParkingFacility facility, double? distanceKm = null)
    {
        var activeRate = facility.Rates.FirstOrDefault(r => r.IsActive);
        return new FacilityResponse
        {
            Id = facility.Id,
            OwnerId = facility.OwnerId,
            Name = facility.Name,
            Description = facility.Description,
            Address = facility.Address,
            City = facility.City,
            Latitude = facility.Latitude,
            Longitude = facility.Longitude,
            ContactPhone = facility.ContactPhone,
            ContactEmail = facility.ContactEmail,
            TotalCapacity = facility.Availability?.TotalCapacity ?? 0,
            AvailableSpaces = facility.Availability?.AvailableSpaces ?? 0,
            HourlyRate = activeRate?.HourlyRate ?? 0m,
            Currency = activeRate?.Currency ?? "USD",
            DailyMaxRate = activeRate?.DailyMaxRate,
            ApprovalStatus = facility.ApprovalStatus.ToString(),
            IsActive = facility.IsActive,
            RejectionReason = facility.RejectionReason,
            DistanceKm = distanceKm,
            OperatingHours = facility.OperatingHours
                .OrderBy(h => h.DayOfWeek)
                .Select(h => new OperatingHourDto
                {
                    DayOfWeek = h.DayOfWeek,
                    OpenTime = h.OpenTime,
                    CloseTime = h.CloseTime,
                    IsClosed = h.IsClosed
                }).ToList(),
            CreatedAt = facility.CreatedAt,
            UpdatedAt = facility.UpdatedAt
        };
    }
}
