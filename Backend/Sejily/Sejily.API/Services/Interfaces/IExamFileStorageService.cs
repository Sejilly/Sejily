using Microsoft.AspNetCore.Http;

namespace Sejily.API.Services.Interfaces
{
    public interface IExamFileStorageService
    {
        Task<string> SaveFileAsync(
            IFormFile file,
            CancellationToken cancellationToken = default);

        Task DeleteFileAsync(
            string fileRef,
            CancellationToken cancellationToken = default);

        // F7 B4: the extraction worker reads the stored PDF bytes back to send them
        // to the AI service (Spec 6.2). Same folder rules as SaveFileAsync.
        Task<byte[]> ReadFileAsync(
            string fileRef,
            CancellationToken cancellationToken = default);
    }
}