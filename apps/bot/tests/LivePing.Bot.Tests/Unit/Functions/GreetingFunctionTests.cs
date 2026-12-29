using LivePing.Bot.Functions;
using Shouldly;

namespace LivePing.Bot.Tests.Unit.Functions;

public class GreetingFunctionTests
{
    [Fact]
    public void GreetsTheGivenName()
    {
        var result = GreetingFunction.FunctionHandler("World");

        result.ShouldBe("Hello World!");
    }
}
