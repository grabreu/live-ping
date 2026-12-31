namespace LivePing.Bot.Infrastructure.Parameters;

public interface IParameterStore
{
    Task<string> GetAsync(string name);
}
