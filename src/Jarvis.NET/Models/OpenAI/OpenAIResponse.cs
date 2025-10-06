using System.Text.Json.Serialization;

namespace Jarvis.NET.Models.OpenAI;

public class OpenAIResponse
{
    [JsonPropertyName("choices")]
    public List<Choice> Choices { get; set; } = new();
}
