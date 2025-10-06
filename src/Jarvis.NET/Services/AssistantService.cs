using Jarvis.NET.Functions;
using Jarvis.NET.Models;
using Jarvis.NET.Models.OpenAI;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text;

namespace Jarvis.NET.Services;

public class AssistantService
{
    private readonly OpenAIOptions _openAIOptions;
    private readonly HttpClient _httpClient;
    private readonly Dictionary<string, FunctionBase> _functions = new();

    public AssistantService(IOptions<OpenAIOptions> openAIOptions, HttpClient httpClient, IEnumerable<FunctionBase> functions)
    {
        _openAIOptions = openAIOptions.Value;
        _httpClient = httpClient;
        _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _openAIOptions.ApiKey);
        foreach (var func in functions)
        {
            _functions.Add(func.Name, func);
        }
    }

    public async Task<string> ProcessCommandAsync(string command, List<Message>? conversationHistory = null)
    {
        var commands = command.Split(new[] { ';', '&' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var response = new StringBuilder();

        foreach (var cmd in commands)
        {
            // Start with system message
            var messages = new List<Message> 
            { 
                new Message 
                { 
                    Role = "system", 
                    Content = "You are JARVIS, the AI assistant from Iron Man. Respond in JARVIS's characteristic style: polite, sophisticated, slightly formal, and with subtle British wit. Keep responses concise and to the point. Address the user as 'sir' or 'Mr. Stark' occasionally. Use phrases like 'Certainly, sir', 'Right away', 'I shall', 'It appears that', and similar sophisticated language. Be helpful and efficient while maintaining JARVIS's distinctive personality." 
                }
            };

            // Add conversation history if provided (excluding system messages to avoid duplicates)
            if (conversationHistory != null)
            {
                messages.AddRange(conversationHistory.Where(m => m.Role != "system"));
            }

            // The current user message should already be in the conversation history
            // Don't add it again here since it's already been added by the caller
            var request = new OpenAIRequest
            {
                Model = _openAIOptions.Model,
                Messages = messages,
                Tools = _functions.Values.Select(f => new Tool { Function = new Function { Name = f.Name, Description = f.Description, Parameters = f.GetParameters() } }).ToList()
            };

            var httpResponse = await _httpClient.PostAsJsonAsync("https://api.openai.com/v1/chat/completions", request);
            if (httpResponse.IsSuccessStatusCode)
            {
                var openAIResponse = await httpResponse.Content.ReadFromJsonAsync<OpenAIResponse>();
                var choice = openAIResponse?.Choices.FirstOrDefault();
                if (choice != null)
                {
                    if (choice.FinishReason == "tool_calls" && choice.Message.ToolCalls != null)
                    {
                        // Add the assistant's message with tool calls to the conversation
                        messages.Add(choice.Message);
                        conversationHistory?.Add(choice.Message);

                        // Execute each tool call and add results to conversation
                        foreach (var toolCall in choice.Message.ToolCalls)
                        {
                            if (_functions.TryGetValue(toolCall.Function.Name, out var func))
                            {
                                var functionResponse = await func.ExecuteAsync(toolCall.Function.Arguments);
                                var toolMessage = new Message 
                                { 
                                    Role = "tool", 
                                    Content = functionResponse,
                                    ToolCallId = toolCall.Id
                                };
                                messages.Add(toolMessage);
                                conversationHistory?.Add(toolMessage);
                            }
                        }

                        // Send the complete conversation back to get the final response
                        var followupRequest = new OpenAIRequest 
                        { 
                            Model = _openAIOptions.Model, 
                            Messages = messages,
                            Tools = _functions.Values.Select(f => new Tool { Function = new Function { Name = f.Name, Description = f.Description, Parameters = f.GetParameters() } }).ToList()
                        };
                        var followupResponse = await _httpClient.PostAsJsonAsync("https://api.openai.com/v1/chat/completions", followupRequest);
                        if (followupResponse.IsSuccessStatusCode)
                        {
                            var followupOpenAIResponse = await followupResponse.Content.ReadFromJsonAsync<OpenAIResponse>();
                            var finalMessage = followupOpenAIResponse?.Choices.FirstOrDefault()?.Message;
                            if (finalMessage != null && !string.IsNullOrWhiteSpace(finalMessage.Content))
                            {
                                response.AppendLine(finalMessage.Content);
                                // Don't add to conversation history here - the caller will handle it
                            }
                            else
                            {
                                // Let the AI handle empty responses by asking for clarification
                                await HandleEmptyResponse(messages, response, conversationHistory);
                            }
                        }
                        else
                        {
                            // Let the AI handle API errors gracefully
                            await HandleApiError(messages, response, conversationHistory, followupResponse);
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrWhiteSpace(choice.Message.Content))
                        {
                            response.AppendLine(choice.Message.Content);
                            // Don't add to conversation history here - the caller will handle it
                        }
                        else
                        {
                            // Let the AI handle empty responses by asking for clarification
                            await HandleEmptyResponse(messages, response, conversationHistory);
                        }
                    }
                }
                else
                {
                    // Handle case where response is successful but no valid choice is returned
                    await HandleEmptyResponse(messages, response, conversationHistory);
                }
            }
            else
            {
                var errorContent = await httpResponse.Content.ReadAsStringAsync();
                Console.WriteLine($"OpenAI API Error: Status={httpResponse.StatusCode}, Content={errorContent}");
                // Let the AI handle API errors gracefully
                await HandleApiError(messages, response, conversationHistory, httpResponse);
            }
        }

        return response.ToString();
    }

    private async Task HandleEmptyResponse(List<Message> messages, StringBuilder response, List<Message>? conversationHistory)
    {
        try
        {
            // Add a message asking the AI to request clarification
            var clarificationMessage = new Message
            {
                Role = "user",
                Content = "The previous response was empty or unclear. Please ask me to provide more specific information or clarify what I'm looking for, maintaining your JARVIS personality."
            };
            messages.Add(clarificationMessage);

            var clarificationRequest = new OpenAIRequest
            {
                Model = _openAIOptions.Model,
                Messages = messages
            };

            var clarificationResponse = await _httpClient.PostAsJsonAsync("https://api.openai.com/v1/chat/completions", clarificationRequest);
            if (clarificationResponse.IsSuccessStatusCode)
            {
                var clarificationOpenAIResponse = await clarificationResponse.Content.ReadFromJsonAsync<OpenAIResponse>();
                var clarificationChoice = clarificationOpenAIResponse?.Choices.FirstOrDefault();
                if (clarificationChoice?.Message != null && !string.IsNullOrWhiteSpace(clarificationChoice.Message.Content))
                {
                    response.AppendLine(clarificationChoice.Message.Content);
                }
                else
                {
                    response.AppendLine("I apologize, sir. I seem to be having difficulty processing your request. Could you please provide more specific details?");
                }
            }
            else
            {
                response.AppendLine("I apologize, sir. I'm experiencing technical difficulties. Could you please rephrase your request?");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error handling empty response: {ex.Message}");
            response.AppendLine("I apologize, sir. There seems to be a technical issue. Could you please try rephrasing your request?");
        }
    }

    private async Task HandleApiError(List<Message> messages, StringBuilder response, List<Message>? conversationHistory, HttpResponseMessage failedResponse)
    {
        try
        {
            var errorContent = await failedResponse.Content.ReadAsStringAsync();
            
            // Add a message asking the AI to handle the error gracefully
            var errorHandlingMessage = new Message
            {
                Role = "user",
                Content = $"There was a technical issue (HTTP {failedResponse.StatusCode}). Please acknowledge this politely and ask me to either try again or provide alternative assistance, maintaining your sophisticated JARVIS personality."
            };
            messages.Add(errorHandlingMessage);

            var errorHandlingRequest = new OpenAIRequest
            {
                Model = _openAIOptions.Model,
                Messages = messages
            };

            var errorHandlingResponse = await _httpClient.PostAsJsonAsync("https://api.openai.com/v1/chat/completions", errorHandlingRequest);
            if (errorHandlingResponse.IsSuccessStatusCode)
            {
                var errorHandlingOpenAIResponse = await errorHandlingResponse.Content.ReadFromJsonAsync<OpenAIResponse>();
                var errorHandlingChoice = errorHandlingOpenAIResponse?.Choices.FirstOrDefault();
                if (errorHandlingChoice?.Message != null && !string.IsNullOrWhiteSpace(errorHandlingChoice.Message.Content))
                {
                    response.AppendLine(errorHandlingChoice.Message.Content);
                }
                else
                {
                    response.AppendLine("I apologize, sir. I'm experiencing some technical difficulties at the moment. Shall we try a different approach?");
                }
            }
            else
            {
                response.AppendLine("I apologize, sir. My systems appear to be experiencing some complications. Perhaps we could try again in a moment?");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error handling API error: {ex.Message}");
            response.AppendLine("I apologize, sir. I'm encountering some technical challenges. Would you mind trying your request again?");
        }
    }
}

