// This sets up the application builder - like express() in Node.js
// It reads configuration, sets up dependency injection, etc.
var builder = WebApplication.CreateBuilder(args);

// Register a service that helps with API documentation (optional but good practice)
builder.Services.AddEndpointsApiExplorer();

// Build the actual app — like const app = express()
var app = builder.Build();

// Serve static files from wwwroot/ — like express.static('public')
app.UseStaticFiles();

// Redirect root "/" to index.html
app.MapGet("/", () => Results.Redirect("/index.html"));

// In-memory data store — like a simple array in JavaScript
// List<Item> is like Item[] in TypeScript
// new Item { Id = 1, Name = "Item One" } is like { id: 1, name: 'Item One' }
var items = new List<Item>
{
    new Item { Id = 1, Name = "Item One" },
    new Item { Id = 2, Name = "Item Two" }
};

// GET /api/items — returns all items
// () => means this route takes no parameters
// Results.Ok() is like res.json() with status 200
app.MapGet("/api/items", () => Results.Ok(items));

// GET /api/items/{id} — returns one item by id
// (int id) means Express extracts the id from the URL and passes it as an int
// FirstOrDefault is like Array.find() in JavaScript — returns null if not found
// The ? after item is a null check — same concept as optional chaining in JS
app.MapGet("/api/items/{id}", (int id) =>
{
    var item = items.FirstOrDefault(i => i.Id == id);
    return item is not null ? Results.Ok(item) : Results.NotFound(new { message = "Not found" });
});

// POST /api/items — creates a new item
// (Item newItem) means .NET automatically parses the JSON request body into an Item object
// Like req.body in Express (after using express.json() middleware)
// items.Max(i => i.Id) finds the highest existing Id — like Math.max(...items.map(i => i.id))
// Results.Created() returns HTTP 201 with a Location header pointing to the new resource
app.MapPost("/api/items", (Item newItem) =>
{
    newItem.Id = items.Count > 0 ? items.Max(i => i.Id) + 1 : 1;
    items.Add(newItem);
    return Results.Created($"/api/items/{newItem.Id}", newItem);
});

// PUT /api/items/{id} — updates an existing item
// Finds the item, updates the Name, returns the updated item
app.MapPut("/api/items/{id}", (int id, Item updated) =>
{
    var item = items.FirstOrDefault(i => i.Id == id);
    if (item is null) return Results.NotFound(new { message = "Not found" });
    item.Name = updated.Name;
    return Results.Ok(item);
});

// DELETE /api/items/{id} — removes an item
// Results.NoContent() returns HTTP 204 — success but no body (standard for DELETE)
app.MapDelete("/api/items/{id}", (int id) =>
{
    var item = items.FirstOrDefault(i => i.Id == id);
    if (item is null) return Results.NotFound(new { message = "Not found" });
    items.Remove(item);
    return Results.NoContent();
});

// Health check endpoint — good practice for any API
// Lets monitoring tools verify the service is running
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

// Start the application — like app.listen(3000) in Express
app.Run();

// This defines the Item data model
// "record" is a modern C# type — like a TypeScript interface but also a class
// { get; set; } means the property is readable and writable — like a regular object property
record Item
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty; // = string.Empty means default is "" not null
}