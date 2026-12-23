using Udyat.Providers.Commands;

namespace Udyat.Providers.Tests.Commands;

public class CommandLocatorTests
{
    private static readonly string[] Folders = ["first", "second"];
    private static readonly string[] Extensions = [".EXE", ".CMD"];

    [Fact]
    public void The_first_folder_wins()
    {
        string[] files = [Path.Combine("first", "claude.cmd"), Path.Combine("second", "claude.exe")];

        Assert.Equal(files[0], CommandLocator.Find("claude", Folders, Extensions, files.Contains));
    }

    [Fact]
    public void A_file_without_a_valid_extension_does_not_count()
    {
        string[] files = [Path.Combine("first", "claude")]; // El de bash que deja npm

        Assert.Null(CommandLocator.Find("claude", Folders, Extensions, files.Contains));
    }
}
