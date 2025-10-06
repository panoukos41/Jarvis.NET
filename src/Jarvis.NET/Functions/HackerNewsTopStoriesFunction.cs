using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jarvis.NET.Functions;

public class HackerNewsTopStoriesFunction : FunctionBase
{
    private readonly HttpClient _httpClient;

    public HackerNewsTopStoriesFunction(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public override string Name => "get_hacker_news";
    public override string Description => "Gets the top stories from Hacker News.";
    public override object? GetParameters()
    {
        return new
        {
            type = "object",
            properties = new { }
        };
    }

    public override async Task<string> ExecuteAsync(string arguments)
    {
        var topStoriesIds = await _httpClient.GetFromJsonAsync<int[]>("https://hacker-news.firebaseio.com/v0/topstories.json");
        if (topStoriesIds == null)
        {
            return "Could not fetch top stories from Hacker News.";
        }

        var stories = new List<HackerNewsStory>();
        foreach (var storyId in topStoriesIds.Take(5))
        {
            var story = await _httpClient.GetFromJsonAsync<HackerNewsStory>($"https://hacker-news.firebaseio.com/v0/item/{storyId}.json");
            if (story != null)
            {
                stories.Add(story);
            }
        }

        return JsonSerializer.Serialize(stories);
    }

    internal class HackerNewsStory
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;
    }
}
