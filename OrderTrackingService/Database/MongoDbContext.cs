using MongoDB.Driver;

namespace OrderTrackingService.Database;

public class MongoDbContext(IMongoClient mongoClient)
{
	private readonly IMongoDatabase _database = mongoClient.GetDatabase("shipping");

	public IMongoCollection<Tracking> Trackings => _database.GetCollection<Tracking>("trackings");
}
