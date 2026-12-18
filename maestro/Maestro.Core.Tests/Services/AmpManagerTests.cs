using Maestro.Core.Errors;
using Maestro.Core.Models;
using Maestro.Core.Services;

namespace Maestro.Core.Tests.Services;

public class AmpManagerTests
{
    [Theory]
    [InlineData("")]
    [InlineData("amp")]
    [InlineData("256.0.0.1")]
    [InlineData("192.168.1")]
    [InlineData("::1")]
    [InlineData(" 10.0.0.1")]
    [InlineData("10.0.0.1:5000")]
    public void ValidateIpAddress_InvalidIp_ThrowsInvalidAddress(string ip)
    {
        var exception = Assert.Throws<MaestroException>(() => AmpManager.ValidateIpAddress(ip, []));

        Assert.Equal(ErrorCode.AMP_InvalidAddress, exception.Code);
    }

    [Fact]
    public void ValidateIpAddress_DuplicateIp_ThrowsAlreadyAdded()
    {
        var exception = Assert.Throws<MaestroException>(() => AmpManager.ValidateIpAddress("10.0.0.1", [new Amp("left", "10.0.0.1")]));

        Assert.Equal(ErrorCode.AMP_AlreadyAdded, exception.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateName_EmptyName_ThrowsEmptyName(string name)
    {
        var exception = Assert.Throws<MaestroException>(() => AmpManager.ValidateName(name, []));

        Assert.Equal(ErrorCode.AMP_EmptyName, exception.Code);
    }

    [Fact]
    public void ValidateName_DuplicateNameIgnoringCase_ThrowsNameTaken()
    {
        var exception = Assert.Throws<MaestroException>(() => AmpManager.ValidateName("left", [new Amp("Left", "10.0.0.1")]));

        Assert.Equal(ErrorCode.AMP_NameTaken, exception.Code);
    }
}
