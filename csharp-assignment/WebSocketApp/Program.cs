// Import the WebSocket types we need
using System.Net.WebSockets;
// Import text encoding (to convert between string and bytes)
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Serve wwwroot/index.html when visiting http://localhost:5001/
app.UseDefaultFiles();
app.UseStaticFiles();

// Enable WebSocket support in the middleware pipeline
// Without this line, WebSocket upgrade requests would be ignored
// This is like requiring the 'ws' package in Node.js
app.UseWebSockets();

// A list to track all currently connected clients
// When a client connects, we add their WebSocket to this list
// When they disconnect, we remove it
// This is what enables broadcasting — we loop through this list to send to everyone
var clients = new List<WebSocket>();

// Map the /ws endpoint to handle WebSocket connections
// This is like app.get('/ws', ...) but for WebSocket protocol
app.Map("/ws", async context =>
{
    // Check if this is actually a WebSocket upgrade request
    // A normal browser fetch() would not be a WebSocket request
    // WebSocket connections start as HTTP then "upgrade" to WebSocket protocol
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsync("WebSocket requests only");
        return;
    }

    // Accept the WebSocket connection — completes the "upgrade" handshake
    // Now we have a persistent two-way connection with this client
    var ws = await context.WebSockets.AcceptWebSocketAsync();

    // Add this client to our list so we can broadcast to them later
    clients.Add(ws);
    Console.WriteLine($"Client connected. Total: {clients.Count}");

    // Hand off to our handler function — this keeps the connection alive
    // This line WAITS here until the client disconnects
    await HandleWebSocket(ws, clients);

    // Client has disconnected — remove from list
    clients.Remove(ws);
    Console.WriteLine($"Client disconnected. Total: {clients.Count}");
});

// Simple health check so we can verify the server is running
app.MapGet("/health", () => Results.Ok(new { status = "healthy", wsEndpoint = "ws://localhost:5001/ws" }));

// Start on port 5001
app.Run("http://0.0.0.0:5001");

// This function handles the full lifecycle of one connected client
// It runs in a loop — constantly waiting for the next message
static async Task HandleWebSocket(WebSocket ws, List<WebSocket> allClients)
{
    // Buffer = temporary memory to hold incoming message bytes
    // 1024 * 4 = 4096 bytes = 4KB — enough for most chat messages
    var buffer = new byte[1024 * 4];

    // Keep looping as long as this client is connected
    while (ws.State == WebSocketState.Open)
    {
        // Wait for the next message from this client
        // This is like socket.on('message', ...) in Node.js ws package
        // It BLOCKS here until a message arrives — does not waste CPU
        var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

        // If client sent a "close" frame — they want to disconnect gracefully
        if (result.MessageType == WebSocketMessageType.Close)
        {
            // Send a close acknowledgment back and end the loop
            await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by client", CancellationToken.None);
            break;
        }

        // Convert the raw bytes into a readable string
        // result.Count tells us how many bytes were actually received (not the full buffer size)
        var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
        Console.WriteLine($"Received: {message}");

        // Build the response message as bytes
        var response = Encoding.UTF8.GetBytes($"[Server] Echo: {message} | Clients online: {allClients.Count}");

        // Broadcast to ALL connected clients
        // .Where(c => c.State == WebSocketState.Open) filters out any already-disconnected clients
        foreach (var client in allClients.Where(c => c.State == WebSocketState.Open))
        {
            await client.SendAsync(
                new ArraySegment<byte>(response), // the message data
                WebSocketMessageType.Text,         // we're sending text, not binary data
                true,                              // endOfMessage = true, this is a complete message
                CancellationToken.None             // no cancellation token needed
            );
        }
    }
}