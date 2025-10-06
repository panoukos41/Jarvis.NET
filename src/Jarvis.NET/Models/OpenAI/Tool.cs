using System.Text.Json.Serialization;

namespace Jarvis.NET.Models.OpenAI;

public class Tool
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "function";

    [JsonPropertyName("function")]
    public Function Function { get; set; } = new();
}

public class Function
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("parameters")]
    public object? Parameters { get; set; } = new { type = "object", properties = new { } };
}
