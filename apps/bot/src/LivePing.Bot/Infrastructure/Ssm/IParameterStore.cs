namespace LivePing.Bot.Infrastructure.Ssm;

public interface IParameterStore
{
    Task<string> GetAsync(string name);
}
