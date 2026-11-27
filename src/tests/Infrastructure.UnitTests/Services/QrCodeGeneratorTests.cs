using Infrastructure.Services;

namespace Infrastructure.UnitTests.Services;

public class QrCodeGeneratorTests
{
    [Fact]
    public void GeneratePayload_WithSameInputs_ReturnsDeterministicSignedPayload()
    {
        var generator = new QrCodeGenerator("test-signing-key");
        var ticketId = Guid.NewGuid();
        var concertId = Guid.NewGuid();

        var first = generator.GeneratePayload(ticketId, "TKT-20260601-ABCD1234", concertId);
        var second = generator.GeneratePayload(ticketId, "TKT-20260601-ABCD1234", concertId);

        Assert.Equal(first, second);
        Assert.StartsWith($"{ticketId:N}|TKT-20260601-ABCD1234|{concertId:N}|", first);
    }

    [Fact]
    public void GeneratePayload_WithDifferentKey_ProducesDifferentSignature()
    {
        var ticketId = Guid.NewGuid();
        var concertId = Guid.NewGuid();

        var first = new QrCodeGenerator("key-one").GeneratePayload(ticketId, "TKT-1", concertId);
        var second = new QrCodeGenerator("key-two").GeneratePayload(ticketId, "TKT-1", concertId);

        Assert.NotEqual(first, second);
    }
}