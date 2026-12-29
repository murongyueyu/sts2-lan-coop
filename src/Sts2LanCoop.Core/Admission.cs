using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sts2LanCoop.Core;

public sealed record PeerCapabilities
{
    public string Platform { get; init; } = "";
    public int ReloadVersion { get; init; }
    public int RunStateVersion { get; init; }
    public bool CanReload => ReloadVersion == 3 && Platform is "Windows" or "Android";
}

public sealed record AdmissionMessage
{
    public int Protocol { get; init; } = 6;
    public PeerCapabilities Capabilities { get; init; } = new();
    public string Operation { get; init; } = "info";
    public string Error { get; init; } = "";
    public string Session { get; init; } = "";
    public string Token { get; init; } = "";
    public string Revision { get; init; } = "";
    public string Name { get; init; } = "";
    public bool Resume { get; init; }
    public bool Running { get; init; }
    public bool RequiresRunState { get; init; }
    public int Count { get; init; }
    public int Act { get; init; }
    public int Floor { get; init; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public ulong Person { get; init; }
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)]
    public ulong Slot { get; init; }
    public List<SlotSummary> Slots { get; init; } = [];
    public Dictionary<string, string> Names { get; init; } = [];
    public List<string> Occupied { get; init; } = [];
    public List<string> NativeMessages { get; init; } = [];
}

public readonly record struct HandshakeClaim(ulong NetId, string Token, int MagicOffset, int ExtraBeforeMagic, int ExtraAfterToken);

public static class AdmissionWire
{
    public const int NativeHandshakeLength = 9;
    public const int ClaimTokenLength = 64;
    public const int MaxHandshakePacketLength = 4096;
    public static readonly byte[] Magic = [0xF3, 0x53, 0x4C, 0x32];
    public static bool IsControl(byte[] data) => data.AsSpan().StartsWith(Magic);
    public static byte[] Encode(AdmissionMessage message)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(message);
        if (json.Length > 512 * 1024) throw new InvalidDataException("角色资料超过传输上限。");
        return [.. Magic, .. json];
    }
    public static AdmissionMessage Decode(byte[] data)
    {
        if (!IsControl(data) || data.Length > 512 * 1024 + 4) throw new InvalidDataException("无效的联机控制报文。");
        var message = JsonSerializer.Deserialize<AdmissionMessage>(data.AsSpan(4)) ?? throw new InvalidDataException("控制报文为空。");
        if (message.Protocol != 6) throw new InvalidDataException("联机协议版本不同，请所有玩家统一安装0.8.0-alpha.9或更新的同版Mod。");
        return message;
    }

    public static HandshakeClaim ParseHandshakeClaim(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < NativeHandshakeLength || packet[0] != 0)
            throw new InvalidDataException("无效的握手请求报文。");
        if (packet.Length > MaxHandshakePacketLength)
            throw new InvalidDataException("握手请求报文过长，已拒绝连接。");
        var tail = packet[NativeHandshakeLength..];
        var (magicCount, firstRelOffset) = FindMagicOccurrences(tail);
        if (magicCount == 0)
            throw new InvalidDataException("握手请求缺少联机准入令牌：请确认所有玩家使用同版 LAN Co-op Mod；如使用社区启动器，请检查其本地联机补丁是否改写或截断了握手包。");
        if (magicCount > 1)
            throw new InvalidDataException("握手请求包含重复的联机准入标识，已拒绝；请检查是否叠加了冲突的联机补丁或启动器本地联机补丁。");
        var magicOffset = NativeHandshakeLength + firstRelOffset;
        var tokenStart = magicOffset + Magic.Length;
        if (packet.Length - tokenStart < ClaimTokenLength)
            throw new InvalidDataException("握手请求的联机准入令牌不完整；请确认 Mod 版本一致，并检查启动器本地联机补丁是否截断了握手包。");
        var tokenBytes = packet.Slice(tokenStart, ClaimTokenLength);
        foreach (var b in tokenBytes)
        {
            if (!char.IsAsciiHexDigit((char)b))
                throw new InvalidDataException("握手请求的联机准入令牌格式损坏；请确认 Mod 版本一致，并检查启动器本地联机补丁是否改写了握手包。");
        }
        var netId = BinaryPrimitives.ReadUInt64BigEndian(packet.Slice(1, 8));
        var token = Encoding.ASCII.GetString(tokenBytes);
        return new HandshakeClaim(netId, token, magicOffset, magicOffset - NativeHandshakeLength, packet.Length - (tokenStart + ClaimTokenLength));
    }

    // Always redact claim tokens across every handshake packet length or layout.
    public static string DescribePacketForLog(ReadOnlySpan<byte> packet)
    {
        if (packet.Length == 0) return "len=0";
        if (packet[0] != 0)
            return $"type={packet[0]}, len={packet.Length}, prefix={Convert.ToHexString(packet[..Math.Min(packet.Length, 16)])}";
        var headLen = Math.Min(packet.Length, NativeHandshakeLength);
        var headHex = Convert.ToHexString(packet[..headLen]);
        if (packet.Length < NativeHandshakeLength)
            return $"type=0, len={packet.Length}, head={headHex}";
        var netId = BinaryPrimitives.ReadUInt64BigEndian(packet.Slice(1, 8));
        var (magicCount, firstRelOffset) = FindMagicOccurrences(packet[NativeHandshakeLength..]);
        if (magicCount == 0)
            return $"type=0, len={packet.Length}, netId={netId}, head9={headHex}, magic=none";
        if (magicCount > 1)
            return $"type=0, len={packet.Length}, netId={netId}, head9={headHex}, magicCount={magicCount}, firstMagicOffset={NativeHandshakeLength + firstRelOffset}";
        var magicOffset = NativeHandshakeLength + firstRelOffset;
        var extraBefore = magicOffset - NativeHandshakeLength;
        var afterMagic = packet.Length - (magicOffset + Magic.Length);
        if (extraBefore > 0)
        {
            var extPreview = Convert.ToHexString(packet.Slice(NativeHandshakeLength, Math.Min(extraBefore, 16)));
            return $"type=0, len={packet.Length}, netId={netId}, head9={headHex}, magicOffset={magicOffset}, extraBefore={extraBefore}({extPreview}), afterMagic={afterMagic}";
        }
        return $"type=0, len={packet.Length}, netId={netId}, head9={headHex}, magicOffset={magicOffset}, extraBefore=0, afterMagic={afterMagic}";
    }

    private static (int Count, int FirstOffset) FindMagicOccurrences(ReadOnlySpan<byte> span)
    {
        var count = 0;
        var first = -1;
        var cursor = 0;
        while (cursor <= span.Length - Magic.Length)
        {
            var found = span[cursor..].IndexOf(Magic);
            if (found < 0) break;
            var offset = cursor + found;
            if (first < 0) first = offset;
            count++;
            cursor = offset + 1;
        }
        return (count, first);
    }
}

