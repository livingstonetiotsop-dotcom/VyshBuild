using Microsoft.AspNetCore.Mvc;
using VyshBuild.FileStorage.Services;

namespace VyshBuild.FileStorage.Controllers;

[ApiController]
[Route("api/artifacts")]
public class ArtifactsController : ControllerBase
{
    private readonly ArtifactStorageService _storageService;

    public ArtifactsController(ArtifactStorageService storageService)
    {
        _storageService = storageService;
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new
            {
                message = "Please upload a non-empty file."
            });
        }

        try
        {
            var artifact = await _storageService.SaveAsync(
                file,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetMetadata),
                new { id = artifact.Id },
                artifact);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Download(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _storageService.GetFileAsync(
            id,
            cancellationToken);

        if (result == null)
        {
            return NotFound(new
            {
                message = "Artifact not found."
            });
        }

        return File(
            result.Value.Content,
            result.Value.Metadata.ContentType,
            result.Value.Metadata.FileName);
    }

    [HttpGet("{id:guid}/metadata")]
    public async Task<IActionResult> GetMetadata(
        Guid id,
        CancellationToken cancellationToken)
    {
        var metadata = await _storageService.GetMetadataAsync(
            id,
            cancellationToken);

        if (metadata == null)
        {
            return NotFound(new
            {
                message = "Artifact not found."
            });
        }

        return Ok(metadata);
    }
}
