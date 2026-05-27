using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using DualNet.Models;

namespace DualNet.Services;

public sealed class ConnectionCheckService
{
    private static readonly TimeSpan[] CheckRetryDelays =
    [
        TimeSpan.Zero,
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(4)
    ];

    private readonly NetworkAdapterService _adapterService;

    public ConnectionCheckService()
        : this(new NetworkAdapterService())
    {
    }

    public ConnectionCheckService(NetworkAdapterService adapterService)
    {
        _adapterService = adapterService;
    }

    public async Task<ConnectionCheckResult> CheckAsync(SiteProfile profile, CancellationToken cancellationToken = default)
    {
        if (profile.NetworkMode == NetworkMode.Single)
        {
            var singleResult = await CheckTargetWithAdapterAsync(profile.IntranetCheckTarget, profile.IntranetAdapter, allowUnboundFallback: true, cancellationToken);
            var singleState = singleResult ? ConnectionState.Normal : ConnectionState.Failed;
            return new ConnectionCheckResult
            {
                IntranetState = singleState,
                InternetState = ConnectionState.NotConfigured,
                Message = singleResult ? "单网连通正常" : "单网检测异常"
            };
        }

        var intranetTask = CheckTargetWithAdapterAsync(profile.IntranetCheckTarget, profile.IntranetAdapter, allowUnboundFallback: false, cancellationToken);
        var internetTask = CheckTargetWithAdapterAsync(profile.InternetCheckTarget, profile.InternetAdapter, allowUnboundFallback: false, cancellationToken);
        await Task.WhenAll(intranetTask, internetTask);

        var intranetState = await intranetTask ? ConnectionState.Normal : ConnectionState.Failed;
        var internetState = await internetTask ? ConnectionState.Normal : ConnectionState.Failed;
        return new ConnectionCheckResult
        {
            IntranetState = intranetState,
            InternetState = internetState,
            Message = BuildMessage(intranetState, internetState)
        };
    }

    private string ResolveSourceIp(AdapterConfiguration configuration)
    {
        var currentAdapter = _adapterService.GetAdapters().FirstOrDefault(adapter => adapter.Id == configuration.AdapterId);
        return string.IsNullOrWhiteSpace(currentAdapter?.IpAddress)
            ? configuration.IpAddress
            : currentAdapter.IpAddress;
    }

    private async Task<bool> CheckTargetWithAdapterAsync(string target, AdapterConfiguration configuration, bool allowUnboundFallback, CancellationToken cancellationToken)
    {
        foreach (var delay in CheckRetryDelays)
        {
            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, cancellationToken);
            }

            var sourceIp = ResolveSourceIp(configuration);
            if (!NetworkAddressHelper.IsValidIpv4(sourceIp))
            {
                continue;
            }

