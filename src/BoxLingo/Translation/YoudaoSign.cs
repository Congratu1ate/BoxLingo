using System.Security.Cryptography;
using System.Text;

namespace BoxLingo.Translation;

public static class YoudaoSign
{
    /// <summary>有道 v3 签名的输入截断：长度 ≤ 20 原样返回，否则取前 10 + 长度 + 后 10。</summary>
    public static string Truncate(string q)
    {
        if (string.IsNullOrEmpty(q))
            return q;

        var size = q.Length;
        return size <= 20 ? q : q[..10] + size + q[^10..];
    }

    /// <summary>有道 v3 签名：sha256(appKey + truncate(q) + salt + curtime + appSecret)。</summary>
    public static string Compute(string appKey, string query, string salt, string curtime, string appSecret)
    {
        var signStr = appKey + Truncate(query) + salt + curtime + appSecret;
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(signStr));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
