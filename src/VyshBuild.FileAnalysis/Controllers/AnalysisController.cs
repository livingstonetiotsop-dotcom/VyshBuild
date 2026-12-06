using Microsoft.AspNetCore.Mvc;
using VyshBuild.FileAnalysis.Services;

namespace VyshBuild.FileAnalysis.Controllers;

[ApiController]
[Route("api")]
public class AnalysisController : ControllerBase
{
    private readonly BuildAnalysisService _analysisService;
    private readonly ReportStorageService _reportStorage;

    public AnalysisController(
        BuildAnalysisService analysisService,
        ReportStorageService reportStorage)
    {
        _analysisService = analysisService;
        _reportStorage = reportStorage;
    }

    [HttpPost("analysis")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Analyze(
        Guid submissionId,
        Guid artifactId,
        string assignmentId,
        string studentName,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new
            {
                message = "A non-empty artifact file is required."
            });
        }

        await using var stream = file.OpenReadStream();

        var report = _analysisService.Analyze(
            submissionId,
            artifactId,
            assignmentId,
            studentName,
            file.FileName,
            stream);

        await _reportStorage.SaveAsync(report, cancellationToken);

        return CreatedAtAction(
            nameof(GetReport),
            new { id = report.Id },
            report);
    }

    [HttpGet("reports/{id:guid}")]
    public async Task<IActionResult> GetReport(
        Guid id,
        CancellationToken cancellationToken)
    {
        var report = await _reportStorage.GetByIdAsync(
            id,
            cancellationToken);

        if (report == null)
        {
            return NotFound(new
            {
                message = "Build report not found."
            });
        }

        return Ok(report);
    }

    [HttpGet("reports/assignment/{assignmentId}")]
    public async Task<IActionResult> GetAssignmentReports(
        string assignmentId,
        CancellationToken cancellationToken)
    {
        var reports = await _reportStorage.GetByAssignmentAsync(
            assignmentId,
            cancellationToken);

        return Ok(reports);
    }
}
