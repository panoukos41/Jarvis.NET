using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jarvis.NET.Functions;

public class WeatherFunction : FunctionBase
{
    private readonly HttpClient _httpClient;

    public WeatherFunction(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public override string Name => "get_weather";
    public override string Description => "Gets the current weather information for a specified location.";
    
    public override object? GetParameters()
    {
        return new
        {
            type = "object",
            properties = new
            {
                location = new
                {
                    type = "string",
                    description = "The location to get weather for, e.g., 'Athens, Greece' or 'London, UK'."
                }
            },
            required = new[] { "location" }
        };
    }

    public override async Task<string> ExecuteAsync(string arguments)
    {
        var args = JsonSerializer.Deserialize<Arguments>(arguments);
        if (string.IsNullOrWhiteSpace(args?.Location))
        {
            return "Location is required.";
        }

        try
        {
            // First, get coordinates from location name using Open-Meteo's geocoding API
            var geocodingUrl = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(args.Location)}&count=1&language=en&format=json";
            var geocodingResponse = await _httpClient.GetFromJsonAsync<GeocodingResponse>(geocodingUrl);
            
            if (geocodingResponse?.Results == null || geocodingResponse.Results.Length == 0)
            {
                return $"Location '{args.Location}' not found.";
            }

            var location = geocodingResponse.Results[0];
            
            // Get weather data using coordinates from Open-Meteo
            var weatherUrl = $"https://api.open-meteo.com/v1/forecast?latitude={location.Latitude}&longitude={location.Longitude}&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m,wind_direction_10m,pressure_msl&timezone=auto";
            var weather = await _httpClient.GetFromJsonAsync<WeatherResponse>(weatherUrl);
            
            if (weather?.Current == null)
            {
                return "Unable to fetch weather data.";
            }

            var weatherDescription = GetWeatherDescription(weather.Current.WeatherCode);
            
            var result = new
            {
                Location = $"{location.Name}, {location.Country}",
                Temperature = $"{weather.Current.Temperature2m:F1}°C",
                FeelsLike = $"{weather.Current.ApparentTemperature:F1}°C",
                Description = weatherDescription,
                Humidity = $"{weather.Current.RelativeHumidity2m}%",
                Pressure = $"{weather.Current.PressureMsl:F0} hPa",
                WindSpeed = $"{weather.Current.WindSpeed10m:F1} km/h",
                WindDirection = $"{weather.Current.WindDirection10m:F0}°",
                Timezone = weather.Timezone
            };

            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (HttpRequestException ex)
        {
            return $"Error fetching weather data: {ex.Message}";
        }
        catch (Exception ex)
        {
            return $"Unexpected error: {ex.Message}";
        }
    }

    private static string GetWeatherDescription(int weatherCode)
    {
        return weatherCode switch
        {
            0 => "Clear sky",
            1 => "Mainly clear",
            2 => "Partly cloudy",
            3 => "Overcast",
            45 => "Fog",
            48 => "Depositing rime fog",
            51 => "Light drizzle",
            53 => "Moderate drizzle",
            55 => "Dense drizzle",
            61 => "Slight rain",
            63 => "Moderate rain",
            65 => "Heavy rain",
            71 => "Slight snow fall",
            73 => "Moderate snow fall",
            75 => "Heavy snow fall",
            80 => "Slight rain showers",
            81 => "Moderate rain showers",
            82 => "Violent rain showers",
            95 => "Thunderstorm",
            96 => "Thunderstorm with slight hail",
            99 => "Thunderstorm with heavy hail",
            _ => "Unknown weather condition"
        };
    }

    private class Arguments
    {
        [JsonPropertyName("location")]
        public string? Location { get; set; }
    }

    private class GeocodingResponse
    {
        [JsonPropertyName("results")]
        public GeocodingResult[]? Results { get; set; }
    }

    private class GeocodingResult
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("latitude")]
        public double Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; set; }

        [JsonPropertyName("country")]
        public string Country { get; set; } = string.Empty;

        [JsonPropertyName("admin1")]
        public string? Admin1 { get; set; }
    }

    private class WeatherResponse
    {
        [JsonPropertyName("current")]
        public CurrentWeather? Current { get; set; }

        [JsonPropertyName("timezone")]
        public string Timezone { get; set; } = string.Empty;
    }

    private class CurrentWeather
    {
        [JsonPropertyName("temperature_2m")]
        public double Temperature2m { get; set; }

        [JsonPropertyName("relative_humidity_2m")]
        public int RelativeHumidity2m { get; set; }

        [JsonPropertyName("apparent_temperature")]
        public double ApparentTemperature { get; set; }

        [JsonPropertyName("weather_code")]
        public int WeatherCode { get; set; }

        [JsonPropertyName("wind_speed_10m")]
        public double WindSpeed10m { get; set; }

        [JsonPropertyName("wind_direction_10m")]
        public double WindDirection10m { get; set; }

        [JsonPropertyName("pressure_msl")]
        public double PressureMsl { get; set; }
    }
}