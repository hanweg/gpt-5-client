using System.Text.Json.Serialization;

namespace ChatGPT5Client.ApiClient.Models;

public abstract class StreamEvent
{
    [JsonPropertyName("event")]
    public string Event { get; set; } = string.Empty;
}

public class ResponseCreatedEvent : StreamEvent
{
    [JsonPropertyName("data")]
    public ResponseObject Data { get; set; } = new();
}

public class ResponseDoneEvent : StreamEvent
{
    [JsonPropertyName("data")]
    public ResponseObject Data { get; set; } = new();
}

public class ContentBlockStartEvent : StreamEvent
{
    [JsonPropertyName("data")]
    public ContentBlockData Data { get; set; } = new();
}

public class ContentBlockDeltaEvent : StreamEvent
{
    [JsonPropertyName("data")]
    public ContentDeltaData Data { get; set; } = new();
}

public class ContentBlockStopEvent : StreamEvent
{
    [JsonPropertyName("data")]
    public ContentBlockData Data { get; set; } = new();
}

public class ContentBlockData
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("text")]
    public string? Text { get; set; }
}

public class ContentDeltaData
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("sequence_number")]
    public int SequenceNumber { get; set; }

    [JsonPropertyName("item_id")]
    public string? ItemId { get; set; }

    [JsonPropertyName("output_index")]
    public int OutputIndex { get; set; }

    [JsonPropertyName("content_index")]
    public int ContentIndex { get; set; }

    [JsonPropertyName("delta")]
    public string? Delta { get; set; }

    [JsonPropertyName("logprobs")]
    public List<object>? Logprobs { get; set; }

    [JsonPropertyName("obfuscation")]
    public string? Obfuscation { get; set; }
}