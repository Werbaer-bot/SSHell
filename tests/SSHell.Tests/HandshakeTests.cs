using System.Buffers.Binary;
using System.Text;

namespace SSHell.Tests;

public class HandshakeTests
{
    private static readonly Program.Options NoDelay = new() { HubUrl = "" };

    [Fact]
    public async Task BannerIsASingleSshIdentificationLine()
    {
        using var buffer = new MemoryStream();
        await Program.SendBanner(buffer, NoDelay);
        Assert.Matches(@"^SSH-2\.0-[^\r\n]+\r\n\z", Encoding.ASCII.GetString(buffer.ToArray()));
    }

    [Fact]
    public async Task KeyExchangePacketHasConsistentLengthAndPadding()
    {
        using var buffer = new MemoryStream();
        await Program.SendRealKexInitAsync(buffer, NoDelay);
        var packet = buffer.ToArray();
        Assert.Equal(packet.Length - 4, BinaryPrimitives.ReadInt32BigEndian(packet));
        Assert.Equal(0, packet.Length % 8);
        Assert.InRange((int)packet[4], 4, packet.Length - 6);
        Assert.Equal(0x14, packet[5]);
    }
}
