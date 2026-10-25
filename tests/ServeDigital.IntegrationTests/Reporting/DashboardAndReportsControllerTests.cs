using System.Net;
using System.Net.Http.Json;
using ServeDigital.Application.Reporting.Queries.GetCaseReport;
using ServeDigital.Application.Reporting.Queries.GetDashboardSummary;
using Xunit;

namespace ServeDigital.IntegrationTests.Reporting;

public class DashboardAndReportsControllerTests : IClassFixture<ServeDigitalFactory>
{
    private readonly ServeDigitalFactory _factory;

    public DashboardAndReportsControllerTests(ServeDigitalFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetDashboardSummary_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/dashboard/summary");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetDashboardSummary_AsApplicant_Returns403()
    {
        var client = await _factory.CreateApplicantClientAsync();

        var response = await client.GetAsync("/api/v1/dashboard/summary");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetDashboardSummary_AsOfficer_Returns403()
    {
        // CanViewReports policy requires Administrator or Supervisor
        var client = await _factory.CreateOfficerClientAsync();

        var response = await client.GetAsync("/api/v1/dashboard/summary");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetDashboardSummary_AsAdmin_Returns200WithMetrics()
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.GetAsync("/api/v1/dashboard/summary");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = await response.Content.ReadFromJsonAsync<DashboardSummaryDto>();
        Assert.NotNull(summary);
        Assert.True(summary.TotalCases >= 0);
        Assert.True(summary.TotalBusinessRecords >= 0);
        Assert.NotNull(summary.CasesByStatus);
        Assert.NotNull(summary.BusinessRecordsByStatus);
        Assert.NotNull(summary.RecentActivity);
    }

    [Fact]
    public async Task GetCaseReport_AsSupervisor_Returns200WithData()
    {
        var client = await _factory.CreateSupervisorClientAsync();

        var response = await client.GetAsync("/api/v1/reports/cases?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var report = await response.Content.ReadFromJsonAsync<CaseReportResult>();
        Assert.NotNull(report);
        Assert.True(report.TotalCount >= 0);
        Assert.Equal(1, report.Page);
    }

    [Fact]
    public async Task ExportCaseReport_AsAdmin_Returns200WithCsv()
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.GetAsync("/api/v1/reports/cases/export");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        var csv = await response.Content.ReadAsStringAsync();
        Assert.Contains("CaseReference,LegalName,BusinessType,CaseType,Status", csv);
    }

    [Fact]
    public async Task ExportCases_NeutralisesSpreadsheetFormulasInNames()
    {
        // Applicants choose business names, so a name must never run as a spreadsheet formula
        var applicant = await _factory.CreateApplicantClientAsync();
        var marker = Guid.NewGuid().ToString("N")[..8];
        var formulaName = $"=1+1 Formula {marker}";
        (await applicant.PostAsJsonAsync("/api/v1/registration-cases", new
        {
            legalName = formulaName,
            businessType = "SoleTrader",
        })).EnsureSuccessStatusCode();

        var supervisor = await _factory.CreateSupervisorClientAsync();
        var csv = await (await supervisor.GetAsync("/api/v1/reports/cases/export")).Content.ReadAsStringAsync();

        Assert.Contains($",\"'{formulaName}\",", csv);
        Assert.DoesNotContain($",\"{formulaName}\",", csv);
    }
}
