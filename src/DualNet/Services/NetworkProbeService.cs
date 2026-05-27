using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using DualNet.Models;

namespace DualNet.Services;

public sealed class NetworkProbeService
{
    public async Task<NetworkProbeResult> ProbeAsync(string target, string sourceIp, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return Failed("未配置", "未配置检测目标");
        }

        var normalizedTarget = target.Trim();
        if (!ConnectionTargetHelper.IsSupportedTargetFormat(normalizedTarget, out var formatMessage))
        {
            return Failed("格式", formatMessage);
        }

        if (ConnectionTargetHelper.IsHttpTarget(normalizedTarget))
        {
            return await ProbeHttpAsync(normalizedTarget, sourceIp, cancellationToken);
        }

        if (ConnectionTargetHelper.TryCreateTcpEndpoint(normalizedTarget, out var tcpHost, out var tcpPort))
        {
            return await ProbeTcpAsync(tcpHost, tcpPort, sourceIp, cancellationToken);
        }

        if (!IPAddress.TryParse(normalizedTarget, out _))
        {
            return await ProbeHttpAsync(normalizedTarget, sourceIp, cancellationToken);
        }

        return await ProbePingAsync(normalizedTarget, sourceIp, cancellationToken);
    }

    private static async Task<NetworkProbeResult> ProbeHttpAsync(string target, string sourceIp, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var errors = new List<string>();
        foreach (var candidate in ConnectionTargetHelper.CreateHttpCandidates(target))
        {
            var result = await TryRequestAsync(candidate, sourceIp, cancellationToken);
            if (result.IsSuccess)
            {
                stopwatch.Stop();
                return Succeeded("HTTP", stopwatch.ElapsedMilliseconds);
            }

            if (!string.IsNullOrWhiteSpace(result.FailureReason))
            {
                errors.Add($"{candidate.Scheme}://{candidate.Host}: {result.FailureReason}");
            }
        }

        stopwatch.Stop();
        return Failed("HTTP", errors.Count == 0 ? "HTTP 请求失败" : string.Join("；", errors), stopwatch.ElapsedMilliseconds);
    }

    private static async Task<NetworkProbeResult> TryRequestAsync(Uri uri, string sourceIp, CancellationToken cancellationToken)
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

            var getResult = await TryHttpMethodAsync(httpClient, HttpMethod.Get, uri, cancellationToken);
            if (getResult.IsSuccess)
            {
                return getResult;
            }

            var headResult = await TryHttpMethodAsync(httpClient, HttpMethod.Head, uri, cancellationToken);
            return headResult.IsSuccess ? headResult : Failed("HTTP", getResult.FailureReason);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return Failed("HTTP", exception.Message);
        }
    }

    private static async Task<NetworkProbeResult> TryHttpMethodAsync(HttpClient httpClient, HttpMethod method, Uri uri, CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));

            using var request = new HttpRequestMessage(method, uri);
            request.Headers.UserAgent.ParseAdd("DualNet/1.0");
            request.Headers.Accept.ParseAdd("*/*");

            using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            var code = (int)response.StatusCode;
            return code is >= 200 and < 500
                ? Succeeded("HTTP", 0)
                : Failed("HTTP", $"HTTP {(int)response.StatusCode}");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return Failed("HTTP", exception.Message);
        }
    }

    private static async Task<NetworkProbeResult> ProbeTcpAsync(string host, int port, string sourceIp, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            await using var stream = await ConnectSocketAsync(new DnsEndPoint(host, port), sourceIp, timeout.Token);
            stopwatch.Stop();
            return stream.CanWrite
                ? Succeeded("TCP", stopwatch.ElapsedMilliseconds)
                : Failed("TCP", "TCP 连接不可写", stopwatch.ElapsedMilliseconds);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return Failed("TCP", exception.Message, stopwatch.ElapsedMilliseconds);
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

    private static async Task<NetworkProbeResult> ProbePingAsync(string target, string sourceIp, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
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
                return Failed("Ping", "无法启动 ping.exe");
            }

            var waitTask = process.WaitForExitAsync(cancellationToken);
            var completedTask = await Task.WhenAny(waitTask, Task.Delay(1800, cancellationToken));
            if (completedTask != waitTask)
            {
                process.Kill(true);
                return Failed("Ping", "Ping 超时", stopwatch.ElapsedMilliseconds);
            }

            stopwatch.Stop();
            return process.ExitCode == 0
                ? Succeeded("Ping", stopwatch.ElapsedMilliseconds)
                : Failed("Ping", "Ping 无响应或被目标禁用", stopwatch.ElapsedMilliseconds);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return Failed("Ping", exception.Message, stopwatch.ElapsedMilliseconds);
        }
    }

    private static NetworkProbeResult Succeeded(string targetKind, long elapsedMilliseconds) =>
        new()
        {
            TargetKind = targetKind,
            IsSuccess = true,
            LatencyText = elapsedMilliseconds <= 0 ? "-" : $"{elapsedMilliseconds} ms"
        };

    private static NetworkProbeResult Failed(string targetKind, string failureReason, long elapsedMilliseconds = 0) =>
        new()
        {
            TargetKind = targetKind,
            IsSuccess = false,
            LatencyText = elapsedMilliseconds <= 0 ? "-" : $"{elapsedMilliseconds} ms",
            FailureReason = string.IsNullOrWhiteSpace(failureReason) ? "检测失败" : failureReason
        };
}
