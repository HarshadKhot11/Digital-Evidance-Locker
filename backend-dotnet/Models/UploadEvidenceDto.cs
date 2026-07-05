using Microsoft.AspNetCore.Http;

namespace backend_dotnet.Models
{
    public class UploadEvidenceDto
    {
        public string CaseId { get; set; } = null!;
        public string UploadedBy { get; set; } = null!;
        public string Description { get; set; } = null!;

        public IFormFile File { get; set; } = null!;
    }
}