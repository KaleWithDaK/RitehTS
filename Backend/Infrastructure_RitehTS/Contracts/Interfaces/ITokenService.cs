using Infrastructure_RitehTS.Contracts.Auth;
using Identity_RitehTS.Entities;

namespace Infrastructure_RitehTS.Contracts.Interfaces;

public interface ITokenService
{
    AccessToken CreateToken(User user);
}
