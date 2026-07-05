using Microsoft.AspNetCore.Mvc;
using backend_dotnet.Services;
using backend_dotnet.Models;

namespace backend_dotnet.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuditController : ControllerBase
    {
        private readonly AuditLogService _auditService;

        public AuditController(AuditLogService auditService)
        {
            _auditService = auditService;
        }

        // GET ALL LOGS
        [HttpGet]
        public async Task<IActionResult> GetLogs()
        {
            var logs = await _auditService.GetLogs();
            return Ok(logs);
        }
    }
}