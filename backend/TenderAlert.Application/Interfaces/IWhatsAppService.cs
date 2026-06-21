namespace TenderAlert.Application.Interfaces;

/// <summary>Evolution API wrapper - same pattern as QueueBot.</summary>
public interface IWhatsAppService
{
    /// <param name="number">E.164 without plus, e.g. 27821234567</param>
    Task<bool> SendTextAsync(string number, string message, CancellationToken ct = default);
}
