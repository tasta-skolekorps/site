namespace Tsk.Site.Api.Tests;

public sealed class DeliberateFailureTests
{
    [Fact]
    public void Deliberately_fails() => Assert.Fail("Deliberate failure for issue 3, to be reverted.");
}
