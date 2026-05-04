using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddSingleton<ReportingClient>();
builder.Services.AddSingleton<GenerationClient>();
builder.Services.AddSingleton<SensorClient>();
var app = builder.Build();
app.MapControllers();
app.MapGet("/health", () => "healthy");
app.Run();

namespace AnalyticsSvc
{
    public class ReportingClient
    {
        private readonly HttpClient _http = new();
        private readonly string _baseUrl = Environment.GetEnvironmentVariable("REPORTING_SVC_URL") ?? "http://localhost:8085";
        public async Task<string> GetDailyGenerationAsync() => await _http.GetStringAsync($"{_baseUrl}/api/reports/daily-generation");
    }

    public class GenerationClient
    {
        private readonly HttpClient _http = new();
        private readonly string _baseUrl = Environment.GetEnvironmentVariable("GENERATION_SVC_URL") ?? "http://localhost:8081";
        public async Task<string> GetSummaryAsync() => await _http.GetStringAsync($"{_baseUrl}/api/generation/summary");
        public async Task<string> GetForecastAsync(int plantId) => await _http.GetStringAsync($"{_baseUrl}/api/generation/forecast?plantId={plantId}");
    }

    public class SensorClient
    {
        private readonly HttpClient _http = new();
        private readonly string _baseUrl = Environment.GetEnvironmentVariable("SENSOR_SVC_URL") ?? "http://localhost:8082";
        public async Task<string> GetBulkAsync(string ids) => await _http.GetStringAsync($"{_baseUrl}/api/sensor/bulk?ids={ids}");
    }
}

namespace AnalyticsSvc.Controllers
{
    [ApiController]
    [Route("api/analytics")]
    public class AnalyticsController : ControllerBase
    {
        private readonly ReportingClient _reporting;
        private readonly GenerationClient _generation;
        private readonly SensorClient _sensor;

        public AnalyticsController(ReportingClient reporting, GenerationClient generation, SensorClient sensor)
        { _reporting = reporting; _generation = generation; _sensor = sensor; }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var generation = await _generation.GetSummaryAsync();
            var sensors = await _sensor.GetBulkAsync("1,2,3,4,5");
            return Ok(new { Generation = generation, Sensors = sensors, Timestamp = DateTime.UtcNow });
        }

        [HttpGet("trends/{plantId}")]
        public async Task<IActionResult> GetTrends(int plantId)
        {
            var forecast = await _generation.GetForecastAsync(plantId);
            var report = await _reporting.GetDailyGenerationAsync();
            return Ok(new { PlantId = plantId, Forecast = forecast, DailyReport = report, AnalyzedAt = DateTime.UtcNow });
        }
    }
}
