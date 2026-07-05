using backend_dotnet.Models;
using MongoDB.Driver;

namespace backend_dotnet.Services
{
    public class MongoDbService
    {
        private readonly IMongoDatabase _database;

        public MongoDbService(IConfiguration configuration)
        {
            
            var connectionString = configuration["MongoDbSettings:ConnectionString"];
            var databaseName = configuration["MongoDbSettings:DatabaseName"];

            if (string.IsNullOrEmpty(connectionString) || string.IsNullOrEmpty(databaseName))
                throw new ArgumentException("MongoDB connection string or database name is missing in configuration");

            var client = new MongoClient(connectionString);
            _database = client.GetDatabase(databaseName);
        }

        public IMongoCollection<User> Users => _database.GetCollection<User>("Users");
        public IMongoCollection<Case> Cases => _database.GetCollection<Case>("Cases");
        public IMongoCollection<Evidence> Evidences => _database.GetCollection<Evidence>("Evidences");
        public IMongoCollection<AuditLog> AuditLogs =>
       _database.GetCollection<AuditLog>("AuditLog"); 
    }
}