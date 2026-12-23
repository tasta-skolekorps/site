using Microsoft.AspNetCore.Mvc;

namespace Tsk.Site.Api.Infrastructure.Problems;

// The frontend switches on "code"; the Norwegian title is for people.
internal static class ApiProblems
{
    public static ProblemDetails Create(int status, string code, string title) => new()
    {
        Status = status,
        Title = title,
        Extensions = { ["code"] = code },
    };

    public static Task WriteAsync(HttpContext context, int status, string code, string title) =>
        Results.Problem(Create(status, code, title)).ExecuteAsync(context);
}