            if (await CheckTargetAsync(target, sourceIp, cancellationToken))
            {
                return true;
            }
        }

        if (allowUnboundFallback)
        {
            return await CheckTargetAsync(target, string.Empty, cancellationToken);
        }

        return false;
    }

    private static async Task<bool> CheckTargetAsync(string target, string sourceIp, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return false;
        }

        var normalizedTarget = target.Trim();
        if (ConnectionTargetHelper.IsHttpTarget(normalizedTarget))
        {
            return await CheckHttpTargetAsync(normalizedTarget, sourceIp, cancellationToken);
        }

        if (ConnectionTargetHelper.TryCreateTcpEndpoint(normalizedTarget, out var tcpHost, out var tcpPort))
        {
            return await CheckTcpTargetAsync(tcpHost, tcpPort, sourceIp, cancellationToken);
        }

        if (!IPAddress.TryParse(normalizedTarget, out _))
        {
            return await CheckHttpTargetAsync(normalizedTarget, sourceIp, cancellationToken);
        }

        return await CheckPingTargetAsync(normalizedTarget, sourceIp, cancellationToken);
    }

    private static async Task<bool> CheckHttpTargetAsync(string target, string sourceIp, CancellationToken cancellationToken)
    {
        var candidates = ConnectionTargetHelper.CreateHttpCandidates(target);
        foreach (var candidate in candidates)
        {
            if (await TryRequestAsync(candidate, sourceIp, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<bool> TryRequestAsync(Uri uri, string sourceIp, CancellationToken cancellationToken)
    {
        try
        {
            using var handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                ConnectTimeout = TimeSpan.FromSeconds(3),
                ConnectCallback = (context, token) => ConnectSocketAsync(context.DnsEndPoint, sourceIp, token)
            };
            using var httpClient = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(5)
            };

            if (await TryHttpMethodAsync(httpClient, HttpMethod.Get, uri, cancellationToken))
            {
                return true;
            }

            return await TryHttpMethodAsync(httpClient, HttpMethod.Head, uri, cancellationToken);
        }
        catch
        {
            return false;
        }
    }

    private static async Task<bool> TryHttpMethodAsync(HttpClient httpClient, HttpMethod method, Uri uri, CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));

            using var request = new HttpRequestMessage(method, uri);
            request.Headers.UserAgent.ParseAdd("DualNet/1.0");
            request.Headers.Accept.ParseAdd("*/*");

            using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            return IsReachableStatusCode(response.StatusCode);
        }
        catch
        {
            return false;
        }
    }

    private static bool IsReachableStatusCode(HttpStatusCode statusCode)
    {
        var code = (int)statusCode;
        return code is >= 200 and < 500;
    }

    private static async Task<bool> CheckTcpTargetAsync(string host, int port, string sourceIp, CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            await using var stream = await ConnectSocketAsync(new DnsEndPoint(host, port), sourceIp, timeout.Token);
            return stream.CanWrite;
        }
        catch
        {
            return false;
        }
    }

    private static async ValueTask<Stream> ConnectSocketAsync(DnsEndPoint endpoint, string sourceIp, CancellationToken cancellationToken)
    {
        var localAddress = IPAddress.TryParse(sourceIp, out var parsedSourceIp)
            ? parsedSourceIp
            : null;
        var addresses = await Dns.GetHostAddressesAsync(endpoint.Host, cancellationToken);
        var candidates = localAddress is null
            ? addresses.Where(address => address.AddressFamily is AddressFamily.InterNetwork or AddressFamily.InterNetworkV6)
            : addresses.Where(address => address.AddressFamily == localAddress.AddressFamily);

        foreach (var address in candidates)
        {
            var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
            {
                NoDelay = true
            };

            try
            {
                if (localAddress is not null)
                {
                    socket.Bind(new IPEndPoint(localAddress, 0));
                }

                await socket.ConnectAsync(new IPEndPoint(address, endpoint.Port), cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
            }
        }

        throw new SocketException((int)SocketError.HostUnreachable);
    }

    private static async Task<bool> CheckPingTargetAsync(string target, string sourceIp, CancellationToken cancellationToken)
    {
        try
        {
            // Windows ping 的 -S 参数可以指定源 IP，用来确认检测目标实际经过用户选择的网卡。
            var startInfo = new ProcessStartInfo
            {
                FileName = "ping.exe",
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };
            if (NetworkAddressHelper.IsValidIpv4(sourceIp))
            {
                startInfo.ArgumentList.Add("-S");
                startInfo.ArgumentList.Add(sourceIp);
            }

            startInfo.ArgumentList.Add("-n");
            startInfo.ArgumentList.Add("1");
            startInfo.ArgumentList.Add("-w");
            startInfo.ArgumentList.Add("800");
            startInfo.ArgumentList.Add(target);

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return false;
            }

            cancellationToken.ThrowIfCancellationRequested();
            var waitTask = process.WaitForExitAsync(cancellationToken);
            var completedTask = await Task.WhenAny(waitTask, Task.Delay(1800, cancellationToken));
            if (completedTask != waitTask)
            {
                process.Kill(true);
                return false;
            }

            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static string BuildMessage(ConnectionState intranetState, ConnectionState internetState)
    {
        return (intranetState, internetState) switch
        {
            (ConnectionState.Normal, ConnectionState.Normal) => "检测到双网连通",
            (ConnectionState.Normal, _) => "内网正常，外网异常",
            (_, ConnectionState.Normal) => "外网正常，内网异常",
            _ => "内网和外网检测异常"
        };
    }
}
