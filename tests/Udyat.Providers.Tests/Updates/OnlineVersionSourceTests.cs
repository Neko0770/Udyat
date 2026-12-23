using System.Net;
using Udyat.Providers.Updates;

namespace Udyat.Providers.Tests.Updates;

public class OnlineVersionSourceTests
{
    [Theory]
    [InlineData("""{"tag_name":"1.6.3"}""", "1.6.3")]
    [InlineData("""{"tag_name":"v1.6.3"}""", "1.6.3")]
    [InlineData("""{"message":"Not Found"}""", null)]
    [InlineData("<html>", null)]
    public async Task Reads_the_version(string answer, string? version) =>
        Assert.Equal(version, await ReadAsync(HttpStatusCode.OK, answer));

    [Fact]
    public async Task An_error_is_not_a_version() =>
        Assert.Null(await ReadAsync(HttpStatusCode.Forbidden, """{"tag_name":"1.6.3"}"""));

    private static async Task<string?> ReadAsync(HttpStatusCode status, string answer)
    {
        using var http = new HttpClient(new FakeHandler(status, answer));

        return await new OnlineVersionSource(http, KnownTools.Antigravity, "https://example.com", "tag_name").ReadAsync();
    }

    // Contesta sin salir a internet
    private sealed class FakeHandler(HttpStatusCode status, string answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(answer) });
    }
}
