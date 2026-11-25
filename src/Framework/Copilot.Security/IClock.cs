using System.Security.Cryptography;
using System.Text;

namespace Copilot.Security;

/// <summary>The single source of "now" (20/07 §2).</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
