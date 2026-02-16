using O2C.Core.Entities;

namespace O2C.Core.Interfaces;

public interface ITokenService
{
    string GenerateToken(AppUser user);
}
