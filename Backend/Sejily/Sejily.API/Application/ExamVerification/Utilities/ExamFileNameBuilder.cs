namespace Sejily.API.Application.ExamVerification;

/// <summary>Builds the suggested download name for a verified exam PDF.</summary>
public static class ExamFileNameBuilder
{
    public static string Build(string? examName, DateTime procedureDate, string? centerName) =>
        $"{ValueOrFallback(examName, "Exam")}_{procedureDate:yyyy-MM-dd}_{ValueOrFallback(centerName, "Center")}.pdf";

    private static string ValueOrFallback(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
}
