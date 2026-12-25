using Udyat.Core.Commands;
using Udyat.Core.Usage;
using Udyat.Providers.OpenCode;

namespace Udyat.Providers.Tests.OpenCode;

public class OpenCodeUsageSourceTests
{
    // La forma es la de «opencode stats --json» 2.6.7; los números son inventados
    private const string Answer = """
        {"range":{"from":1,"to":2},"sessions":3,"subagents":0,"prompts":9,"steps":12,
         "tokens":{"input":1000,"output":200,"reasoning":30,"cache":{"read":5000,"write":0}},
         "cost":0,"models":[]}
        """;

    [Fact]
    public async Task Tells_what_was_spent_without_the_cache()
    {
        var pool = await ReadAsync(FakeRunner.Printing(Answer));

        Assert.Equal(new SpentUsage(TimeSpan.FromDays(7), 1230, 3), pool.Spent);
    }

    [Fact]
    public async Task The_limit_is_always_unknown()
    {
        var pool = await ReadAsync(FakeRunner.Printing(Answer));

        Assert.Equal(DataQuality.Unknown, pool.QualityAt(FixedTime.Now, TimeSpan.FromHours(1)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("DESCRIPTION Show shareable usage statistics")] // Lo que imprime si no entiende un argumento
    [InlineData("""{"sessions":3}""")]
    public async Task An_answer_it_does_not_understand_has_no_spent(string output)
    {
        var pool = await ReadAsync(FakeRunner.Printing(output));

        Assert.Null(pool.Spent);
    }

    [Fact]
    public async Task If_it_is_not_installed_there_is_no_pool() =>
        Assert.Null(await new OpenCodeUsageSource(new FixedTime()).ReadAsync(new FakeRunner(new CommandResult(CommandStatus.NotFound))));

    private static async Task<LimitPool> ReadAsync(ICommandRunner runner) =>
        Assert.Single(await new OpenCodeUsageSource(new FixedTime()).ReadAsync(runner) ?? []);
}
