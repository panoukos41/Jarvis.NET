using System.Text.Json.Serialization;

namespace Jarvis.NET.Models.OpenAI;

public class Choice
{
    [JsonPropertyName("message")]
    public Message Message { get; set; } = new();
    [JsonPropertyName("finish_reason")]
    public string FinishReason { get; set; } = string.Empty;
}
