namespace Sejily.API.DTOs.ExamVerification;

/// <summary>Response returned after a successful accept or reject decision.</summary>
public sealed record ExamFileVerificationActionResponse(int FileId, string Message);
