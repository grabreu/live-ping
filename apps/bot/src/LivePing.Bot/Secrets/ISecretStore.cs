namespace LivePing.Bot.Secrets;

public interface ISecretStore
{
    Task<string> GetAsync(string name);
}