public sealed class SlotReservations(Func<DateTimeOffset>? clock = null)
{
    private readonly Dictionary<string, Grant> _grants = [];
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);
    public sealed record Grant(string Token, ulong Person, ulong Slot, string Name, DateTimeOffset Expires)
    {
        public PeerCapabilities Capabilities { get; init; } = new();
    }
    public void Expire()
    { foreach (var key in _grants.Where(p => p.Value.Expires <= _clock()).Select(p => p.Key).ToArray()) _grants.Remove(key); }
    public Grant Reserve(ulong person, ulong slot, string name, IEnumerable<ulong> occupied, PeerCapabilities? capabilities = null)
    {
        Expire();
        name = name.Trim();
        if (person <= 3000 || slot == 1 || name.Length is 0 or > 24 || name.Any(char.IsControl))
            throw new InvalidDataException("身份、昵称或角色槽位无效。");
        if (occupied.Contains(slot) || _grants.Values.Any(g => g.Slot == slot && g.Person != person))
            throw new InvalidOperationException("该角色已被其他人认领，请刷新。");
        foreach (var key in _grants.Where(p => p.Value.Person == person).Select(p => p.Key).ToArray()) _grants.Remove(key);
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        return _grants[token] = new Grant(token, person, slot, name, _clock().AddSeconds(30)) { Capabilities = capabilities ?? new() };
    }
    public Grant Consume(string token, ulong slot)
    {
        Expire();
        if (!_grants.TryGetValue(token, out var grant) || grant.Slot != slot)
            throw new InvalidOperationException("角色预留已过期或不属于此连接，请重新选择。");
        _grants.Remove(token);
        return grant;
    }
    public IEnumerable<ulong> ReservedSlots { get { Expire(); return _grants.Values.Select(g => g.Slot).ToArray(); } }
}
