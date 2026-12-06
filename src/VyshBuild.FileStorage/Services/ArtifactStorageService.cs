using System.Text.Json;
using VyshBuild.FileStorage.Models;

namespace VyshBuild.FileStorage.Services;

public class ArtifactStorageService
{
    private readonly string _storagePath;
    private readonly string _metadataPath;

    public ArtifactStorageService(IWebHostEnvironment environment)
    {
        _storagePath = Path.Combine(environment.ContentRootPath, "Storage", "Files");
        _metadataPath = Path.Combine(environment.ContentRootPath, "Storage", "Metadata");

        Directory.CreateDirectory(_storagePath);
        Directory.CreateDirectory(_metadataPath);
    }

    public async Task<ArtifactMetadata> SaveAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
        {
            throw new ArgumentException("The uploaded file is empty.");
        }

        var id = Guid.NewGuid();
        var extension = Path.GetExtension(file.FileName);
        var storedFileName = $"{id}{extension}";
        var filePath = Path.Combine(_storagePath, storedFileName);

        await using (var stream = new FileStream(filePath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var metadata = new ArtifactMetadata
        {
            Id = id,
            FileName = Path.GetFileName(file.FileName),
            ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                ? "application/octet-stream"
                : file.ContentType,
            Size = file.Length,
            UploadedAt = DateTime.UtcNow
        };

        var metadataFile = Path.Combine(_metadataPath, $"{id}.json");
        var json = JsonSerializer.Serialize(metadata, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        await File.WriteAllTextAsync(metadataFile, json, cancellationToken);

        return metadata;
    }

    public async Task<ArtifactMetadata?> GetMetadataAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var metadataFile = Path.Combine(_metadataPath, $"{id}.json");

        if (!File.Exists(metadataFile))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(metadataFile, cancellationToken);
        return JsonSerializer.Deserialize<ArtifactMetadata>(json);
    }

    public async Task<(Stream Content, ArtifactMetadata Metadata)?> GetFileAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var metadata = await GetMetadataAsync(id, cancellationToken);

        if (metadata == null)
        {
            return null;
        }

        var extension = Path.GetExtension(metadata.FileName);
        var storedFileName = $"{id}{extension}";
        var filePath = Path.Combine(_storagePath, storedFileName);

        if (!File.Exists(filePath))
        {
            return null;
        }

        var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read);

        return (stream, metadata);
    }
}
