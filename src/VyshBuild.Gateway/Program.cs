var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHttpClient("FileStorage", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["Services:FileStorage"]!);
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddHttpClient("FileAnalysis", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["Services:FileAnalysis"]!);
    client.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthorization();
app.MapControllers();

app.MapGet("/api/assignments/{assignmentId}/reports",
    async (string assignmentId, IHttpClientFactory factory, CancellationToken cancellationToken) =>
{
    var client = factory.CreateClient("FileAnalysis");

    try
    {
        using var response = await client.GetAsync(
            $"api/reports/assignment/{Uri.EscapeDataString(assignmentId)}",
            cancellationToken);

        if (!response.IsSuccessStatusCode)
            return Results.Problem(
                "File Analysis Service could not retrieve reports.",
                statusCode: 502);

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return Results.Content(json, "application/json");
    }
    catch (HttpRequestException)
    {
        return Results.Problem(
            "File Analysis Service is unavailable.",
            statusCode: 503);
    }
    catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
        return Results.Problem(
            "File Analysis Service request timed out.",
            statusCode: 503);
    }
});

app.Run();
