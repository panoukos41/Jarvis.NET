using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jarvis.NET.Functions;

public class BinanceLeadingCoinsFunction : FunctionBase
{
    private readonly HttpClient _httpClient;

    public BinanceLeadingCoinsFunction(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public override string Name => "get_leading_crypto_coins";
    public override string Description => "Gets a list of leading cryptocurrencies based on 24-hour volume from Binance.";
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
        try
        {
            var tickers = await _httpClient.GetFromJsonAsync<List<BinanceTicker>>("https://api.binance.com/api/v3/ticker/24hr");
            if (tickers == null)
            {
                return "Could not fetch tickers from Binance.";
            }

            var leadingCoins = tickers
                .Where(t => t.Symbol.EndsWith("USDT"))
                .OrderByDescending(t => t.QuoteVolume)
                .Take(5)
                .ToList();

            return JsonSerializer.Serialize(leadingCoins);
        }
        catch (HttpRequestException ex)
        {
            return $"Error fetching tickers from Binance: {ex.Message}";
        }
    }

    internal class BinanceTicker
    {
        [JsonPropertyName("symbol")]
        public string Symbol { get; set; } = string.Empty;
        [JsonPropertyName("priceChangePercent")]
        public string PriceChangePercent { get; set; } = string.Empty;
        [JsonPropertyName("quoteVolume")]
        public decimal QuoteVolume { get; set; }
    }
}
