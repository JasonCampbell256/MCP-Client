using ModelContextProtocol.Client;

using MCP_Client;

// Enter the path to your MCP server here
var serverPath = "";

Console.WriteLine("----MCP Client----");
Console.WriteLine($"MCP Server at {serverPath}...");
Console.WriteLine();

var options = new StdioClientTransportOptions { Command = serverPath };
var transport = new StdioClientTransport(options);
var client = await McpClientFactory.CreateAsync(transport);

// Initialize Chat class which will start listening to console input
var chat = new Chat(client);

// Keep the program running
await Task.Delay(-1);