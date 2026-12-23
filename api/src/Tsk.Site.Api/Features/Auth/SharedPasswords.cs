using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Tsk.Site.Api.Features.Auth;

// Holds only digests of the shared passwords. A role without a password can never log in.
public sealed class SharedPasswords(IOptions<AuthOptions> options)
{
    private static readonly byte[] VersionLabel = "tsk-site:password-version:v1"u8.ToArray();

    private readonly Credential _member = Credential.From(options.Value.MemberPassword);
    private readonly Credential _admin = Credential.From(options.Value.AdminPassword);

    public Role? Match(string password)
    {
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(password));

        // Both are always compared, so timing does not tell which one was close.
        var isMember = CryptographicOperations.FixedTimeEquals(digest, _member.Digest);
        var isAdmin = CryptographicOperations.FixedTimeEquals(digest, _admin.Digest);

        return isAdmin ? Role.Admin : isMember ? Role.Member : null;
    }

    // Changes when the role's password changes. Belongs only inside the encrypted cookie.
    public string? Version(Role role) => role switch
    {
        Role.Member => _member.Version,
        Role.Admin => _admin.Version,
        _ => null,
    };

    private sealed record Credential(byte[] Digest, string? Version)
    {
        public static Credential From(string? password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return new(RandomNumberGenerator.GetBytes(SHA256.HashSizeInBytes), null);
            }

            var key = Encoding.UTF8.GetBytes(password);
            return new(SHA256.HashData(key), Base64Url.EncodeToString(HMACSHA256.HashData(key, VersionLabel)));
        }
    }
}
