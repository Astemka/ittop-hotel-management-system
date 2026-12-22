namespace IttopHotel.Web.Services;

public sealed record BookingResult(bool Success, int BookingId, string? Error)
{
    public static BookingResult Ok(int bookingId) => new(true, bookingId, null);

    public static BookingResult Fail(string error) => new(false, 0, error);
}
