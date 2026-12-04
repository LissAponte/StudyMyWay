using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace StudyMyWay.Components.Pages.Service
{
    // One data protection key, saved as the XML that ASP.NET gives us.
    public sealed class DataProtectionKeyDocument
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        public string FriendlyName { get; set; } = "";
        public string Xml { get; set; } = "";
    }

    // Stores the keys that encrypt login cookies and form tokens in MongoDB
    // (the "DataProtectionKeys" collection) instead of on the server's disk,
    // so users stay logged in after the app is redeployed or restarted.
    public sealed class MongoXmlRepository : IXmlRepository
    {
        private readonly IMongoCollection<DataProtectionKeyDocument> _keys;

        public MongoXmlRepository(IMongoDatabase database)
        {
            _keys = database.GetCollection<DataProtectionKeyDocument>("DataProtectionKeys");
        }

        public IReadOnlyCollection<XElement> GetAllElements() =>
            _keys.Find(FilterDefinition<DataProtectionKeyDocument>.Empty)
                 .ToList()
                 .Select(k => XElement.Parse(k.Xml))
                 .ToList();

        public void StoreElement(XElement element, string friendlyName) =>
            _keys.InsertOne(new DataProtectionKeyDocument
            {
                FriendlyName = friendlyName,
                Xml = element.ToString(SaveOptions.DisableFormatting),
            });
    }
}
