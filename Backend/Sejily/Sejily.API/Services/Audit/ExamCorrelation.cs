using System.Security.Cryptography;
using System.Text;

namespace Sejily.API.Services.Audit;

public static class ExamCorrelation
{
    // One exam file always gets the same correlation id, on every attempt and after every
    // restart, so all its audit events can be traced together. Derived from the id, so old
    // rows and new rows need no backfill.
    public static Guid ForFile(int examFileId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"sejily-exam-file:{examFileId}"));
        return new Guid(hash.AsSpan(0, 16));
    }
}
