using HotelApp.Core.Models;

namespace HotelApp.Core.Records;

/// <summary>
/// Types records C# modernes (Cours 4 : fonctionnalités modernes).
/// </summary>
public sealed record DisponibiliteResult(
    TypeChambre TypeChambre,
    int NbChambresLibres,
    int NbNuits,
    decimal MontantTotal);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}

public sealed record ReservationCreationResult(
    bool Success,
    string Message,
    Reservation? Reservation = null);

public sealed record OperationResult(
    bool Success,
    string Message);
