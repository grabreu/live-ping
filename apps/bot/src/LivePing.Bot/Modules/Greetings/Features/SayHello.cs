namespace LivePing.Bot.Modules.Greetings.Features;

public static class SayHelloFunction
{
    public static string Handle(string name) => $"Hello {name}!";
}
