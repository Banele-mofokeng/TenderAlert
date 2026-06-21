using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TenderAlert.Application.Interfaces;

namespace TenderAlert.Infrastructure.External;

/// <summary>
/// Sends WhatsApp messages via Evolution API - same integration pattern as QueueBot.
/// Configure BaseUrl, InstanceName and ApiKey in appsettings.
/// </summary>
public class EvolutionWhatsAppService : IWhatsAppService
{
    private readonly HttpClient _http;
    private readonly ILogger<EvolutionWhatsAppService> _logger;
    private readonly string _instance;

    public EvolutionWhatsAppService(HttpClient http, IConfiguration config, ILogger<EvolutionWhatsAppService> logger)
    {
        _http = http;
        _logger = logger;
        _instance = config["Evolution:InstanceName"] ?? "tenderalert";
    }

    public async Task<bool> SendTextAsync(string number, string message, CancellationToken ct = default)
    {
        try
        {
            var payload = new
            {
                number = number,
                text = message
            };

            var response = await _http.PostAsJsonAsync($"message/sendText/{_instance}", payload, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("WhatsApp send failed ({Status}): {Body}", response.StatusCode, body);
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "WhatsApp send threw for {Number}", number);
            return false;
        }
    }
}
