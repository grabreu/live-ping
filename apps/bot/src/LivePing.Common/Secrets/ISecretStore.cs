namespace LivePing.Common.Secrets;

public interface ISecretStore
{
    Task<string> GetAsync(string name);
}
