using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jarvis.NET.Functions;

public class BinancePriceFunction : FunctionBase
{
    private readonly HttpClient _httpClient;

    public BinancePriceFunction(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public override string Name => "get_crypto_price";
    public override string Description => "Gets the latest price for a given cryptocurrency symbol from Binance.";
    public override object? GetParameters()
    {
        return new
        {
            type = "object",
            properties = new
            {
                symbol = new
                {
                    type = "string",
                    description = "The cryptocurrency symbol, e.g., BTCUSDT."
                }
            },
            required = new[] { "symbol" }
        };
    }

    public override async Task<string> ExecuteAsync(string arguments)
    {
        var args = JsonSerializer.Deserialize<Arguments>(arguments);
        if (string.IsNullOrWhiteSpace(args?.Symbol))
        {
            return "Symbol is required.";
        }

        try
        {
            var price = await _httpClient.GetFromJsonAsync<BinancePrice>($"https://api.binance.com/api/v3/ticker/price?symbol={args.Symbol.ToUpper()}");
            return JsonSerializer.Serialize(price);
        }
        catch (HttpRequestException ex)
        {
            return $"Error fetching price from Binance: {ex.Message}";
        }
    }

    internal class Arguments
    {
        [JsonPropertyName("symbol")]
        public string Symbol { get; set; } = string.Empty;
    }

    internal class BinancePrice
    {
        [JsonPropertyName("symbol")]
        public string Symbol { get; set; } = string.Empty;
        [JsonPropertyName("price")]
        public string Price { get; set; } = string.Empty;
    }
}
