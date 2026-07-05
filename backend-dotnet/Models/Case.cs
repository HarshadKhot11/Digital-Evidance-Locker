using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;

namespace backend_dotnet.Models
{
    [BsonIgnoreExtraElements]
    public class Case
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        [JsonPropertyName("id")]    // ✅ force JSON field name as "id"
        public string Id { get; set; } = string.Empty;

        [BsonElement("caseName")]
        public string CaseName { get; set; } = string.Empty;

        [BsonElement("caseNumber")]
        public string CaseNumber { get; set; } = string.Empty;

        [BsonElement("description")]
        public string Description { get; set; } = string.Empty;

        [BsonElement("status")]
        public string Status { get; set; } = "Active";
    }
}