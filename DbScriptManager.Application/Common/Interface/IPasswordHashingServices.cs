namespace DbScriptManager.Application.Common.Interface;

public interface IPasswordHashingServices
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);
}
