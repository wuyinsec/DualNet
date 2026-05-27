using System.Net;

namespace DualNet.Services;

public static class ConnectionTargetHelper
{
    public static bool IsSupportedTargetFormat(string? target, out string message)
    {
        message = string.Empty;
        if (string.IsNullOrWhiteSpace(target))
        {
            return true;
        }

        var normalizedTarget = target.Trim();
        if (normalizedTarget.Any(char.IsWhiteSpace))
        {
            message = "检测目标不能包含空格";
            return false;
        }

        if (IsHttpTarget(normalizedTarget) ||
            TryCreateTcpEndpoint(normalizedTarget, out _, out _) ||
            IsValidDomainOrUrlPath(normalizedTarget))
        {
            return true;
        }

        if (IPAddress.TryParse(normalizedTarget, out var address))
        {
            if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                return true;
            }

            message = "检测目标暂不支持 IPv6，请填写 URL、域名、IPv4 或 IP:端口";
            return false;
        }

        message = "检测目标格式无效，请填写 URL、域名、IP:端口、tcp://IP:端口 或 IPv4";
        return false;
    }

    public static bool IsHttpTarget(string target)
    {
        return Uri.TryCreate(target, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
            !string.IsNullOrWhiteSpace(uri.Host);
    }

    public static IReadOnlyList<Uri> CreateHttpCandidates(string target)
    {
        if (Uri.TryCreate(target, UriKind.Absolute, out var absoluteUri) &&
            (absoluteUri.Scheme == Uri.UriSchemeHttp || absoluteUri.Scheme == Uri.UriSchemeHttps))
        {
            return [absoluteUri];
        }

        var candidates = new List<Uri>();
        if (Uri.TryCreate($"https://{target}", UriKind.Absolute, out var httpsUri))
        {
            candidates.Add(httpsUri);
        }

        if (Uri.TryCreate($"http://{target}", UriKind.Absolute, out var httpUri))
        {
            candidates.Add(httpUri);
        }

        return candidates;
    }

    public static bool TryCreateTcpEndpoint(string target, out string host, out int port)
    {
        host = string.Empty;
        port = 0;

        var normalizedTarget = target.StartsWith("tcp://", StringComparison.OrdinalIgnoreCase)
            ? target
            : $"tcp://{target}";

        if (!Uri.TryCreate(normalizedTarget, UriKind.Absolute, out var uri) ||
            !string.Equals(uri.Scheme, "tcp", StringComparison.OrdinalIgnoreCase) ||
            uri.Port <= 0 ||
            string.IsNullOrWhiteSpace(uri.Host))
        {
            return false;
        }

        host = uri.Host;
        port = uri.Port;
        return true;
    }

    private static bool IsValidDomainOrUrlPath(string target)
    {
        if (target.Contains("://", StringComparison.Ordinal))
        {
            return false;
        }

        if (target.Contains(':', StringComparison.Ordinal))
        {
            return false;
        }

        return Uri.TryCreate($"https://{target}", UriKind.Absolute, out var uri) &&
            !string.IsNullOrWhiteSpace(uri.Host) &&
            Uri.CheckHostName(uri.Host) != UriHostNameType.Unknown;
    }
}
