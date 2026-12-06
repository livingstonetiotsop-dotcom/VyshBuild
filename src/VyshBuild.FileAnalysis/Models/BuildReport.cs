namespace VyshBuild.FileAnalysis.Models;

public class BuildReport
{
    public Guid Id { get; set; }

    public Guid SubmissionId { get; set; }

    public Guid ArtifactId { get; set; }

    public string AssignmentId { get; set; } = string.Empty;

    public string StudentName { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public bool Successful { get; set; }

    public List<string> Details { get; set; } = new();

    public DateTime AnalyzedAt { get; set; }
}
