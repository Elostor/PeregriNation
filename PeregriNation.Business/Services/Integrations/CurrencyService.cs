using Microsoft.Extensions.Logging;

namespace PeregriNation.Business;

public interface ICurrencyService
{
    Task<decimal?> ConvertAsync(string fromCurrency, string toCurrency, decimal amount);
    Task<Dictionary<string, decimal>?> GetRatesAsync(string baseCurrency);
}

public class FrankfurterCurrencyService : ICurrencyService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FrankfurterCurrencyService> _logger;
    private const string BaseUrl = "https://api.frankfurter.app/v1";

    public FrankfurterCurrencyService(HttpClient httpClient, ILogger<FrankfurterCurrencyService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<decimal?> ConvertAsync(string fromCurrency, string toCurrency, decimal amount)
    {
        try
        {
            var url = $"{BaseUrl}/latest?base={Uri.EscapeDataString(fromCurrency)}&symbols={Uri.EscapeDataString(toCurrency)}";

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await _httpClient.GetAsync(url, cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Frankfurter API returned {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var data = System.Text.Json.JsonDocument.Parse(json);

            if (data.RootElement.TryGetProperty("rates", out var rates))
            {
                if (rates.TryGetProperty(toCurrency, out var rate))
                {
                    return (decimal)rate.GetDouble() * amount;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error converting currency: {ex.Message}");
            return null;
        }
    }

    // Doesn't work.... TODO
    public async Task<Dictionary<string, decimal>?> GetRatesAsync(string baseCurrency)
    {
        try
        {
            var url = $"{BaseUrl}/latest?from={Uri.EscapeDataString(baseCurrency)}";

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await _httpClient.GetAsync(url, cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Frankfurter API returned {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var data = System.Text.Json.JsonDocument.Parse(json);
            var rates = new Dictionary<string, decimal>();

            if (data.RootElement.TryGetProperty("rates", out var ratesObj))
            {
                foreach (var rate in ratesObj.EnumerateObject())
                {
                    rates[rate.Name] = (decimal)rate.Value.GetDouble();
                }
            }

            return rates.Count > 0 ? rates : null;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error fetching exchange rates: {ex.Message}");
            return null;
        }
    }
}
