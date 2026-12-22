using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using IPNetwork = System.Net.IPNetwork;

namespace Operix.API.Configuration;

/// <summary>
/// Behind a reverse proxy every request seems to come from the proxy, so the per-IP login limit
/// would be shared by all users. X-Forwarded-For is honoured only when it comes from a proxy listed
/// in App:KnownProxies (IPs or CIDR networks); anyone else could forge it. Empty by default.
/// </summary>
public static class ProxySetup
{
    public const string KnownProxiesKey = "App:KnownProxies";

    public static void ConfigureForwardedHeaders(this WebApplicationBuilder builder)
    {
        var entries = builder.Configuration.GetSection(KnownProxiesKey).Get<string[]>() ?? [];
        var (proxies, networks) = ParseKnownProxies(entries);

        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            foreach (var proxy in proxies)
                options.KnownProxies.Add(proxy);
            foreach (var network in networks)
                options.KnownIPNetworks.Add(network);
        });
    }

    public static (List<IPAddress> Proxies, List<IPNetwork> Networks) ParseKnownProxies(IEnumerable<string> entries)
    {
        var proxies = new List<IPAddress>();
        var networks = new List<IPNetwork>();

        foreach (var entry in entries.Select(e => e.Trim()).Where(e => e.Length > 0))
        {
            if (entry.Contains('/') && IPNetwork.TryParse(entry, out var network))
                networks.Add(network);
            else if (!entry.Contains('/') && IPAddress.TryParse(entry, out var address))
                proxies.Add(address);
            else
                throw new InvalidOperationException($"{KnownProxiesKey} has an invalid entry: '{entry}'. Use an IP or a CIDR network.");
        }

        return (proxies, networks);
    }
}
