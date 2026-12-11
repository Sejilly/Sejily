using Sejily.API.Models.Enums.F7Request;

namespace Sejily.API.DTOs.Exams;

// The reply of POST api/exams/{examFileId}/explain: the changed parts of the details
// page, exactly the shape of the Flutter contract section 4. Same privacy rules as
// the details response: no OCR text, no raw AI JSON.
public sealed class ExplainResponse
{
    public required int ExamFileId { get; init; }

    public required ExplanationView? Explanation { get; init; }

    public required ExplainButtonView ExplainButton { get; init; }
}
