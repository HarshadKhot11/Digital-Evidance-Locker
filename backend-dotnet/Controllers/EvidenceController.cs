using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using backend_dotnet.Models;
using backend_dotnet.Services;
using System.Security.Cryptography;

namespace backend_dotnet.Controllers
{
    [ApiController]
    [Route("api/evidence")]
    public class EvidenceController : ControllerBase
    {
        private readonly AuditLogService _auditService;
        private readonly IMongoCollection<Evidence> _collection;
        private readonly IMongoCollection<Case> _caseCollection;

        public EvidenceController(IMongoDatabase database, AuditLogService auditService)
        {
            _auditService = auditService;
            _collection = database.GetCollection<Evidence>("Evidence");
            _caseCollection = database.GetCollection<Case>("Cases");
        }

        private string GenerateFileHash(string filePath)
        {
            using (var sha256 = SHA256.Create())
            using (var stream = System.IO.File.OpenRead(filePath))
            {
                var hashBytes = sha256.ComputeHash(stream);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }

        // Get all evidence
        [HttpGet]
        public async Task<IActionResult> GetAllEvidence()
        {
            var evidenceList = await _collection
                .Find(_ => true)
                .Project(x => new
                {
                    id = x.Id,
                    caseNumber = x.CaseNumber,
                    fileName = x.FileName,
                    uploadedBy = x.UploadedBy,
                    fileHash = x.FileHash,
                    status = x.Status
                })
                .ToListAsync();

            return Ok(evidenceList);
        }

        // Get pending evidence
        [HttpGet("pending")]
        public async Task<IActionResult> GetPendingEvidence([FromQuery] string? caseNumber)
        {
            FilterDefinition<Evidence> filter;

            if (!string.IsNullOrEmpty(caseNumber))
                filter = Builders<Evidence>.Filter.Eq(e => e.CaseNumber, caseNumber);
            else
                filter = Builders<Evidence>.Filter.Eq(e => e.Status, "Pending");

            var evidenceList = await _collection
                .Find(filter)
                .Project(x => new
                {
                    id = x.Id,
                    fileName = x.FileName,
                    caseNumber = x.CaseNumber,
                    status = x.Status
                })
                .ToListAsync();

            return Ok(evidenceList);
        }

        // Get evidence by case number
        [HttpGet("case/{caseNumber}")]
        public async Task<IActionResult> GetByCaseNumber(string caseNumber)
        {
            var caseData = await _caseCollection
                .Find(c => c.CaseNumber.ToLower() == caseNumber.ToLower())
                .FirstOrDefaultAsync();

            if (caseData == null)
                return NotFound("Case not found");

            var files = await _collection
                .Find(e => e.CaseId == caseData.Id.ToString())
                .Project(x => new
                {
                    id = x.Id,
                    fileName = x.FileName,
                    caseNumber = x.CaseNumber,
                    contentType = x.ContentType,
                    fileSize = x.FileSize,
                    description = x.Description,
                    uploadedBy = x.UploadedBy,
                    uploadedAt = x.UploadedAt,
                    status = x.Status
                })
                .ToListAsync();

            return Ok(files);
        }

        // Dashboard stats
        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            var totalCases = await _caseCollection.CountDocumentsAsync(_ => true);
            var pending = await _collection.CountDocumentsAsync(x => x.Status == "Pending");
            var verified = await _collection.CountDocumentsAsync(x => x.Status == "Approved");
            var rejected = await _collection.CountDocumentsAsync(x => x.Status == "Rejected");

            return Ok(new
            {
                totalCases,
                pendingEvidence = pending,
                verifiedEvidence = verified,
                rejectedEvidence = rejected
            });
        }

        // Upload evidence
       [HttpPost("upload")]
public async Task<IActionResult> UploadEvidence(
    IFormFile file,
    [FromForm] string caseId,
    [FromForm] string uploadedBy
)
{
    if (file == null || string.IsNullOrEmpty(caseId))
        return BadRequest("Invalid data");

    var caseData = await _caseCollection
        .Find(c => c.Id.ToString() == caseId)
        .FirstOrDefaultAsync();

    if (caseData == null)
        return BadRequest("Case not found");

    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "Uploads");

