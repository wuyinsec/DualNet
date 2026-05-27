using System.Net;
using System.Globalization;

namespace DualNet.Services;

public static class NetworkAddressHelper
{
    public static bool TryCreateCidr(string ipAddress, string subnetMask, out string cidr)
    {
        cidr = string.Empty;
        if (!IPAddress.TryParse(ipAddress, out var ip) || !IPAddress.TryParse(subnetMask, out var mask))
        {
            return false;
        }

        var ipBytes = ip.GetAddressBytes();
        var maskBytes = mask.GetAddressBytes();
        if (ipBytes.Length != 4 || maskBytes.Length != 4)
        {
            return false;
        }

        var maskValue = ToUInt32(maskBytes);
        if (!IsContiguousMask(maskValue))
        {
            return false;
        }

        var networkValue = ToUInt32(ipBytes) & maskValue;
        cidr = $"{ToIpString(networkValue)}/{CountPrefix(maskValue)}";
        return true;
    }

    public static bool TryNormalizeCidr(string cidr, out string normalized, out string message)
    {
        normalized = string.Empty;
        message = string.Empty;
        if (!TryParseCidr(cidr, out var destination, out _, out var prefixLength, out message))
        {
            return false;
        }

        normalized = $"{destination}/{prefixLength}";
        return true;
    }

    public static bool TryParseCidr(string cidr, out string destination, out string mask, out int prefixLength, out string message)
    {
        destination = string.Empty;
        mask = string.Empty;
        prefixLength = 0;
        message = string.Empty;

        var parts = cidr.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
        {
            message = "请使用 CIDR 格式，例如 192.168.10.0/24";
            return false;
        }

        if (!IPAddress.TryParse(parts[0], out var ipAddress))
        {
            message = "网段地址不是有效 IPv4";
            return false;
        }

        var addressBytes = ipAddress.GetAddressBytes();
        if (addressBytes.Length != 4)
        {
            message = "暂不支持 IPv6 网段";
            return false;
        }

        if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out prefixLength) || prefixLength is < 0 or > 32)
        {
            message = "前缀长度必须是 0 到 32";
            return false;
        }

        var maskValue = prefixLength == 0 ? 0u : uint.MaxValue << (32 - prefixLength);
        var networkValue = ToUInt32(addressBytes) & maskValue;
        destination = ToIpString(networkValue);
        mask = ToIpString(maskValue);
        return true;
    }

    public static bool TryGetCidrRange(string cidr, out uint start, out uint end, out int prefixLength)
    {
        start = 0;
        end = 0;
        prefixLength = 0;
        if (!TryParseCidr(cidr, out var destination, out _, out prefixLength, out _))
        {
            return false;
        }

        var maskValue = prefixLength == 0 ? 0u : uint.MaxValue << (32 - prefixLength);
        var networkValue = ToUInt32(IPAddress.Parse(destination).GetAddressBytes());
        start = networkValue;
        end = start | ~maskValue;
        return true;
    }

    public static bool IsIpInCidr(IPAddress address, string cidr)
    {
        if (address.GetAddressBytes().Length != 4 ||
            !TryParseCidr(cidr, out var destination, out _, out var prefixLength, out _))
        {
            return false;
        }

        var mask = prefixLength == 0 ? 0u : uint.MaxValue << (32 - prefixLength);
        return (ToUInt32(address.GetAddressBytes()) & mask) == (ToUInt32(IPAddress.Parse(destination).GetAddressBytes()) & mask);
    }

    public static bool IsPrivateCidr(string cidr)
    {
        return TryGetCidrRange(cidr, out var start, out var end, out _) &&
            (RangeContains(start, end, "10.0.0.0/8") ||
             RangeContains(start, end, "172.16.0.0/12") ||
             RangeContains(start, end, "192.168.0.0/16") ||
             RangeContains(start, end, "169.254.0.0/16"));
    }

    private static bool RangeContains(uint start, uint end, string containerCidr)
    {
        if (!TryGetCidrRange(containerCidr, out var containerStart, out var containerEnd, out _))
        {
            return false;
        }

        return start >= containerStart && end <= containerEnd;
    }

    public static bool IsValidIpv4(string value)
    {
        return IPAddress.TryParse(value, out var address) && address.GetAddressBytes().Length == 4;
    }

    public static bool TryGetNetworkRange(string ipAddress, string subnetMask, out uint start, out uint end)
    {
        start = 0;
        end = 0;
        if (!IPAddress.TryParse(ipAddress, out var ip) || !IPAddress.TryParse(subnetMask, out var mask))
        {
            return false;
        }

        var ipBytes = ip.GetAddressBytes();
        var maskBytes = mask.GetAddressBytes();
        if (ipBytes.Length != 4 || maskBytes.Length != 4)
        {
            return false;
        }

        var maskValue = ToUInt32(maskBytes);
        if (!IsContiguousMask(maskValue))
        {
            return false;
        }

        start = ToUInt32(ipBytes) & maskValue;
        end = start | ~maskValue;
        return true;
    }

    public static bool AreRangesOverlapping(uint firstStart, uint firstEnd, uint secondStart, uint secondEnd)
    {
        return firstStart <= secondEnd && secondStart <= firstEnd;
    }

    private static bool IsContiguousMask(uint mask)
    {
        var inverted = ~mask;
        return (inverted & (inverted + 1)) == 0;
    }

    private static int CountPrefix(uint mask)
    {
        var count = 0;
        for (var bit = 31; bit >= 0; bit--)
        {
            if ((mask & (1u << bit)) == 0)
            {
                break;
            }

            count++;
        }

        return count;
    }

    private static uint ToUInt32(byte[] bytes)
    {
        return ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
    }

    private static string ToIpString(uint value)
    {
        return string.Join('.',
            (value >> 24) & 0xFF,
            (value >> 16) & 0xFF,
            (value >> 8) & 0xFF,
            value & 0xFF);
    }
}
