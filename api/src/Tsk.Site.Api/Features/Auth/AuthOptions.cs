namespace Tsk.Site.Api.Features.Auth;

public sealed class AuthOptions
{
    public const string Section = "Auth";

    public string? MemberPassword { get; set; }

    public string? AdminPassword { get; set; }
}
