using System.Net;
using System.Text;
using Discord.Net.Rest;

namespace Bot.Adapters.Tests;

// Replaces the HTTP layer of Discord.Net: the library runs for real, and no request leaves the machine.
internal sealed class FakeRestClient : IRestClient
{
    public const ulong ServerId = 111111111111111111;

    public List<string> Requests { get; } = [];

    public string Features { get; set; } = "\"COMMUNITY\"";

    public string Channels { get; set; } = "[]";

    public HttpStatusCode LoginStatus { get; set; } = HttpStatusCode.OK;

    public HttpStatusCode ServerStatus { get; set; } = HttpStatusCode.OK;

    public HttpStatusCode ChannelsStatus { get; set; } = HttpStatusCode.OK;

    public Exception? NetworkError { get; set; }

    public void SetHeader(string key, string value)
    {
    }

    public void SetCancelToken(CancellationToken cancelToken)
    {
    }

    public void Dispose()
    {
    }

    public Task<RestResponse> SendAsync(string method, string endpoint, CancellationToken cancelToken, bool headerOnly = false, string? reason = null, IEnumerable<KeyValuePair<string, IEnumerable<string>>>? requestHeaders = null)
    {
        Requests.Add($"{method} {endpoint}");
        if (NetworkError is not null)
        {
            throw NetworkError;
        }

        var path = endpoint.Split('?')[0];
        var (status, body) = path switch
        {
            "users/@me" => (LoginStatus, """{ "id": "1", "username": "bot", "discriminator": "0000", "bot": true }"""),
            "oauth2/applications/@me" => (HttpStatusCode.OK, """{ "id": "1", "name": "bot", "description": "", "flags": 0 }"""),
            "guilds/111111111111111111" => (ServerStatus, $$"""{ "id": "{{ServerId}}", "name": "Test", "owner_id": "2", "preferred_locale": "fr", "features": [{{Features}}], "roles": [], "emojis": [], "stickers": [] }"""),
            "guilds/111111111111111111/channels" => (ChannelsStatus, Channels),
            _ => throw new InvalidOperationException($"Unexpected request: {method} {endpoint}"),
        };

        var content = status == HttpStatusCode.OK ? body : """{ "code": 0, "message": "error" }""";
        return Task.FromResult(new RestResponse(status, [], new MemoryStream(Encoding.UTF8.GetBytes(content))));
    }

    public Task<RestResponse> SendAsync(string method, string endpoint, string json, CancellationToken cancelToken, bool headerOnly = false, string? reason = null, IEnumerable<KeyValuePair<string, IEnumerable<string>>>? requestHeaders = null) =>
        throw new InvalidOperationException($"Unexpected write: {method} {endpoint}");

    public Task<RestResponse> SendAsync(string method, string endpoint, IReadOnlyDictionary<string, object> multipartParams, CancellationToken cancelToken, bool headerOnly = false, string? reason = null, IEnumerable<KeyValuePair<string, IEnumerable<string>>>? requestHeaders = null) =>
        throw new InvalidOperationException($"Unexpected write: {method} {endpoint}");
}
