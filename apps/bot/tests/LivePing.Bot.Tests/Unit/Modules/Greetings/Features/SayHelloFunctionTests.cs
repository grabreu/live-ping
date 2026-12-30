using LivePing.Bot.Modules.Greetings.Features;
using Shouldly;

namespace LivePing.Bot.Tests.Unit.Modules.Greetings.Features;

public class SayHelloFunctionTests
{
    [Fact]
    public void SaysHelloToTheGivenName()
    {
        var result = SayHelloFunction.Handle("World");

        result.ShouldBe("Hello World!");
    }
}
