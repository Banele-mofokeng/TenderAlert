using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using TenderAlert.Application.DTOs.Ocds;
using TenderAlert.Application.Interfaces;

namespace TenderAlert.Infrastructure.External;

/// <summary>
/// Client for the National Treasury eTenders OCDS API.
/// Swagger: https://ocds-api.etenders.gov.za/swagger/index.html
/// License: PDDL (public domain) - free for commercial use.
/// </summary>
public class EtendersClient : IEtendersClient
{
    private readonly HttpClient _http;
    private readonly ILogger<EtendersClient> _logger;

    public EtendersClient(HttpClient http, ILogger<EtendersClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<OcdsReleasePackage?> GetReleasesAsync(
        DateTime dateFrom, DateTime dateTo, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var url = $"api/OCDSReleases?PageNumber={pageNumber}&PageSize={pageSize}" +
                  $"&dateFrom={dateFrom:yyyy-MM-dd}&dateTo={dateTo:yyyy-MM-dd}";

        try
        {
            // Be a polite citizen - the API is a shared public resource.
            await Task.Delay(1000, ct);

            var response = await _http.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<OcdsReleasePackage>(cancellationToken: ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "eTenders API call failed: {Url}", url);
            throw;
        }
    }
}
