using System.IO.Compression;
using VyshBuild.FileAnalysis.Models;

namespace VyshBuild.FileAnalysis.Services;

public class BuildAnalysisService
{
    public BuildReport Analyze(
        Guid submissionId,
        Guid artifactId,
        string assignmentId,
        string studentName,
        string fileName,
        Stream fileStream)
    {
        var report = new BuildReport
        {
            Id = Guid.NewGuid(),
            SubmissionId = submissionId,
            ArtifactId = artifactId,
            AssignmentId = assignmentId,
            StudentName = studentName,
            AnalyzedAt = DateTime.UtcNow
        };

        if (fileStream == null || !fileStream.CanRead)
        {
            report.Status = "Failed";
            report.Details.Add("Artifact stream is unavailable.");
            return report;
        }

        if (fileStream.CanSeek && fileStream.Length == 0)
        {
            report.Status = "Failed";
            report.Details.Add("Artifact file is empty.");
            return report;
        }

        if (!string.Equals(
                Path.GetExtension(fileName),
                ".zip",
                StringComparison.OrdinalIgnoreCase))
        {
            report.Status = "Failed";
            report.Details.Add("Submission must be a ZIP archive.");
            return report;
        }

        try
        {
            using var archive = new ZipArchive(
                fileStream,
                ZipArchiveMode.Read,
                leaveOpen: true);

            var files = archive.Entries
                .Where(entry => !string.IsNullOrEmpty(entry.Name))
                .Select(entry => entry.FullName)
                .ToList();

            if (files.Count == 0)
            {
                report.Status = "Failed";
                report.Details.Add("ZIP archive contains no files.");
                return report;
            }

            report.Details.Add($"Archive contains {files.Count} files.");

            var isDotNet = files.Any(file =>
                file.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) ||
                file.EndsWith(".sln", StringComparison.OrdinalIgnoreCase));

            var isCpp = files.Any(file =>
                file.EndsWith(".cpp", StringComparison.OrdinalIgnoreCase)) &&
                files.Any(file =>
                    file.EndsWith("CMakeLists.txt", StringComparison.OrdinalIgnoreCase));

            var isPython = files.Any(file =>
                file.EndsWith(".py", StringComparison.OrdinalIgnoreCase));

            if (isDotNet)
                report.Details.Add(".NET project structure detected.");

            if (isCpp)
                report.Details.Add("C++ project structure detected.");

            if (isPython)
                report.Details.Add("Python project structure detected.");

            if (!isDotNet && !isCpp && !isPython)
            {
                report.Status = "Failed";
                report.Details.Add("No recognized project structure was found.");
                return report;
            }

            report.Status = "Passed";
            report.Successful = true;
            report.Details.Add(
                "Basic structural checks passed. No actual compilation was performed.");

            return report;
        }
        catch (InvalidDataException)
        {
            report.Status = "Failed";
            report.Details.Add("The uploaded file is not a valid ZIP archive.");
            return report;
        }
    }
}
