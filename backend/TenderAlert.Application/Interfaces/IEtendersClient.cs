using TenderAlert.Application.DTOs.Ocds;

namespace TenderAlert.Application.Interfaces;

/// <summary>Typed client for https://ocds-api.etenders.gov.za</summary>
public interface IEtendersClient
{
    /// <summary>Fetch one page of OCDS releases between two dates.</summary>
    Task<OcdsReleasePackage?> GetReleasesAsync(DateTime dateFrom, DateTime dateTo, int pageNumber, int pageSize, CancellationToken ct = default);
}
