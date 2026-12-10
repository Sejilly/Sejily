using Sejily.API.Application.ExamVerification;
using Xunit;

namespace Sejily.API.Tests.Application.ExamVerification;

public sealed class ExamFileNameBuilderTests
{
    [Fact]
    public void Build_uses_exam_name_procedure_date_and_center_name()
    {
        var name = ExamFileNameBuilder.Build("CBC", new DateTime(2026, 12, 6), "مركز النور");

        Assert.Equal("CBC_2026-12-06_مركز النور.pdf", name);
    }

    [Fact]
    public void Build_uses_readable_fallbacks_for_missing_optional_names()
    {
        var name = ExamFileNameBuilder.Build(null, new DateTime(2026, 12, 6), " ");

        Assert.Equal("Exam_2026-12-06_Center.pdf", name);
    }
}
