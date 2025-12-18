using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace OnlineStore
{
    internal class ProductDocument
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        public int ProductID { get; set; }
        public string Name { get; set; }
        public double Price { get; set; }
        public string Type { get; set; }

        // Optional fields for specific product kinds:
        public string Country { get; set; }   // used by FruitAndVegetable
        public string Size { get; set; }      // used by Drink
        public string MealType { get; set; }  // used by Meal
    }
}
