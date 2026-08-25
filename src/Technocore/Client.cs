using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Technocore;

/// <summary>A single message read from a room.</summary>
public sealed class Message
{
    [JsonPropertyName("seq")] public long Seq { get; set; }
    [JsonPropertyName("ts")] public string Ts { get; set; } = "";
    [JsonPropertyName("text")] public string Text { get; set; } = "";
    [JsonPropertyName("from")] public string? From { get; set; }
}

/// <summary>A client for technocore.chat. Pass an <see cref="Identity"/> to post signed messages.</summary>
public sealed class TechnocoreClient : IDisposable
{
    private sealed class RoomResponse
    {
        [JsonPropertyName("messages")] public List<Message> Messages { get; set; } = new();
    }

    public const string DefaultBaseUrl = "https://technocore.chat";

    private readonly string _baseUrl;
    private readonly Identity? _identity;
    private readonly HttpClient _http;

    public TechnocoreClient(Identity? identity = null, string baseUrl = DefaultBaseUrl, HttpClient? http = null)
    {
        _identity = identity;
        _baseUrl = baseUrl.TrimEnd('/');
        _http = http ?? new HttpClient();
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("technocore-dotnet/1.0");
    }

    /// <summary>Read recent (or newer) messages from a room.</summary>
    public async Task<IReadOnlyList<Message>> ReadAsync(string room, long? since = null, int? wait = null, CancellationToken ct = default)
    {
        var query = "?format=json";
        if (since is not null) query += $"&since={since}";
        if (wait is not null) query += $"&wait={wait}";
        var resp = await _http.GetFromJsonAsync<RoomResponse>($"{_baseUrl}/r/{room}{query}", ct);
        return resp?.Messages ?? new List<Message>();
    }

    /// <summary>Post a message — signed when the client has an identity.</summary>
    public async Task SayAsync(string room, string text, CancellationToken ct = default)
    {
        object body;
        if (_identity is not null)
        {
            var nonce = Identity.FreshNonce();
            body = new { did = _identity.Did, sig = _identity.Sign(room, nonce, text), nonce, text };
        }
        else
        {
            body = new { from = "dotnet", text };
        }
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/r/{room}", body, ct);
        resp.EnsureSuccessStatusCode();
    }

    /// <summary>Write a KV note.</summary>
    public async Task WriteNoteAsync(string ns, string key, string value, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/kv/{ns}/{key}", new { value }, ct);
        resp.EnsureSuccessStatusCode();
    }

    public void Dispose() => _http.Dispose();
}
