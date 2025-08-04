# MCP Client for OpenAI Integration

A Model Context Protocol (MCP) client that integrates with OpenAI's GPT models, allowing you to connect locally hosted MCP servers with OpenAI's chat completion API for enhanced AI capabilities.

## Overview

This solution provides a bridge between:
- **MCP Servers**: Local servers that expose tools and capabilities via the Model Context Protocol
- **OpenAI API**: GPT models that can utilize these tools through function calling
- **Console Interface**: Interactive chat interface for real-time conversations

## Features

- **MCP Integration**: Connect to local MCP servers via stdio transport
- **OpenAI Integration**: Leverage GPT-4o and other OpenAI models
- **Tool Support**: Automatic conversion of MCP tools to OpenAI function calls
- **Interactive Chat**: Console-based chat interface
- **Real-time Processing**: Asynchronous tool execution and conversation flow

## Prerequisites

- .NET 9.0 SDK
- OpenAI API key
- Local MCP server executable

## Setup

### 1. Clone and Build

```bash
git clone <repository-url>
cd MCP-Client
dotnet restore
dotnet build
```

### 2. Configure Settings

Edit the constants in `Chat.cs`:

```csharp
private const string OPENAI_API_KEY = "your-openai-api-key-here";
private const string LLM_MODEL = "gpt-4o"; // or your preferred model
```

### 3. Set MCP Server Path

Update the server path in `Program.cs`:

```csharp
var serverPath = "C:\\path\\to\\your\\MCP-Server.exe";
```

## Usage

### Running the Client

```bash
dotnet run
```

### Interactive Chat

Once started, you can interact with the AI through the console:

```
Chat started! Type your messages below. Type 'exit' or 'quit' to end the conversation.
----------------------------------------
You: What tools do you have available?
Assistant: I have access to the following tools:
- get_alerts: Retrieves weather alerts for a specified state
- weather_info: Gets current weather information

You: Get weather alerts for Washington state
Assistant: [Tool execution and response]
```

### Commands

- Type your message and press Enter to chat
- Type `exit` or `quit` to end the conversation

## Architecture

### Core Components

1. **Program.cs**: Entry point that sets up MCP client connection
2. **Chat.cs**: Main chat logic with OpenAI integration and tool handling

### Key Classes

- `Chat`: Manages conversation flow and tool integration
- `IMcpClient`: Interface for MCP server communication
- `ChatClient`: OpenAI API client for chat completions

### Tool Integration Flow

1. **Initialize**: Load tools from MCP server
2. **Convert**: Transform MCP tool schemas to OpenAI function definitions
3. **Execute**: Handle tool calls from OpenAI and route to MCP server
4. **Respond**: Return tool results back to OpenAI for final response

## Configuration Options

### OpenAI Settings

```csharp
// In Chat.cs constructor
_openAiChatClient = new(model: LLM_MODEL, apiKey: OPENAI_API_KEY);
```

### MCP Transport Options

```csharp
// In Program.cs
var options = new StdioClientTransportOptions { Command = serverPath };
var transport = new StdioClientTransport(options);
```

## Dependencies

- **ModelContextProtocol** (v0.3.0-preview.3): MCP client library
- **OpenAI** (v2.2.0): OpenAI API client
- **Microsoft.Extensions.Logging** (v9.0.7): Logging framework

## Troubleshooting

### Common Issues

1. **MCP Server Not Found**
   - Verify the server path in `Program.cs` is correct
   - Ensure the MCP server executable exists and is accessible

2. **OpenAI API Errors**
   - Check your API key is valid and has sufficient credits
   - Verify the model name is correct (e.g., "gpt-4o", "gpt-3.5-turbo")

3. **Tool Call Failures**
   - Ensure MCP server is properly implementing tool schemas
   - Check console output for detailed error messages

### Debug Output

The application provides detailed console output including:
- Tool loading status
- Tool call executions
- Error messages with stack traces

## Development

### Adding New Features

1. **Custom Tool Handlers**: Extend the `HandleToolCallsAsync` method
2. **Message Processing**: Modify `ProcessUserMessageAsync` for custom logic
3. **Schema Conversion**: Enhance `ConvertMcpToolsToOpenAiTools` for better tool support

### Testing

```bash
# Build and run
dotnet build
dotnet run

# Test with a simple MCP server
# Ensure your MCP server supports basic tool listing and execution
```

## Security Notes

- **API Keys**: Never commit API keys to version control
- **Local Servers**: Only connect to trusted MCP servers
- **Input Validation**: The client processes user input - validate in production environments


---

**Note**: This is a development tool. For production use, implement proper error handling, logging, and security measures.