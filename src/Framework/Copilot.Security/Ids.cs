using System.Security.Cryptography;
using System.Text;

namespace Copilot.Security;

public static class Ids
{
    public static Guid New() => Guid.CreateVersion7();
}