    if (!Directory.Exists(uploadsFolder))
        Directory.CreateDirectory(uploadsFolder);

    var uniqueFileName = Guid.NewGuid() + "_" + file.FileName;
    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

    using (var stream = new FileStream(filePath, FileMode.Create))
    {
        await file.CopyToAsync(stream);
    }

    var fileHash = GenerateFileHash(filePath);

    var existingEvidence = await _collection
        .Find(x => x.CaseId == caseId && x.FileName == file.FileName)
        .FirstOrDefaultAsync();

    if (existingEvidence != null)
        return BadRequest("This file already exists for this case.");

    var evidence = new Evidence
    {
        CaseId = caseId,
        CaseNumber = caseData.CaseNumber,
        FileName = file.FileName,
        ContentType = file.ContentType,
        FileSize = file.Length,
        FilePath = filePath,
        UploadedBy = uploadedBy,
        UploadedAt = DateTime.UtcNow,
        FileHash = fileHash,
        Status = "Pending"
    };

    await _collection.InsertOneAsync(evidence);

    await _auditService.CreateLog(new AuditLog
    {
        UserId = evidence.UploadedBy,
        Action = "Upload Evidence",
        Details = "Uploaded file: " + evidence.FileName,
        Timestamp = DateTime.UtcNow
    });

    return Ok(new { message = "Evidence uploaded successfully" });
}
        // Download evidence
        [HttpGet("download/{id}")]
        public async Task<IActionResult> Download(string id)
        {
            var file = await _collection.Find(x => x.Id == id).FirstOrDefaultAsync();

            if (file == null)
                return NotFound("File not found");

            if (!System.IO.File.Exists(file.FilePath))
                return NotFound("Physical file missing");

            var currentHash = GenerateFileHash(file.FilePath);

            if (currentHash != file.FileHash)
                return BadRequest("Evidence integrity check failed.");

            var bytes = await System.IO.File.ReadAllBytesAsync(file.FilePath);

            return File(bytes, file.ContentType, file.FileName);
        }

        // Delete evidence
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEvidence(string id)
        {
            var evidence = await _collection.Find(x => x.Id == id).FirstOrDefaultAsync();

            if (evidence == null)
                return NotFound("Evidence not found");

            await _collection.DeleteOneAsync(x => x.Id == id);

            await _auditService.CreateLog(new AuditLog
            {
                UserId = User.Identity?.Name ?? "Officer",
                Action = "Delete Evidence",
                Details = "Deleted file: " + evidence.FileName,
                Timestamp = DateTime.UtcNow
            });

            return Ok(new { message = "Evidence deleted successfully" });
        }

        // Update status
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(string id, [FromBody] UpdateStatusDto model)
        {
            var update = Builders<Evidence>.Update.Set(x => x.Status, model.Status);

            var result = await _collection.UpdateOneAsync(x => x.Id == id, update);

            if (result.MatchedCount == 0)
                return NotFound("Evidence not found");

            return Ok(new { message = "Status updated successfully" });
        }

        // Verify evidence
        [HttpPut("verify/{id}")]
        public async Task<IActionResult> VerifyEvidence(string id)
        {
            var evidence = await _collection.Find(x => x.Id == id).FirstOrDefaultAsync();

            if (evidence == null)
                return NotFound("Evidence not found");

            await _collection.UpdateOneAsync(
                x => x.Id == id,
                Builders<Evidence>.Update.Set(x => x.Status, "Approved")
            );

            return Ok(new { message = "Evidence verified successfully" });
        }

        // Reject evidence
        [HttpPut("reject/{id}")]
        public async Task<IActionResult> RejectEvidence(string id)
        {
            var evidence = await _collection.Find(x => x.Id == id).FirstOrDefaultAsync();

            if (evidence == null)
                return NotFound("Evidence not found");

            await _collection.UpdateOneAsync(
                x => x.Id == id,
                Builders<Evidence>.Update.Set(x => x.Status, "Rejected")
            );

            return Ok(new { message = "Evidence rejected successfully" });
        }
    }
}