using System.Security.Cryptography;
using System.Text;

namespace Copilot.Security;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
