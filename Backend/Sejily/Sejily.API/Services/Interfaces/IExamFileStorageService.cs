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
    }
}