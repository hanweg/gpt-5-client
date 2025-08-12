using System.Text.Json.Serialization;

namespace ChatGPT5Client.ApiClient.Models;

public class ResponseRequest
{
    [JsonPropertyName("input")]
    public List<ApiInputItem> Input { get; set; } = new();

    [JsonPropertyName("model")]
    public string Model { get; set; } = "gpt-5";

    [JsonPropertyName("temperature")]
    public double? Temperature { get; set; }

    [JsonPropertyName("top_p")]
    public double? TopP { get; set; }

    [JsonPropertyName("max_output_tokens")]
    public int? MaxOutputTokens { get; set; }

    [JsonPropertyName("stream")]
    public bool Stream { get; set; } = true;

    [JsonPropertyName("metadata")]
    public Dictionary<string, object>? Metadata { get; set; }

    [JsonPropertyName("store")]
    public bool? Store { get; set; }
    
    [JsonPropertyName("instructions")]
    public string? Instructions { get; set; }
}

public class ApiInputItem
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "message";

    [JsonPropertyName("role")]
    public string? Role { get; set; }

    [JsonPropertyName("content")]
    public List<ApiContentItem>? Content { get; set; }
}

public class ApiMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("content")]
    public List<ApiContentItem> Content { get; set; } = new();
}

public class ApiContentItem
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "text";

    [JsonPropertyName("text")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; set; }

    [JsonPropertyName("image")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ApiImageContent? Image { get; set; }
}

public class ApiImageContent
{
    [JsonPropertyName("source")]
    public ApiImageSource Source { get; set; } = new();
}

public class ApiImageSource
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "base64";

    [JsonPropertyName("data")]
    public string? Data { get; set; }

    [JsonPropertyName("media_type")]
    public string? MediaType { get; set; }
}