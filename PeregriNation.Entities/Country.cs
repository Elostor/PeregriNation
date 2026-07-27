using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PeregriNation.Entities
{
    public class Country
    {
        [Key]
        [JsonIgnore]
        public int Id { get; set; }
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        [JsonPropertyName("alpha2Code")]
        public string Alpha2Code { get; set; } = string.Empty; // ISO 3166-1 alpha-2
        [JsonPropertyName("capital")]
        public string? Capital { get; set; }
        [JsonPropertyName("region")]
        public string? Region { get; set; }
        [JsonPropertyName("subregion")]
        public string? Subregion { get; set; }
        [JsonPropertyName("area")]
        public double? Area { get; set; }
        [JsonPropertyName("population")]
        public long? Population { get; set; }
        [JsonPropertyName("timezones")]
        public string[]? Timezones { get; set; }
        //[JsonPropertyName("languages")]
        //public ICollection<Language>? Languages { get; set; }
        //[JsonPropertyName("currencies")]
        //public ICollection<Currency>? Currencies { get; set; }
        [JsonPropertyName("flag")]
        public string? Flag { get; set; }
        //[JsonPropertyName("flags")]
        //public ICollection<Flag>? Flags { get; set; }
        [JsonPropertyName("latlng")]
        public double[]? LatLng { get; set; }
        [JsonIgnore]
        private double? _latitude, _longitude;
        [JsonIgnore]
        public double? Latitude 
        { 
            get => _latitude ?? (LatLng != null && LatLng.Length > 0 ? LatLng[0] : null); 
            set => _latitude = value;
        }
        [JsonIgnore]
        public double? Longitude 
        { 
            get => _longitude ?? (LatLng != null && LatLng.Length > 1 ? LatLng[1] : null);
            set => _longitude = value;
        }

        // Navigation property
        [JsonIgnore]
        public ICollection<City> Cities { get; set; } = new List<City>();
    }

    /*public class Flag
    {
        [Key]
        [JsonIgnore]
        public int Id { get; set; }
        public int CountryId { get; set; }
        [JsonPropertyName("svg")]
        public string? Svg { get; set; }

        [JsonPropertyName("png")]
        public string? Png { get; set; }
        [JsonIgnore]
        public Country? Country { get; set; }
    }

    public class Currency
    {
        public Currency(string? code, string? name, string? symbol)
        {
            Code = code;
            Name = name;
            Symbol = symbol;
        }
        [Key]
        [JsonIgnore]
        public int Id { get; set; }
        public int CountryId { get; set; }
        [JsonPropertyName("code")]
        public string? Code { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("symbol")]
        public string? Symbol { get; set; }
        [JsonIgnore]
        public Country? Country { get; set; }
    }

    public class Language
    {
        public Language(string? iso639_1, string? iso639_2, string? name, string? nativeName)
        {
            Iso639_1 = iso639_1;
            Iso639_2 = iso639_2;
            Name = name;
            NativeName = nativeName;
        }
        [Key]
        [JsonIgnore]
        public int Id { get; set; }
        public int CountryId { get; set; }

        [JsonPropertyName("iso639_1")]
        public string? Iso639_1 { get; set; }

        [JsonPropertyName("iso639_2")]
        public string? Iso639_2 { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("nativeName")]
        public string? NativeName { get; set; }
        [JsonIgnore]
        public Country? Country { get; set; }
    }*/
}
