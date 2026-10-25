using System.Xml.Linq;
using rTorrentLib;
using rTorrentLib.Model;
using Xunit;

namespace rTorrent.Tests.Unit;

public class rTorrentRequestTests
{
    [Fact]
    public void GivenSingleCommand_ProducesMethodCallXml()
    {
        var commands = new List<TorrentCommand> { new("d.name", "abc123") };
        var sut = new rTorrentRequest(commands);

        Assert.Contains("<methodName>system.multicall</methodName>", sut.CommandString);
        Assert.Contains("<string>d.name</string>", sut.CommandString);
    }

    [Fact]
    public void GivenMultipleCommands_WrapsInSystemMulticall()
    {
        var commands = new List<TorrentCommand>
        {
            new("d.name", "abc123"),
            new("d.size_bytes", "abc123"),
        };
        var sut = new rTorrentRequest(commands);

        Assert.Contains("system.multicall", sut.CommandString);
        Assert.Contains("<string>d.name</string>", sut.CommandString);
        Assert.Contains("<string>d.size_bytes</string>", sut.CommandString);
    }

    [Fact]
    public void GivenCommand_SerialisesMethodNameBeforeParams()
    {
        var commands = new List<TorrentCommand> { new("d.name", "abc123") };
        var sut = new rTorrentRequest(commands);

        var methodNameIndex = sut.CommandString.IndexOf("<name>methodName</name>", StringComparison.Ordinal);
        var paramsIndex = sut.CommandString.IndexOf("<name>params</name>", StringComparison.Ordinal);

        Assert.True(methodNameIndex >= 0 && methodNameIndex < paramsIndex, "rTorrent 0.16.25+ requires methodName as the first member of each multicall struct");
    }

    [Fact]
    public void GivenEmptyCommandList_Throws()
    {
        Assert.Throws<NullReferenceException>(() =>
            new rTorrentRequest(new List<TorrentCommand>()));
    }

    [Fact]
    public void GivenCommandWithIntParam_SerializesI4Type()
    {
        var commands = new List<TorrentCommand>
        {
            new("throttle.up", new List<TorrentParams> { new TorrentParams(42) })
        };
        var sut = new rTorrentRequest(commands);

        Assert.Contains("<i4>42</i4>", sut.CommandString);
    }

    [Theory]
    [InlineData("Movies & TV")]
    [InlineData("<b>label</b>")]
    [InlineData("it's \"quoted\"")]
    public void GivenParameterWithXmlCharacters_SendsItUnchanged(string label)
    {
        var commands = new List<TorrentCommand> { new("d.custom1.set", "abc123", label) };
        var sut = new rTorrentRequest(commands);

        var parameters = XElement.Parse(sut.CommandString).Descendants("string").Select(element => element.Value);

        Assert.Equal(["d.custom1.set", "abc123", label], parameters);
    }

    [Fact]
    public void GivenParameterClosingTheCall_KeepsASingleCall()
    {
        var injected = "x</string></value></data></array></value></member></struct></value><value><struct><member><name>methodName</name><value><string>execute.throw</string></value></member><member><name>params</name><value><array><data><value><string>";
        var commands = new List<TorrentCommand> { new("d.custom1.set", "abc123", injected) };
        var sut = new rTorrentRequest(commands);

        var calls = XElement.Parse(sut.CommandString).Descendants("struct").ToList();

        Assert.Single(calls);
        Assert.Equal(injected, calls[0].Descendants("string").Last().Value);
    }

    [Fact]
    public void GivenMethodNameWithXmlCharacters_SendsItUnchanged()
    {
        var commands = new List<TorrentCommand> { new("d.name&<") };
        var sut = new rTorrentRequest(commands);

        var methodName = XElement.Parse(sut.CommandString).Descendants("struct").Single().Descendants("string").First().Value;

        Assert.Equal("d.name&<", methodName);
    }
}
