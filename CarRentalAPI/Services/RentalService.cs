using CarRentalAPI.Exceptions;
using Microsoft.EntityFrameworkCore;

public class RentalService
{
    private static readonly TimeZoneInfo BusinessTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kuala_Lumpur");
    private readonly ApplicationDbContext _context;
    private readonly ILogger<RentalService> _logger;
    private readonly IConfiguration _configuration;

    public RentalService(ApplicationDbContext context, ILogger<RentalService> logger, IConfiguration configuration)
    {
        _context = context;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task<decimal> CalculateFinalPrice(int carId, DateOnly start, DateOnly end)
    {
        var car = await _context.Cars.FindAsync(carId)
            ?? throw new NotFoundException("Car not found");

        return RentalPricing.Calculate(car, start, end);
    }

    public async Task<BookingResponseDto> SubmitBooking(BookingDto dto, int userId)
    {
        ValidateBookingDates(dto);

        var car = await _context.Cars.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.CarId)
            ?? throw new NotFoundException("Car not found");
        if (car.Status != CarStatus.Available)
            throw new ConflictException("This car is not available for booking.");

        var pendingHold = TimeSpan.FromHours(_configuration.GetValue("Booking:PendingHoldHours", 24d));
        var maxPending = _configuration.GetValue("Booking:MaxOpenPendingPerUser", 3);
        var now = DateTime.UtcNow;
        var openPendingCount = await _context.Bookings.CountAsync(booking =>
            booking.UserId == userId &&
            booking.Status == BookingStatus.Pending &&
            booking.CreatedAt > now.Subtract(pendingHold));
        if (openPendingCount >= maxPending)
            throw new ConflictException($"You can have at most {maxPending} open pending bookings.");

        var start = dto.StartDate.ToDateTime(TimeOnly.MinValue);
        var end = dto.EndDate.ToDateTime(TimeOnly.MinValue);
        var isBusy = await _context.Bookings.AnyAsync(booking =>
            booking.CarId == dto.CarId &&
            BookingStatusRules.BlockingStatuses.Contains(booking.Status) &&
            booking.StartDate < end && start < booking.EndDate);

        if (isBusy)
            throw new ConflictException("Car was booked just now.");

        var booking = new Booking
        {
            UserId = userId,
            CarId = dto.CarId,
            StartDate = start,
            EndDate = end,
            TotalPrice = RentalPricing.Calculate(car, dto.StartDate, dto.EndDate),
            Status = BookingStatus.Pending,
            CreatedAt = now
        };

        _context.Bookings.Add(booking);
        _context.BookingStatusHistory.Add(new BookingStatusHistory
        {
            Booking = booking,
            FromStatus = null,
            ToStatus = BookingStatus.Pending,
            ChangedByUserId = userId,
            ChangedAt = now,
            Note = "Booking submitted"
        });
        await _context.SaveChangesAsync();

        return ToResponse(booking, car.Brand, car.Model);
    }

    public async Task<IEnumerable<BookingResponseDto>> GetUserApplications(int userId)
    {
        var bookings = await _context.Bookings
            .Where(booking => booking.UserId == userId)
            .OrderByDescending(booking => booking.CreatedAt)
            .AsNoTracking()
            .Select(booking => new
            {
                booking.Id,
                booking.CarId,
                booking.Car.Brand,
                booking.Car.Model,
                booking.Status,
                booking.StartDate,
                booking.EndDate,
                booking.TotalPrice,
                booking.CreatedAt
            })
            .ToListAsync();

        return bookings.Select(booking => new BookingResponseDto(
            booking.Id, booking.CarId, booking.Brand, booking.Model, booking.Status,
            DateOnly.FromDateTime(booking.StartDate), DateOnly.FromDateTime(booking.EndDate),
            booking.TotalPrice, booking.CreatedAt));
    }

    public async Task<IEnumerable<AdminBookingResponseDto>> GetPendingApplications() =>
        (await GetAdminBookings(new BookingAdminFilterDto { Status = nameof(BookingStatus.Pending), PageSize = 100 }))
        .Items;

