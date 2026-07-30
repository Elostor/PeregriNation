using Microsoft.Extensions.Logging;
using System;
using System.Text.Json;
using System.Linq;
using Microsoft.Extensions.Configuration;
using System.Text;
using System.Globalization;

namespace PeregriNation.Business;

public interface ICityNameService
{
    Task<List<string?>?> GetAllStateNamesAsync(string countryAlpha2Code);
    Task<List<string?>?> GetAllCityNamesAsync(string countryAlpha2Code);

}

public class CityNameService : ICityNameService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CityNameService> _logger;
    private const string url = "https://api.countrystatecity.in/v1/countries/";
    private readonly string _apiKey;

    public CityNameService(HttpClient httpClient, ILogger<CityNameService> logger, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _apiKey = configuration["ExternalApis:CountryStateCity:ApiKey"] ?? "";

        _httpClient.DefaultRequestHeaders.Add("X-CSCAPI-KEY", _apiKey);
    }

    public async Task<List<string?>?> GetAllStateNamesAsync(string countryAlpha2Code)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await _httpClient.GetAsync($"{url}{countryAlpha2Code}/states", cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"CityName API GetAllStateNamesAsync returned {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var jsonArray = JsonDocument.Parse(json).RootElement;

            List<string?>? stateNames = jsonArray
                .EnumerateArray()
                .Select(c => TextHelper.ToAscii(c.GetProperty("name").GetString()))
                .ToList();

            return stateNames;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, $"Error fetching provinces for {countryAlpha2Code}");
            return null;
        }
    }

    public async Task<List<string?>?> GetAllStateCodesAsync(string countryAlpha2Code)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await _httpClient.GetAsync($"{url}{countryAlpha2Code}/states", cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"CityName API GetAllStateCodesAsync returned {response.StatusCode}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var jsonArray = JsonDocument.Parse(json).RootElement;

            List<string?>? stateCodes = jsonArray
                .EnumerateArray()
                .Select(c => c.GetProperty("iso2").GetString())
                .ToList();

            return stateCodes;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, $"Error fetching provinces for {countryAlpha2Code}");
            return null;
        }
    }

    public async Task<List<string?>?> GetAllCityNamesAsync(string countryAlpha2Code)
    {
        try
        {
            List<string?>? cityNames = new List<string?>();
            List<string?>? stateCodes = await GetAllStateCodesAsync(countryAlpha2Code);

            if (stateCodes != null)
            {
                foreach (var p in stateCodes)
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(7));
                    var response = await _httpClient.GetAsync($"{url}{countryAlpha2Code}/states/{p}/cities", cts.Token);

                    if (!response.IsSuccessStatusCode)
                    {
                        _logger.LogWarning($"CityName API GetAllCityNamesAsync returned {response.StatusCode}");
                        return null;
                    }

                    var json = await response.Content.ReadAsStringAsync();
                    var jsonArray = JsonDocument.Parse(json).RootElement;

                    foreach (var i in jsonArray.EnumerateArray())
                    {
                        cityNames.Add(i.GetProperty("name").GetString());
                    }
                }
            } 
            else
            {
                _logger.LogWarning($"Province List is empty for {countryAlpha2Code}");
                return null;
            }

            return cityNames;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, $"Error fetching cities for {countryAlpha2Code}");
            return null;
        }
    }
}

public static class TextHelper
{
    private static readonly Dictionary<char, string> CharacterMap = new()
    {
        // Turkish
        {'ı', "i"}, {'İ', "I"},
        {'ğ', "g"}, {'Ğ', "G"},
        {'ş', "s"}, {'Ş', "S"},
        {'ç', "c"}, {'Ç', "C"},
        {'ö', "o"}, {'Ö', "O"},
        {'ü', "u"}, {'Ü', "U"},
        
        // add more languages as you encounter them, e.g. German/Nordic:
        {'ß', "ss"},
        {'æ', "ae"}, {'Æ', "AE"},
        {'ø', "o"}, {'Ø', "O"},
        {'å', "a"}, {'Å', "A"},
    };

    public static string? ToAscii(string? input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        var sb = new StringBuilder();
        foreach (var c in input)
        {
            if (CharacterMap.TryGetValue(c, out var replacement))
            {
                sb.Append(replacement);
            }
            else
            {
                sb.Append(c);
            }
        }

        // catch anything else (accented Latin letters like é, ñ, etc.)
        // via Unicode normalization, stripping combining diacritical marks
        var normalized = sb.ToString().Normalize(NormalizationForm.FormD);
        var withoutDiacritics = new StringBuilder();
        foreach (var c in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category != UnicodeCategory.NonSpacingMark)
                withoutDiacritics.Append(c);
        }

        return withoutDiacritics.ToString().Normalize(NormalizationForm.FormC);
    }
}