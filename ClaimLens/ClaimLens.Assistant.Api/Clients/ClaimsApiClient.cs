using System.Net;

namespace ClaimLens.Assistant.Api.Clients;

public class ClaimsApiClient(HttpClient http)
{
    public async Task<ReportDto?> GetReportAsync(string accidentNumber, CancellationToken ct)
    {
        var response = await http.GetAsync($"api/accidents/{Uri.EscapeDataString(accidentNumber)}", ct);

        // "Not found" is a normal answer; check it before EnsureSuccessStatusCode, which throws on 404.
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ReportDto>(ct);
    }
}