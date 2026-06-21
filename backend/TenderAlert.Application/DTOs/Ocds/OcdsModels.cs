using System.Text.Json.Serialization;

namespace TenderAlert.Application.DTOs.Ocds;

// Trimmed-down models for the eTenders OCDS API response.
// Full schema: https://ocds-api.etenders.gov.za/swagger/index.html

public class OcdsReleasePackage
{
    [JsonPropertyName("releases")] public List<OcdsRelease>? Releases { get; set; }
    [JsonPropertyName("links")] public OcdsLinks? Links { get; set; }
}

public class OcdsLinks
{
    [JsonPropertyName("next")] public string? Next { get; set; }
}

public class OcdsRelease
{
    [JsonPropertyName("ocid")] public string? Ocid { get; set; }
    [JsonPropertyName("date")] public string? Date { get; set; }
    [JsonPropertyName("tender")] public OcdsTender? Tender { get; set; }
    [JsonPropertyName("buyer")] public OcdsBuyer? Buyer { get; set; }
}

public class OcdsBuyer
{
    [JsonPropertyName("name")] public string? Name { get; set; }
}

public class OcdsTender
{
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("title")] public string? Title { get; set; }
    [JsonPropertyName("status")] public string? Status { get; set; }
    [JsonPropertyName("category")] public string? Category { get; set; }
    [JsonPropertyName("province")] public string? Province { get; set; }
    [JsonPropertyName("deliveryLocation")] public string? DeliveryLocation { get; set; }
    [JsonPropertyName("specialConditions")] public string? SpecialConditions { get; set; }
    [JsonPropertyName("mainProcurementCategory")] public string? MainProcurementCategory { get; set; }
    [JsonPropertyName("description")] public string? Description { get; set; }
    [JsonPropertyName("eligibilityCriteria")] public string? EligibilityCriteria { get; set; }
    [JsonPropertyName("value")] public OcdsValue? Value { get; set; }
    [JsonPropertyName("tenderPeriod")] public OcdsPeriod? TenderPeriod { get; set; }
    [JsonPropertyName("briefingSession")] public OcdsBriefingSession? BriefingSession { get; set; }
    [JsonPropertyName("contactPerson")] public OcdsContactPerson? ContactPerson { get; set; }
    [JsonPropertyName("procuringEntity")] public OcdsProcuringEntity? ProcuringEntity { get; set; }
    [JsonPropertyName("documents")] public List<OcdsDocument>? Documents { get; set; }
}

public class OcdsValue
{
    [JsonPropertyName("amount")] public double Amount { get; set; }
    [JsonPropertyName("currency")] public string? Currency { get; set; }
}

public class OcdsPeriod
{
    [JsonPropertyName("startDate")] public string? StartDate { get; set; }
    [JsonPropertyName("endDate")] public string? EndDate { get; set; }
}

public class OcdsBriefingSession
{
    [JsonPropertyName("isSession")] public bool IsSession { get; set; }
    [JsonPropertyName("compulsory")] public bool Compulsory { get; set; }
    [JsonPropertyName("date")] public string? Date { get; set; }
    [JsonPropertyName("venue")] public string? Venue { get; set; }
}

public class OcdsContactPerson
{
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("email")] public string? Email { get; set; }
    [JsonPropertyName("telephoneNumber")] public string? TelephoneNumber { get; set; }
}

public class OcdsProcuringEntity
{
    [JsonPropertyName("name")] public string? Name { get; set; }
}

public class OcdsDocument
{
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("documentType")] public string? DocumentType { get; set; }
    [JsonPropertyName("title")] public string? Title { get; set; }
    [JsonPropertyName("url")] public string? Url { get; set; }
    [JsonPropertyName("format")] public string? Format { get; set; }
}
