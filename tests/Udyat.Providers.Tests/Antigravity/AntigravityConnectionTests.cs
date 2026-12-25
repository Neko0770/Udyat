using System.Text.Json.Nodes;
using Udyat.Providers.Antigravity;

namespace Udyat.Providers.Tests.Antigravity;

public sealed class AntigravityConnectionTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("udyat-tests-");
    private readonly string _settings;
    private readonly AntigravityConnection _connection;

    public AntigravityConnectionTests()
    {
        _settings = Path.Combine(_folder.FullName, "agy", "settings.json");
        _connection = Create(@"C:\Example\Udyat.AgyStatus.exe");
    }

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void Connecting_keeps_the_rest_of_the_settings_and_the_bar_of_agy()
    {
        Write("""{"colorScheme":"ñandú","permissions":{"deny":["a"]}}""");

        Assert.Equal(AntigravityConnectionState.Connected, _connection.Connect());

        var settings = JsonNode.Parse(File.ReadAllText(_settings))!;
        Assert.Equal("ñandú", (string?)settings["colorScheme"]);
        Assert.Equal("a", (string?)settings["permissions"]!["deny"]![0]);
        Assert.Equal("C:/Example/Udyat.AgyStatus.exe", (string?)settings["statusLine"]!["command"]);
        Assert.True((bool)settings["statusLine"]!["stack_with_default"]!);
    }

    [Theory]
    [InlineData("""{"colorScheme":"example"}""")]
    [InlineData("""{"statusLine":{"padding":2}}""")]
    public void Disconnecting_leaves_everything_as_it_was(string before)
    {
        Write(before);
        _connection.Connect();

        Assert.Equal(AntigravityConnectionState.Disconnected, _connection.Disconnect());
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(before), JsonNode.Parse(File.ReadAllText(_settings))));
    }

    [Theory]
    [InlineData("""{"statusLine":{"type":"command","command":"other-bar"}}""", AntigravityConnectionState.HasOtherStatusLine)]
    [InlineData("""{"colorScheme": // comment""", AntigravityConnectionState.SettingsFailed)]
    public void What_is_not_ours_or_not_understood_is_not_touched(string before, AntigravityConnectionState state)
    {
        Write(before);

        Assert.Equal(state, _connection.Connect());
        Assert.Equal(state, _connection.Disconnect());
        Assert.Equal(before, File.ReadAllText(_settings));
    }

    [Fact]
    public void Without_settings_it_creates_them() =>
        Assert.Equal(AntigravityConnectionState.Connected, _connection.Connect());

    [Fact]
    public void If_udyat_has_moved_it_can_be_connected_again()
    {
        Create(@"C:\Old\Udyat.AgyStatus.exe").Connect();

        Assert.Equal(AntigravityConnectionState.Disconnected, _connection.Read());
        Assert.Equal(AntigravityConnectionState.Connected, _connection.Connect());
    }

    [Fact]
    public void A_path_that_cmd_would_split_is_not_supported() =>
        Assert.Equal(AntigravityConnectionState.UnsupportedPath, Create(@"C:\My apps\Udyat.AgyStatus.exe").Connect());

    private AntigravityConnection Create(string program) =>
        new(_settings, program, new AntigravityStatusFolder(Path.Combine(_folder.FullName, "statuses")));

    private void Write(string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_settings)!);
        File.WriteAllText(_settings, text);
    }
}
