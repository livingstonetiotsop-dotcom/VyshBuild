using System.Text.Json;
using VyshBuild.FileAnalysis.Models;

namespace VyshBuild.FileAnalysis.Services;

public class ReportStorageService
{
    private readonly string _reportsPath;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public ReportStorageService(IWebHostEnvironment environment)
    {
        _reportsPath = Path.Combine(
            environment.ContentRootPath,
            "Reports");

        Directory.CreateDirectory(_reportsPath);
    }

    public async Task SaveAsync(
        BuildReport report,
        CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(
            _reportsPath,
            $"{report.Id}.json");

        var json = JsonSerializer.Serialize(report, _jsonOptions);

        await File.WriteAllTextAsync(
            filePath,
            json,
            cancellationToken);
    }

    public async Task<BuildReport?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var filePath = Path.Combine(_reportsPath, $"{id}.json");

        if (!File.Exists(filePath))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(
            filePath,
            cancellationToken);

        return JsonSerializer.Deserialize<BuildReport>(json);
    }

    public async Task<List<BuildReport>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var reports = new List<BuildReport>();

        foreach (var filePath in Directory.GetFiles(_reportsPath, "*.json"))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var json = await File.ReadAllTextAsync(
                filePath,
                cancellationToken);

            var report = JsonSerializer.Deserialize<BuildReport>(json);

            if (report != null)
            {
                reports.Add(report);
            }
        }

        return reports
            .OrderByDescending(report => report.AnalyzedAt)
            .ToList();
    }

    public async Task<List<BuildReport>> GetByAssignmentAsync(
        string assignmentId,
        CancellationToken cancellationToken = default)
    {
        var reports = await GetAllAsync(cancellationToken);

        return reports
            .Where(report => report.AssignmentId.Equals(
                assignmentId,
                StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
