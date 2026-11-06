using System.ComponentModel.DataAnnotations;

public sealed class CancelBookingDto
{
    [Required, StringLength(500, MinimumLength = 1)]
    public string? Reason { get; set; }
}

public sealed class BookingAdminFilterDto
{
    public string? Status { get; set; }
    [Range(1, int.MaxValue)]
    public int? CarId { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;
    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
