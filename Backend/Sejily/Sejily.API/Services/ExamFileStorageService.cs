using Sejily.API.Services.Interfaces;

namespace Sejily.API.Services
{
    public class ExamFileStorageService : IExamFileStorageService
    {
        private readonly IConfiguration _configuration;

        public ExamFileStorageService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<string> SaveFileAsync(
            IFormFile file,
            CancellationToken cancellationToken = default)
        {
            string folderPath = _configuration["FileStorage:ExamFilesPath"]
                ?? Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "PrivateFiles",
                    "Exams");

            Directory.CreateDirectory(folderPath);

            // Generate a random name instead of using the uploaded name.
            string fileName = $"{Guid.NewGuid():N}.pdf";

            string fullPath = Path.Combine(folderPath, fileName);

            using (var stream = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                await file.CopyToAsync(stream, cancellationToken);
            }

            // Store the relative reference in the database.
            return fileName;
        }

        public Task DeleteFileAsync(
            string fileRef,
            CancellationToken cancellationToken = default)
        {
            string folderPath = _configuration["FileStorage:ExamFilesPath"]
                ?? Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "PrivateFiles",
                    "Exams");

            string fullPath = Path.Combine(folderPath, fileRef);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            return Task.CompletedTask;
        }

        public async Task<byte[]> ReadFileAsync(
            string fileRef,
            CancellationToken cancellationToken = default)
        {
            string folderPath = _configuration["FileStorage:ExamFilesPath"]
                ?? Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "PrivateFiles",
                    "Exams");

            string fullPath = Path.Combine(folderPath, fileRef);

            return await File.ReadAllBytesAsync(fullPath, cancellationToken);
        }
    }
}