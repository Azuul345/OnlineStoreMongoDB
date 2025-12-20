using System.Text;

namespace OnlineStore
{
    internal class Program
    {
        static async Task Main(string[] args)
        {




            //Necessary to Showcase EURO SYMBOL
            Console.OutputEncoding = Encoding.UTF8;

            //string path = "customer.txt";
            //List<Customer> allCustomers = StoreMechanics.LoadCustomerFromTextFile(path);

            //string path = Path.Combine(AppContext.BaseDirectory, "customer.txt");
            //List<Customer> allCustomers = StoreMechanics.LoadCustomerFromTextFile(path);
            //if (allCustomers == null)
            //{
            //    allCustomers = new List<Customer>(); // legacy safety
            //}

            var mongo = new MongoCRUD("StoreDb");  // database name in Atlas

            List<Customer> allCustomers = await mongo.GetAllCustomersAsync();
            if (allCustomers == null)
            {
                allCustomers = new List<Customer>();
            }

            List<ProductDocument> productDocs = await mongo.GetAllProductsAsync();
            List<Product> allProducts;

            if (productDocs == null || productDocs.Count == 0)
            {
                // First run: use  existing in-memory inventory and seed Mongo
                allProducts = StoreMechanics.CreateDefaultInventory();

                foreach (var prod in allProducts)
                {
                    var doc = new ProductDocument
                    {
                        ProductID = prod.ProductID,
                        Name = prod.Name,
                        Price = prod.Price,
                        Type = prod.Type
                    };

                    if (prod is FruitAndVegetable fv)
                        doc.Country = fv.Country;
                    if (prod is Drink d)
                        doc.Size = d.Size;
                    if (prod is Meal m)
                        doc.MealType = m.MealType;

                    await mongo.AddProductAsync(doc);
                }
            }
            else
            {
                // Build in-memory Product objects from stored documents
                allProducts = productDocs
                    .Select(d =>
                    {
                        // Recreate the correct subclass based on Type
                        return d.Type switch
                        {
                            "Fruit" => (Product)new FruitAndVegetable(d.Name, d.Price, d.Type, "Unknown"),
                            "Drink" => new Drink(d.Name, d.Price, d.Type, "Unknown"),
                            "Food" => new Meal(d.Name, d.Price, d.Type, "Unknown"),
                            _ => new Meal(d.Name, d.Price, d.Type, "Unknown")
                        };
                    })
                    .ToList();
            }

            foreach (var cust in allCustomers)
            {
                cust.Cart ??= new List<Product>();
                cust.SyncIdsToCart(allProducts);
            }






            bool programRunning = true;

            while (programRunning)
            {

                bool logginIn = true;
                Customer c = new Customer();
                while (logginIn)
                {
                    Console.Clear();
                    Console.WriteLine("Welcome, what would you like to do?");
                    Console.WriteLine("(1): Login");
                    Console.WriteLine("(2): Register");
                    Console.WriteLine("(3): Exit program");

                    int choice = StoreMechanics.ValueCheckInt("Enter Number: ");
                    if (choice == 1)
                    {
                        c = Customer.LogIn(allCustomers);
                        if (c != null)
                        {
                            logginIn = false;
                        }
                    }
                    else if (choice == 2)
                    {
                        c = Customer.RegisterCustumer(allCustomers);
                        logginIn = false;

                        // Save new customer to MongoDB
                        c.Cart ??= new List<Product>();
                        c.SyncCartToIds();
                        await mongo.AddCustomerAsync(c);

                    }
                    else
                    {
                        Console.WriteLine("Try again");
                    }
                }

                bool inStore = true;
                bool paid = false;
                while (inStore)
                {
                    Console.Clear();

                    int storeChoice = StoreMechanics.ValueCheckInt("What would you like to do? " +
                    "\n(1): Shop item " +
                    "\n(2): Show Shopping Cart Item Details " +
                    "\n(3): Check Out " +
                    "\n(4): Empty shopping cart" +
                    "\n(5): Logout" +
                    "\n(6): Showcase customer info" +
                    "\n(7): Change Currency- US, EUR, SEK" +
                    "\n(8)Admin: see all customer info" +
                    "\n(9)Admin: manage products (MongoDB)");

                    switch (storeChoice)
                    {
                        case 1:

                            //StoreMechanics.ShowCaseInventory();
                            StoreMechanics.SelectToCart(c.Cart);

                            break;
                        case 2:

                            StoreMechanics.ShowcaseCart(c.Cart);
                            break;

                        case 3:

                            if (c.MemberType != "Regular")
                            {
                                Member m = Member.ConvertToMember(c, c.Cart);
                                double price = Member.GetFinalPrice(m.Cart, m.MemberType);
                                double finalPrice = CurrencyHandler.PriceInCurrency(StoreMechanics.chosenCurrency, price);
                                paid = StoreMechanics.CheckedOut(price);
                                if (paid)
                                {
                                    c.Cart.Clear();
                                    logginIn = true;
                                    inStore = false;
                                    paid = false;
                                }
                            }
                            else
                            {
                                double finalPrice = StoreMechanics.ShowcaseCart(c.Cart);
                                paid = StoreMechanics.CheckedOut(finalPrice);
                                if (paid)
                                {
                                    c.Cart.Clear();
                                    logginIn = true;
                                    inStore = false;
                                    paid = false;
                                }
                            }
                            //maybe
                            c.SyncCartToIds();
                            await mongo.UpdateCustomerAsync(c.Id, c);
                            break;
                        case 4:
                            StoreMechanics.ResetCart(c.Cart);
                            //maybe
                            c.SyncCartToIds();
                            await mongo.UpdateCustomerAsync(c.Id, c);
                            break;
                        case 5:
                            // Save latest cart + info to MongoDB on logout
                            if (c != null && !string.IsNullOrEmpty(c.Id))
                            {
                                c.SyncCartToIds();
                                await mongo.UpdateCustomerAsync(c.Id, c);
                            }
                            c = null;
                            inStore = false;
                            logginIn = true;
                            break;
                        case 6:
                            Console.WriteLine(c.ToString());

                            break;
                        case 7:
                            StoreMechanics.ChangeCurrency();
                            break;
                        case 8:
                            Customer.ListAllCustumers(allCustomers);
                            break;
                        default:
                            Console.WriteLine("Invalid Choice");
                            break;
                        case 9:
                            bool manageProducts = true;
                            while (manageProducts)
                            {
                                Console.Clear();
                                Console.WriteLine("=== Product Admin (MongoDB) ===");
                                Console.WriteLine("(1) List all products");
                                Console.WriteLine("(2) Search product by ID");
                                Console.WriteLine("(3) Create new product");
                                Console.WriteLine("(4) Update product");
                                Console.WriteLine("(5) Delete product");
                                Console.WriteLine("(6) Back");

                                int adminChoice = StoreMechanics.ValueCheckInt("Enter choice:");
                                switch (adminChoice)
                                {
                                    case 1:
                                        await StoreMechanics.ShowAllProductsAsync(mongo);
                                        break;
                                    case 2:
                                        await StoreMechanics.ShowProductByIdAsync(mongo);
                                        break;
                                    case 3:
                                        await StoreMechanics.CreateNewProductAsync(mongo);
                                        break;
                                    case 4:
                                        await StoreMechanics.UpdateProductAsync(mongo);
                                        break;
                                    case 5:
                                        await StoreMechanics.DeleteProductAsync(mongo);
                                        break;
                                    case 6:
                                        manageProducts = false;
                                        break;
                                    default:
                                        Console.WriteLine("Invalid choice.");
                                        break;
                                }
                                StoreMechanics.PressEnterToContinue();
                            }
                            break;

                    }
                    StoreMechanics.PressEnterToContinue();
                }
            }


            Console.ReadKey();
        }
    }
}
