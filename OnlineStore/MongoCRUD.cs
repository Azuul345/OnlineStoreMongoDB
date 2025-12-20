using MongoDB.Driver;
using MongoDB.Driver.Linq;

namespace OnlineStore
{
    internal class MongoCRUD
    {
        private readonly IMongoDatabase db;

        public MongoCRUD(string database)
        {
            // Your Atlas connection string:
            var connectionString =
                "";

            var client = new MongoClient(connectionString);   // now connects to Atlas[web:77]
            db = client.GetDatabase(database);                // e.g. "StoreDb"[web:72]
        }

        private IMongoCollection<ProductDocument> ProductsCollection =>
    db.GetCollection<ProductDocument>("Products");

        public async Task<ProductDocument> AddProductAsync(ProductDocument product)
        {
            await ProductsCollection.InsertOneAsync(product);
            return product;
        }

        public async Task<List<ProductDocument>> GetAllProductsAsync()
        {
            return await ProductsCollection.AsQueryable().ToListAsync();
        }

        public async Task<ProductDocument> UpdateProductAsync(int productId, ProductDocument updated)
        {
            var result = await ProductsCollection
                .ReplaceOneAsync(p => p.ProductID == productId, updated);

            return result.MatchedCount == 0 ? null : updated;
        }

        public async Task<string> RemoveProductAsync(int productId)
        {
            await ProductsCollection.DeleteOneAsync(p => p.ProductID == productId);
            return "Product was deleted";
        }


        // ---------- CUSTOMERS COLLECTION ----------

        private IMongoCollection<Customer> CustomersCollection =>
            db.GetCollection<Customer>("Customers");

        // CREATE
        public async Task<Customer> AddCustomerAsync(Customer customer)
        {
            await CustomersCollection.InsertOneAsync(customer);
            return customer;
        }

        // READ all
        public async Task<List<Customer>> GetAllCustomersAsync()
        {
            return await CustomersCollection.AsQueryable().ToListAsync();
        }

        // READ by name (for login)
        public async Task<Customer> GetCustomerByNameAsync(string name)
        {
            return await CustomersCollection
                .Find(c => c.Name == name)
                .FirstOrDefaultAsync();
        }

        // UPDATE
        public async Task<Customer> UpdateCustomerAsync(string id, Customer updated)
        {
            updated.Id = id;
            var result = await CustomersCollection
                .ReplaceOneAsync(c => c.Id == id, updated);

            return result.MatchedCount == 0 ? null : updated;
        }

        // DELETE
        public async Task<string> RemoveCustomerAsync(string id)
        {
            await CustomersCollection.DeleteOneAsync(c => c.Id == id);
            return "Customer was deleted";
        }

        public async Task<int> GetNextProductIdAsync()
        {
            var last = await ProductsCollection
                .Find(FilterDefinition<ProductDocument>.Empty)
                .SortByDescending(p => p.ProductID)
                .FirstOrDefaultAsync();

            return last == null ? 1 : last.ProductID + 1;
        }

    }
}
