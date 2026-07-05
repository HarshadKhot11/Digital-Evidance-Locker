using backend_dotnet.Models;
using MongoDB.Driver;

public class CaseService
{
    private readonly IMongoCollection<Case> _cases;

    public CaseService(IConfiguration config)
    {
        var client = new MongoClient(config.GetConnectionString("MongoDb"));
        var database = client.GetDatabase("EvidenceLockerDb");
        _cases = database.GetCollection<Case>("Cases");
    }

    // 🔎 Search by CaseNumber
    public async Task<Case?> GetByCaseNumberAsync(string caseNumber)
    {
        return await _cases
            .Find(c => c.CaseNumber == caseNumber)
            .FirstOrDefaultAsync();
    }
}