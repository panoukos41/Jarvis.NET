using System.Text.Json.Serialization;

namespace Jarvis.NET.Models.OpenAI;

public class OpenAIRequest
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = "gpt-3.5-turbo";
    [JsonPropertyName("messages")]
    public List<Message> Messages { get; set; } = new();
    [JsonPropertyName("tools")]
    public List<Tool>? Tools { get; set; }
}
