using PayLink.Api.Features.Notifications.Services;

namespace PayLink.Tests.FeesCommissions;

public sealed class MessageTemplateRendererTests
{
    [Fact]
    public void Renders_a_clear_success_message()
    {
        var renderer = new MessageTemplateRenderer();

        var message = renderer.RenderPaymentCompleted("PL-123");

        Assert.Contains("PL-123", message);
        Assert.Contains("completed", message);
    }

    [Fact]
    public void Renders_a_clear_refund_reason()
    {
        var renderer = new MessageTemplateRenderer();

        var message = renderer.RenderPaymentRefunded(
            "PL-123",
            "AquaCo rejected the amount.");

        Assert.Contains("PL-123", message);
        Assert.Contains("returned", message);
        Assert.Contains("AquaCo rejected the amount.", message);
    }
}
