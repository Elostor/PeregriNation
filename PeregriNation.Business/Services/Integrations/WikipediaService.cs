using Microsoft.Extensions.Logging;
using PeregriNation.Entities;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace PeregriNation.Business;

public interface IWikipediaService
{
    Task<(string? description, string? imageUrl)> GetCitySummaryAsync(string cityName);
}

public class WikipediaService : IWikipediaService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<WikipediaService> _logger;

    public WikipediaService(HttpClient httpClient, ILogger<WikipediaService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        _httpClient.DefaultRequestHeaders.Add("User-Agent", "PeregriNationApp/1.0");
    }

    public async Task<(string?, string?)> GetCitySummaryAsync(string cityName)
    {
        try
        {
            var url = $"https://tr.wikipedia.org/w/api.php?" +
                $"action=query&titles={Uri.EscapeDataString(cityName)}&" +
                $"prop=extracts|pageimages&" +$"exintro=true&" +
                $"explaintext=true&" +
                $"piprop=original&" +
                $"format=json";

            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Wikipedia API returned {response.StatusCode} for city {cityName}");
                return (null, null);
            }

            var summary = await response.Content.ReadAsStringAsync();
            var data = JsonDocument.Parse(summary);
            var pages = data.RootElement.GetProperty("query").GetProperty("pages");

            var description = pages.EnumerateObject().First().Value.GetProperty("extract").GetString();
            var imageUrl = pages.EnumerateObject().First().Value.TryGetProperty("original", out var original) ? original.GetProperty("source").GetString() : null;


            return (description, imageUrl);
        }
         catch (Exception ex)
        {
            _logger.LogWarning(ex, $"Error fetching Wikipedia summary for city {cityName}");
            return (null, null);
        }
    }
}