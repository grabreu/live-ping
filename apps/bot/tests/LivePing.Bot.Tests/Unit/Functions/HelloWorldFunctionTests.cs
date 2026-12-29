using LivePing.Bot.Functions;
using Shouldly;

namespace LivePing.Bot.Tests.Unit.Functions;

public class HelloWorldFunctionTests
{
    [Fact]
    public void ReturnsHelloWorld()
    {
        var result = HelloWorldFunction.FunctionHandler();

        result.ShouldBe("Hello World!");
    }
}
