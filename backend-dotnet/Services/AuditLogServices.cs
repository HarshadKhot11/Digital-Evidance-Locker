using backend_dotnet.Models;
using MongoDB.Driver;

namespace backend_dotnet.Services
{
    public class AuditLogService
    {
        private readonly IMongoCollection<AuditLog> _auditLogs;

        public AuditLogService(IMongoDatabase database)
        {
            _auditLogs = database.GetCollection<AuditLog>("AuditLogs");
        }

        // SAVE LOG
        public async Task CreateLog(AuditLog log)
        {
            await _auditLogs.InsertOneAsync(log);
        }

        // GET LOGS  ✅ ADD THIS METHOD
        public async Task<List<AuditLog>> GetLogs()
        {
            return await _auditLogs.Find(_ => true).ToListAsync();
        }
    }
}