    public async Task<PagedResult<AdminBookingResponseDto>> GetAdminBookings(BookingAdminFilterDto filter)
    {
        if (filter.StartDate.HasValue && filter.EndDate.HasValue && filter.EndDate <= filter.StartDate)
            throw new BadRequestException("End date must be after start date.");

        var query = _context.Bookings.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            if (!BookingStatusRules.TryParse(filter.Status, out var status))
                throw new BadRequestException($"Invalid booking status: {filter.Status}");
            query = query.Where(booking => booking.Status == status);
        }
        if (filter.CarId.HasValue)
            query = query.Where(booking => booking.CarId == filter.CarId.Value);
        if (filter.StartDate.HasValue)
        {
            var start = filter.StartDate.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(booking => booking.EndDate > start);
        }
        if (filter.EndDate.HasValue)
        {
            var end = filter.EndDate.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(booking => booking.StartDate < end);
        }

        var totalCount = await query.CountAsync();
        var page = Math.Max(filter.Page, 1);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var rows = await query
            .OrderByDescending(booking => booking.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(booking => new
            {
                booking.Id,
                booking.CarId,
                booking.Car.Brand,
                booking.Car.Model,
                booking.Status,
                booking.StartDate,
                booking.EndDate,
                booking.TotalPrice,
                booking.CreatedAt,
                booking.User.FirstName,
                booking.User.LastName,
                booking.User.PhoneNumber,
                booking.User.Email
            })
            .ToListAsync();

        var items = rows.Select(booking => new AdminBookingResponseDto(
            booking.Id, booking.CarId, booking.Brand, booking.Model, booking.Status,
            DateOnly.FromDateTime(booking.StartDate), DateOnly.FromDateTime(booking.EndDate),
            booking.TotalPrice, booking.CreatedAt, booking.FirstName, booking.LastName,
            booking.PhoneNumber, booking.Email)).ToList();

        return new PagedResult<AdminBookingResponseDto>(items, page, pageSize, totalCount);
    }

    public async Task<AdminBookingResponseDto> GetBookingById(int bookingId, int? owningUserId = null)
    {
        var booking = await _context.Bookings.AsNoTracking()
            .Where(item => item.Id == bookingId && (!owningUserId.HasValue || item.UserId == owningUserId.Value))
            .Select(item => new
            {
                item.Id,
                item.CarId,
                item.Car.Brand,
                item.Car.Model,
                item.Status,
                item.StartDate,
                item.EndDate,
                item.TotalPrice,
                item.CreatedAt,
                item.User.FirstName,
                item.User.LastName,
                item.User.PhoneNumber,
                item.User.Email
            })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException($"Booking with ID {bookingId} not found");

        return new AdminBookingResponseDto(
            booking.Id, booking.CarId, booking.Brand, booking.Model, booking.Status,
            DateOnly.FromDateTime(booking.StartDate), DateOnly.FromDateTime(booking.EndDate),
            booking.TotalPrice, booking.CreatedAt, booking.FirstName, booking.LastName,
            booking.PhoneNumber, booking.Email);
    }

    public async Task<BookingResponseDto> CancelBooking(int bookingId, int userId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new BadRequestException("A cancellation reason is required.");

        var booking = await _context.Bookings.Include(item => item.Car)
            .FirstOrDefaultAsync(item => item.Id == bookingId && item.UserId == userId)
            ?? throw new NotFoundException($"Booking with ID {bookingId} not found");

        if (booking.Status is not (BookingStatus.Pending or BookingStatus.DocumentsVerified or BookingStatus.Approved or BookingStatus.Confirmed))
            throw new ConflictException($"A booking in {booking.Status} status cannot be cancelled by the customer.");

        var cutoffHours = _configuration.GetValue("Booking:CancellationCutoffHours", 24d);
        var startLocal = booking.StartDate.Date;
        var cancellationCutoff = startLocal.AddHours(-cutoffHours);
        var nowLocal = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, BusinessTimeZone).DateTime;
        if (nowLocal >= cancellationCutoff)
            throw new ConflictException("The booking is inside the cancellation cutoff window.");

