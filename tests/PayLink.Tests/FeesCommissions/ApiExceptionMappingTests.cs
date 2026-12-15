using PayLink.Api.Infrastructure.Web;

namespace PayLink.Tests.FeesCommissions;

public sealed class ApiExceptionMappingTests
{
    [Theory]
    [InlineData(typeof(ArgumentException), 400)]
    [InlineData(typeof(UnauthorizedAccessException), 403)]
    [InlineData(typeof(KeyNotFoundException), 404)]
    [InlineData(typeof(InvalidOperationException), 422)]
    public void Maps_domain_exceptions_to_client_statuses(
        Type exceptionType,
        int expectedStatus)
    {
        var exception = (Exception)Activator.CreateInstance(
            exceptionType,
            "test")!;

        Assert.Equal(
            expectedStatus,
            ApiExceptionMapping.GetStatusCode(exception));
    }

    [Fact]
    public void Maps_unexpected_exceptions_to_internal_server_error()
    {
        Assert.Equal(
            500,
            ApiExceptionMapping.GetStatusCode(
                new InvalidCastException("test")));
    }
}
