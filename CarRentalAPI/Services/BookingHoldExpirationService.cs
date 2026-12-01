using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CarRentalAPI.Services;

public sealed class BookingHoldExpirationService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<BookingHoldExpirationService> _logger;

    public BookingHoldExpirationService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<BookingHoldExpirationService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var sweepMinutes = Math.Max(1, _configuration.GetValue("Booking:PendingHoldSweepMinutes", 5));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var rentalService = scope.ServiceProvider.GetRequiredService<RentalService>();
                var expiredCount = await rentalService.ExpirePendingBookings(stoppingToken);
                if (expiredCount > 0)
                    _logger.LogInformation("Expired {ExpiredCount} pending bookings", expiredCount);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Pending booking expiration failed");
            }

            await Task.Delay(TimeSpan.FromMinutes(sweepMinutes), stoppingToken);
        }
    }
}