        var previousStatus = booking.Status;
        booking.Status = BookingStatus.Cancelled;
        booking.CancellationReason = reason.Trim();
        AddStatusHistory(booking, previousStatus, BookingStatus.Cancelled, userId, booking.CancellationReason);
        await _context.SaveChangesAsync();

        return ToResponse(booking, booking.Car.Brand, booking.Car.Model);
    }

    public async Task UpdateApplicationStatus(int applicationId, string statusString, string? messageToCustomer, int changedByUserId)
    {
        if (!BookingStatusRules.TryParse(statusString, out var status))
            throw new BadRequestException($"Invalid application status: {statusString}");

        var application = await _context.Bookings.Include(item => item.Car).FirstOrDefaultAsync(item => item.Id == applicationId)
            ?? throw new NotFoundException($"Booking with ID {applicationId} not found");
        EnsureTransition(application.Status, status);
        if (BookingStatusRules.IsBlocking(status))
            await EnsureNoOverlap(application);

        var previousStatus = application.Status;
        application.Status = status;
        application.AdminMessage = messageToCustomer;
        var historyNote = messageToCustomer;
        if (status == BookingStatus.Completed)
        {
            var returnedAt = DateTime.UtcNow;
            var lateDays = CalculateLateReturnDays(application, returnedAt);
            application.ReturnedAt = returnedAt;
            application.LateFee = lateDays * application.Car.PricePerDay;
            historyNote = lateDays > 0
                ? $"Vehicle returned {lateDays} day(s) late."
                : "Vehicle returned.";
        }
        AddStatusHistory(application, previousStatus, status, changedByUserId, historyNote);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Booking {BookingId} status updated to {Status}", applicationId, status);
    }

    public async Task<BookingResponseDto> PickUpBooking(int bookingId, int changedByUserId)
    {
        var booking = await _context.Bookings.Include(item => item.Car)
            .FirstOrDefaultAsync(item => item.Id == bookingId)
            ?? throw new NotFoundException($"Booking with ID {bookingId} not found");
        EnsureTransition(booking.Status, BookingStatus.Active);

        var previousStatus = booking.Status;
        booking.Status = BookingStatus.Active;
        booking.PickedUpAt = DateTime.UtcNow;
        AddStatusHistory(booking, previousStatus, BookingStatus.Active, changedByUserId, "Vehicle picked up");
        await _context.SaveChangesAsync();
        return ToResponse(booking, booking.Car.Brand, booking.Car.Model);
    }

    public async Task<BookingResponseDto> ReturnBooking(int bookingId, int changedByUserId)
    {
        var booking = await _context.Bookings.Include(item => item.Car)
            .FirstOrDefaultAsync(item => item.Id == bookingId)
            ?? throw new NotFoundException($"Booking with ID {bookingId} not found");
        EnsureTransition(booking.Status, BookingStatus.Completed);

        var returnedAt = DateTime.UtcNow;
        var lateDays = CalculateLateReturnDays(booking, returnedAt);
        var previousStatus = booking.Status;
        booking.Status = BookingStatus.Completed;
        booking.ReturnedAt = returnedAt;
        booking.LateFee = lateDays * booking.Car.PricePerDay;
        AddStatusHistory(booking, previousStatus, BookingStatus.Completed, changedByUserId,
            lateDays > 0 ? $"Vehicle returned {lateDays} day(s) late." : "Vehicle returned.");
        await _context.SaveChangesAsync();
        return ToResponse(booking, booking.Car.Brand, booking.Car.Model);
    }

    public async Task<int> ExpirePendingBookings(CancellationToken cancellationToken)
    {
        var hold = TimeSpan.FromHours(_configuration.GetValue("Booking:PendingHoldHours", 24d));
        var cutoff = DateTime.UtcNow - hold;
        var expired = await _context.Bookings
            .Where(booking => booking.Status == BookingStatus.Pending && booking.CreatedAt <= cutoff)
            .ToListAsync(cancellationToken);

        foreach (var booking in expired)
        {
            booking.Status = BookingStatus.Cancelled;
            booking.CancellationReason = "Pending booking hold expired.";
            AddStatusHistory(booking, BookingStatus.Pending, BookingStatus.Cancelled, null, booking.CancellationReason);
        }

        if (expired.Count > 0)
            await _context.SaveChangesAsync(cancellationToken);
        return expired.Count;
    }

    private void ValidateBookingDates(BookingDto dto)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, BusinessTimeZone).DateTime);
        var configuredMaximumRentalDays = _configuration.GetValue("Booking:MaximumRentalDays", RentalPricing.MaximumRentalDays);
        var maximumRentalDays = Math.Min(configuredMaximumRentalDays, RentalPricing.MaximumRentalDays);

        if (dto.StartDate < today)
            throw new BadRequestException("Booking start date cannot be in the past.");
        if (dto.EndDate <= dto.StartDate)
            throw new BadRequestException("Booking end date must be after the start date.");
        if (dto.EndDate.DayNumber - dto.StartDate.DayNumber > maximumRentalDays)
            throw new BadRequestException($"Rental length cannot exceed {maximumRentalDays} days.");
        if (dto.DriverLicenseUrl is { Length: > 2048 } ||
            (dto.DriverLicenseUrl is not null &&
             (!Uri.TryCreate(dto.DriverLicenseUrl, UriKind.Absolute, out var licenseUri) ||
              (licenseUri.Scheme != Uri.UriSchemeHttp && licenseUri.Scheme != Uri.UriSchemeHttps))))
        {
            throw new BadRequestException("DriverLicenseUrl must be a valid HTTP or HTTPS URL no longer than 2048 characters.");
        }
    }

    private int CalculateLateReturnDays(Booking booking, DateTime returnedAt)
    {
        var returnedDateLocal = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(
            new DateTimeOffset(DateTime.SpecifyKind(returnedAt, DateTimeKind.Utc)), BusinessTimeZone).DateTime);
        var graceDays = _configuration.GetValue("Booking:LateReturnGraceDays", 0);
        return Math.Max(0, returnedDateLocal.DayNumber - DateOnly.FromDateTime(booking.EndDate).DayNumber - graceDays);
    }

    private async Task EnsureNoOverlap(Booking booking)
    {
        var overlaps = await _context.Bookings.AnyAsync(other =>
            other.Id != booking.Id &&
            other.CarId == booking.CarId &&
            BookingStatusRules.BlockingStatuses.Contains(other.Status) &&
            other.StartDate < booking.EndDate && booking.StartDate < other.EndDate);
        if (overlaps)
            throw new ConflictException("The car is no longer available for these dates.");
    }

    private static void EnsureTransition(BookingStatus current, BookingStatus next)
    {
        if (!BookingStatusRules.CanTransitionTo(current, next))
            throw new ConflictException($"Booking cannot transition from {current} to {next}.");
    }

    private void AddStatusHistory(Booking booking, BookingStatus? from, BookingStatus to, int? changedBy, string? note)
    {
        _context.BookingStatusHistory.Add(new BookingStatusHistory
        {
            Booking = booking,
            BookingId = booking.Id,
            FromStatus = from,
            ToStatus = to,
            ChangedByUserId = changedBy,
            ChangedAt = DateTime.UtcNow,
            Note = note
        });
    }

    private static BookingResponseDto ToResponse(Booking booking, string? brand, string? model) => new(
        booking.Id, booking.CarId, brand, model, booking.Status,
        DateOnly.FromDateTime(booking.StartDate), DateOnly.FromDateTime(booking.EndDate),
        booking.TotalPrice, booking.CreatedAt);
}
