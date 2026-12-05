using DbScriptManager.Application.Common.Class;
using DbScriptManager.Domain.Entities;

namespace DbScriptManager.Application.Common.Interface;

/// <summary>Creates the short-lived signed token that authenticates API calls.</summary>
public interface IAccessTokenServices
{
    AccessToken Issue(User user);
}
