using System.Text.Json.Serialization;

namespace Tsk.Site.Api.Features.Auth;

[JsonConverter(typeof(JsonStringEnumConverter<Role>))]
public enum Role
{
    Anonymous,
    Member,
    Admin,
}

public sealed record LoginRequest(string Password);

public sealed record SessionResponse(Role Role);
