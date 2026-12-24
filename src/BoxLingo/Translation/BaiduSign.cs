using System.Security.Cryptography;
using System.Text;

namespace BoxLingo.Translation;

public static class BaiduSign
{
    /// <summary>百度翻译签名：MD5(appid + q + salt + 密钥)。</summary>
    public static string Compute(string appId, string query, string salt, string secretKey)
    {
        var raw = appId + query + salt + secretKey;
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
