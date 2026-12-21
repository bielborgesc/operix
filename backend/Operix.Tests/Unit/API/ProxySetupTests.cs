using System.Net;
using Operix.API.Configuration;
using IPNetwork = System.Net.IPNetwork;

namespace Operix.Tests.Unit.API;

[TestFixture]
public class ProxySetupTests
{
    [Test]
    public void Parse_SplitsAddressesAndNetworks_IgnoringBlanks()
    {
        var (proxies, networks) = ProxySetup.ParseKnownProxies(["10.0.0.5", " ", "172.18.0.0/16", ""]);

        Assert.That(proxies, Is.EqualTo(new[] { IPAddress.Parse("10.0.0.5") }));
        Assert.That(networks, Is.EqualTo(new[] { IPNetwork.Parse("172.18.0.0/16") }));
    }

    [Test]
    public void Parse_Empty_TrustsNobody()
    {
        var (proxies, networks) = ProxySetup.ParseKnownProxies([]);

        Assert.That(proxies, Is.Empty);
        Assert.That(networks, Is.Empty);
    }

    [TestCase("not-an-ip")]
    [TestCase("10.0.0.0/99")]
    public void Parse_InvalidEntry_FailsAtStartup(string entry)
    {
        Assert.Throws<InvalidOperationException>(() => ProxySetup.ParseKnownProxies([entry]));
    }
}
