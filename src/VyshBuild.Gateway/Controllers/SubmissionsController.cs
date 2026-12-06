using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace VyshBuild.Gateway.Controllers;

[ApiController]
[Route("api/submissions")]
public class SubmissionsController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;

    public SubmissionsController(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Submit(
        [FromForm] string studentName,
        [FromForm] string assignmentId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(studentName) ||
            string.IsNullOrWhiteSpace(assignmentId))
        {
            return BadRequest(new
            {
                message = "Student name and assignment ID are required."
            });
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest(new
            {
                message = "A non-empty source file is required."
            });
        }

        var submissionId = Guid.NewGuid();
        var storageClient = _httpClientFactory.CreateClient("FileStorage");
        var analysisClient = _httpClientFactory.CreateClient("FileAnalysis");
        Guid artifactId;

        try
        {
            using var uploadContent = new MultipartFormDataContent();
            await using var uploadStream = file.OpenReadStream();
            using var fileContent = new StreamContent(uploadStream);

            fileContent.Headers.ContentType = new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(file.ContentType)
                    ? "application/octet-stream"
                    : file.ContentType);

            uploadContent.Add(
                fileContent, "file", Path.GetFileName(file.FileName));

            using var storageResponse = await storageClient.PostAsync(
                "api/artifacts", uploadContent, cancellationToken);

            if (!storageResponse.IsSuccessStatusCode)
            {
                return StatusCode(502, new
                {
                    message = "File Storage Service could not save the submission.",
                    serviceStatus = (int)storageResponse.StatusCode
                });
            }

            var metadata = await storageResponse.Content
                .ReadFromJsonAsync<ArtifactMetadataResponse>(
                    cancellationToken: cancellationToken);

            if (metadata == null)
            {
                return StatusCode(502, new
                {
                    message = "File Storage Service returned an invalid response."
                });
            }

            artifactId = metadata.Id;
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new
            {
                message = "File Storage Service is unavailable. Please try again later."
            });
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return StatusCode(503, new
            {
                message = "File Storage Service timed out."
            });
        }

        try
        {
            using var artifactResponse = await storageClient.GetAsync(
                $"api/artifacts/{artifactId}", cancellationToken);

            if (!artifactResponse.IsSuccessStatusCode)
            {
                return StatusCode(502, new
                {
                    message = "The artifact was saved but could not be retrieved.",
                    artifactId
                });
            }

            await using var artifactStream =
                await artifactResponse.Content.ReadAsStreamAsync(cancellationToken);

            using var analysisContent = new MultipartFormDataContent();
            using var analysisFileContent = new StreamContent(artifactStream);

            analysisFileContent.Headers.ContentType =
                new MediaTypeHeaderValue("application/octet-stream");

            analysisContent.Add(
                analysisFileContent, "file", Path.GetFileName(file.FileName));

            var query =
                $"submissionId={submissionId}" +
                $"&artifactId={artifactId}" +
                $"&assignmentId={Uri.EscapeDataString(assignmentId)}" +
                $"&studentName={Uri.EscapeDataString(studentName)}";

            using var analysisResponse = await analysisClient.PostAsync(
                $"api/analysis?{query}", analysisContent, cancellationToken);

            var reportJson = await analysisResponse.Content
                .ReadAsStringAsync(cancellationToken);

            if (!analysisResponse.IsSuccessStatusCode)
            {
                return StatusCode(502, new
                {
                    message = "The artifact was stored, but File Analysis Service could not analyse it.",
                    submissionId,
                    artifactId,
                    serviceStatus = (int)analysisResponse.StatusCode,
                    details = reportJson
                });
            }

            using var reportDocument = JsonDocument.Parse(reportJson);

            return StatusCode((int)analysisResponse.StatusCode, new
            {
                submissionId,
                artifactId,
                report = reportDocument.RootElement.Clone()
            });
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new
            {
                message = "A required microservice is unavailable. The artifact may already be stored.",
                submissionId,
                artifactId
            });
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return StatusCode(503, new
            {
                message = "A microservice request timed out. The artifact may already be stored.",
                submissionId,
                artifactId
            });
        }
        catch (JsonException)
        {
            return StatusCode(502, new
            {
                message = "File Analysis Service returned an invalid report.",
                submissionId,
                artifactId
            });
        }
    }

    private sealed class ArtifactMetadataResponse
    {
        public Guid Id { get; set; }
    }
}
