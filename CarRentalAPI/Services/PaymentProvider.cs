public sealed record ProviderResult(bool Succeeded, string Reference, string? Message = null);

public interface IPaymentProvider
{
    Task<ProviderResult> ChargeAsync(decimal amount, string currency, string idempotencyKey, CancellationToken cancellationToken = default);
    Task<ProviderResult> RefundAsync(string providerReference, decimal amount, CancellationToken cancellationToken = default);
}

public sealed class FakePaymentProvider : IPaymentProvider
{
    private int _nextResult = 1;
    public bool NextChargeSucceeds { get; set; } = true;
    public bool NextRefundSucceeds { get; set; } = true;

    public Task<ProviderResult> ChargeAsync(decimal amount, string currency, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        var result = new ProviderResult(NextChargeSucceeds, $"fake-charge-{Interlocked.Increment(ref _nextResult)}");
        return Task.FromResult(result);
    }

    public Task<ProviderResult> RefundAsync(string providerReference, decimal amount, CancellationToken cancellationToken = default)
    {
        var result = new ProviderResult(NextRefundSucceeds, $"fake-refund-{Interlocked.Increment(ref _nextResult)}");
        return Task.FromResult(result);
    }
}

public interface IEmailSender
{
    Task SendAsync(string? email, string subject, string body, CancellationToken cancellationToken = default);
}

public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string? email, string subject, string body, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Local email notification to {Email}: {Subject}. {Body}", email, subject, body);
        return Task.CompletedTask;
    }
}
