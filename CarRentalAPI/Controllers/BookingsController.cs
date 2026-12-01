using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly RentalService _rentalService;

    public BookingsController(RentalService rentalService) => _rentalService = rentalService;

    [Authorize]
    [HttpPost("submit-booking")]
    public async Task<IActionResult> SubmitBooking(BookingDto dto)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse.ErrorResult("Invalid or missing user ID in claims."));

        var booking = await _rentalService.SubmitBooking(dto, userId);
        var body = ApiResponse<BookingResponseDto>.SuccessResponse(booking, "Booking submitted.");
        return Created($"/api/v1/Bookings/{booking.Id}", body);
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> GetMyApplications()
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse.ErrorResult("Invalid or missing user ID in claims."));

        var bookings = await _rentalService.GetUserApplications(userId);
        return Ok(ApiResponse<IEnumerable<BookingResponseDto>>.SuccessResponse(bookings));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("pending")]
    public async Task<IActionResult> GetPendingApplications([FromQuery] BookingAdminFilterDto filter)
    {
        var bookings = await _rentalService.GetPendingApplications(filter);
        return Ok(ApiResponse<PagedResult<AdminBookingResponseDto>>.SuccessResponse(bookings));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetBookings([FromQuery] BookingAdminFilterDto filter)
    {
        var bookings = await _rentalService.GetAdminBookings(filter);
        return Ok(ApiResponse<PagedResult<AdminBookingResponseDto>>.SuccessResponse(bookings));
    }

    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetBookingById(int id)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse.ErrorResult("Invalid or missing user ID in claims."));

        int? ownerId = User.IsInRole("Admin") ? null : userId;
        var booking = await _rentalService.GetBookingById(id, ownerId);
        return Ok(ApiResponse<AdminBookingResponseDto>.SuccessResponse(booking));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateApplicationStatus(int id, ApplicationStatusDto dto)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse.ErrorResult("Invalid or missing user ID in claims."));

        await _rentalService.UpdateApplicationStatus(id, dto.Status, dto.MessageToCustomer, userId);
        return Ok(ApiResponse.SuccessResult("Application status updated."));
    }

    [Authorize(Roles = "Customer")]
    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> CancelBooking(int id, CancelBookingDto dto)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse.ErrorResult("Invalid or missing user ID in claims."));

        var booking = await _rentalService.CancelBooking(id, userId, dto.Reason!);
        return Ok(ApiResponse<BookingResponseDto>.SuccessResponse(booking, "Booking cancelled."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:int}/pickup")]
    public async Task<IActionResult> PickUpBooking(int id)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse.ErrorResult("Invalid or missing user ID in claims."));

        var booking = await _rentalService.PickUpBooking(id, userId);
        return Ok(ApiResponse<BookingResponseDto>.SuccessResponse(booking, "Vehicle pickup recorded."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:int}/return")]
    public async Task<IActionResult> ReturnBooking(int id)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse.ErrorResult("Invalid or missing user ID in claims."));

        var booking = await _rentalService.ReturnBooking(id, userId);
        return Ok(ApiResponse<BookingResponseDto>.SuccessResponse(booking, "Vehicle return recorded."));
    }

    private bool TryGetUserId(out int userId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
