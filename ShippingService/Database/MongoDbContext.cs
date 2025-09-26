using MongoDB.Driver;

namespace ShippingService.Database;

public class MongoDbContext(IMongoClient mongoClient)
{
	private readonly IMongoDatabase _database = mongoClient.GetDatabase("shipping");

	public IMongoCollection<Shipment> Shipments => _database.GetCollection<Shipment>("shipments");
}
