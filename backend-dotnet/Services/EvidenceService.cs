using MongoDB.Driver;
using backend_dotnet.Models;

public class EvidenceService
{
    private readonly IMongoCollection<Evidence> _evidenceCollection;

    public EvidenceService(IMongoDatabase database)
    {
        _evidenceCollection = database.GetCollection<Evidence>("Evidence");
    }

    public async Task<List<Evidence>> GetByStatusAsync(string status)
    {
        return await _evidenceCollection
            .Find(e => e.Status == status)
            .ToListAsync();
    }
}