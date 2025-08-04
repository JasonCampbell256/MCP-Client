using OpenAI.Chat;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using System.Text.Json;

namespace MCP_Client
{
    public class Chat
    {
        private const string OPENAI_API_KEY = "";
        private const string LLM_MODEL = "";

        ChatClient _openAiChatClient;
        IMcpClient _mcpClient;
        List<OpenAI.Chat.ChatMessage> _chatMessages = new List<OpenAI.Chat.ChatMessage>();
        List<McpClientTool> _mcpTools = new List<McpClientTool>();
        List<ChatTool> _openAiTools = new List<ChatTool>();

        public Chat(IMcpClient mcpClient)
        {
            _openAiChatClient = new(model: LLM_MODEL, apiKey: OPENAI_API_KEY);
            _mcpClient = mcpClient;

            // Initialize MCP tools
            _ = Task.Run(InitializeMcpToolsAsync);

            // Start listening to console input
            _ = Task.Run(StartConversationLoopAsync);
        }

        private async Task InitializeMcpToolsAsync()
        {
            try
            {
                _mcpTools = (List<McpClientTool>)await _mcpClient.ListToolsAsync();
                _openAiTools = ConvertMcpToolsToOpenAiTools(_mcpTools);
                
                Console.WriteLine($"Loaded {_mcpTools.Count} MCP tools for LLM integration.");
                
                // Add system message describing available tools
                if (_mcpTools.Any())
                {
                    var toolDescriptions = string.Join("\n", _mcpTools.Select(t => $"- {t.Name}: {t.Description}"));
                    AddSystemMessage($"You have access to the following tools:\n{toolDescriptions}\n\nUse these tools when appropriate to help answer user questions.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading MCP tools: {ex.Message}");
            }
        }

        private List<ChatTool> ConvertMcpToolsToOpenAiTools(List<McpClientTool> mcpTools)
        {
            var openAiTools = new List<ChatTool>();

            foreach (var mcpTool in mcpTools)
            {
                try
                {
                    // Create a simple function parameter schema
                    var functionParameters = new Dictionary<string, object>
                    {
                        ["type"] = "object",
                        ["properties"] = new Dictionary<string, object>(),
                        ["required"] = new List<string>()
                    };


                    // Simple schema - just use empty properties for now
                    var chatTool = ChatTool.CreateFunctionTool(
                        functionName: mcpTool.Name,
                        functionDescription: mcpTool.Description,
                        functionParameters: BinaryData.FromObjectAsJson(mcpTool.JsonSchema)
                    );

                    openAiTools.Add(chatTool);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error converting tool {mcpTool.Name}: {ex.Message}");
                }
            }

            return openAiTools;
        }

        private async Task StartConversationLoopAsync()
        {
            // Wait a bit for tools to initialize
            await Task.Delay(1000);
            
            Console.WriteLine("Chat started! Type your messages below. Type 'exit' or 'quit' to end the conversation.");
            Console.WriteLine("----------------------------------------");

            while (true)
            {
                Console.Write("You: ");
                string userInput = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(userInput))
                    continue;

                if (userInput.ToLowerInvariant() is "exit" or "quit")
                {
                    Console.WriteLine("Chat ended. Goodbye!");
                    break;
                }

                await ProcessUserMessageAsync(userInput);
            }
        }

        private async Task ProcessUserMessageAsync(string userMessage)
        {
            try
            {
                // Add user message to conversation history
                ChatMessageContentPart chatMessageContentPart = ChatMessageContentPart.CreateTextPart(userMessage);
                ChatMessageContentPart.CreateTextPart(userMessage);
                OpenAI.Chat.ChatMessage message = new UserChatMessage(chatMessageContentPart);
                _chatMessages.Add(message);

                // Create chat completion options with tools
                var options = new ChatCompletionOptions();
                foreach (var tool in _openAiTools)
                {
                    options.Tools.Add(tool);
                }

                // Send all messages to OpenAI with tools enabled
                var chatCompletion = await _openAiChatClient.CompleteChatAsync(_chatMessages, options);
                var response = chatCompletion.Value;


                // Add assistant response to conversation history
                //var assistantMessage = ChatMessage.CreateAssistantMessage(response.Content);
                var assistantMessage = new AssistantChatMessage(response);
                _chatMessages.Add(assistantMessage);

                // Handle tool calls if any
                if (response.ToolCalls.Count > 0)
                {
                    await HandleToolCallsAsync(response.ToolCalls);
                }
                else
                {
                    // Display regular response
                    Console.WriteLine($"Assistant: {response.Content[0].Text}");
                    Console.WriteLine();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing message: {ex.Message}");
                Console.WriteLine();
            }
        }

        private async Task HandleToolCallsAsync(IReadOnlyList<ChatToolCall> toolCalls)
        {
            var toolMessages = new List<ChatMessage>();

            foreach (var toolCall in toolCalls)
            {
                try
                {
                    Console.WriteLine($"Calling tool: {toolCall.FunctionName}");
                    
                    // Parse function arguments
                    var arguments = JsonSerializer.Deserialize<Dictionary<string, object>>(toolCall.FunctionArguments);
                    
                    // Call the MCP tool
                    var result = await _mcpClient.CallToolAsync(toolCall.FunctionName, arguments);
                    
                    // Convert result to string
                    var resultText = "";
                    foreach (var contentItem in result.Content)
                    {
                        if (contentItem is TextContentBlock textBlock)
                        {
                            resultText += textBlock.Text + "\n";
                        }
                        else
                        {
                            resultText += contentItem.ToString() + "\n";
                        }
                    }
                    resultText = resultText.TrimEnd('\n');

                    // Add tool result to conversation
                    var toolMessage = ChatMessage.CreateToolMessage(toolCall.Id, resultText);
                    toolMessages.Add(toolMessage);
                    _chatMessages.Add(toolMessage);

                    Console.WriteLine($"Tool result: {resultText}");
                }
                catch (Exception ex)
                {
                    var errorMessage = $"Error calling tool {toolCall.FunctionName}: {ex.Message}";
                    Console.WriteLine(errorMessage);
                    
                    var toolMessage = ChatMessage.CreateToolMessage(toolCall.Id, errorMessage);
                    toolMessages.Add(toolMessage);
                    _chatMessages.Add(toolMessage);
                }
            }

            // Get final response from LLM after tool calls
            if (toolMessages.Any())
            {
                var finalCompletion = await _openAiChatClient.CompleteChatAsync(_chatMessages);
                var finalResponse = finalCompletion.Value.Content[0].Text;

                var finalMessage = ChatMessage.CreateAssistantMessage(finalResponse);
                _chatMessages.Add(finalMessage);

                Console.WriteLine($"Assistant: {finalResponse}");
                Console.WriteLine();
            }
        }

        public void AddSystemMessage(string systemMessage)
        {
            var systemChatMessage = ChatMessage.CreateSystemMessage(systemMessage);
            _chatMessages.Insert(0, systemChatMessage);
        }

        public IReadOnlyList<ChatMessage> GetConversationHistory()
        {
            return _chatMessages.AsReadOnly();
        }

        public void ClearConversation()
        {
            _chatMessages.Clear();
        }
    }
}
