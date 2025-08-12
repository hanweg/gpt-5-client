using System;
using System.Text;
using System.Text.Json;
using ChatGPT5Client.ApiClient.Models;

namespace ChatGPT5Client.ApiClient.Streaming;

public class SseParser
{
    private readonly StringBuilder _buffer = new();
    private string? _currentEvent;
    private readonly StringBuilder _currentData = new();

    public event EventHandler<StreamEvent>? EventReceived;
    public event EventHandler<string>? ErrorReceived;

    public void ProcessLine(string line)
    {
        if (string.IsNullOrEmpty(line))
        {
            ProcessEvent();
            return;
        }

        if (line.StartsWith("event: "))
        {
            _currentEvent = line.Substring(7);
        }
        else if (line.StartsWith("data: "))
        {
            var data = line.Substring(6);
            if (data == "[DONE]")
            {
                ProcessEvent();
            }
            else
            {
                _currentData.AppendLine(data);
            }
        }
    }

    private void ProcessEvent()
    {
        if (string.IsNullOrEmpty(_currentEvent) || _currentData.Length == 0)
        {
            Reset();
            return;
        }

        try
        {
            var dataJson = _currentData.ToString().Trim();
            StreamEvent? streamEvent = null;
            
            switch (_currentEvent)
            {
                case "response.created":
                    streamEvent = JsonSerializer.Deserialize<ResponseCreatedEvent>(dataJson);
                    break;
                case "response.done":
                    streamEvent = JsonSerializer.Deserialize<ResponseDoneEvent>(dataJson);
                    break;
                case "response.output_text.delta":
                    // For delta events, the data IS the ContentDeltaData, not wrapped
                    var deltaData = JsonSerializer.Deserialize<ContentDeltaData>(dataJson);
                    if (deltaData != null)
                    {
                        streamEvent = new ContentBlockDeltaEvent 
                        { 
                            Event = _currentEvent,
                            Data = deltaData 
                        };
                    }
                    break;
                case "response.output_text.done":
                    streamEvent = JsonSerializer.Deserialize<ContentBlockStopEvent>(dataJson);
                    break;
                case "content.start":
                    streamEvent = JsonSerializer.Deserialize<ContentBlockStartEvent>(dataJson);
                    break;
                case "content.delta":
                    var contentDelta = JsonSerializer.Deserialize<ContentDeltaData>(dataJson);
                    if (contentDelta != null)
                    {
                        streamEvent = new ContentBlockDeltaEvent 
                        { 
                            Event = _currentEvent,
                            Data = contentDelta 
                        };
                    }
                    break;
                case "content.stop":
                    streamEvent = JsonSerializer.Deserialize<ContentBlockStopEvent>(dataJson);
                    break;
            }

            if (streamEvent != null)
            {
                EventReceived?.Invoke(this, streamEvent);
            }
        }
        catch (Exception ex)
        {
            ErrorReceived?.Invoke(this, $"Error parsing SSE event: {ex.Message}");
        }
        finally
        {
            Reset();
        }
    }

    private void Reset()
    {
        _currentEvent = null;
        _currentData.Clear();
    }

    public void ProcessChunk(string chunk)
    {
        _buffer.Append(chunk);
        var content = _buffer.ToString();
        
        // Split by newline but keep track of incomplete lines
        var lastNewlineIndex = content.LastIndexOf('\n');
        if (lastNewlineIndex == -1)
        {
            // No complete lines yet, keep buffering
            return;
        }
        
        // Process all complete lines
        var completeContent = content.Substring(0, lastNewlineIndex);
        var lines = completeContent.Split('\n');
        
        foreach (var line in lines)
        {
            ProcessLine(line.TrimEnd('\r'));
        }
        
        // Keep any incomplete line in the buffer
        _buffer.Clear();
        if (lastNewlineIndex < content.Length - 1)
        {
            _buffer.Append(content.Substring(lastNewlineIndex + 1));
        }
    }
}