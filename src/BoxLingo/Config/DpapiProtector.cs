using System.Security.Cryptography;
using System.Text;

namespace BoxLingo.Config;

/// <summary>
/// 使用 Windows DPAPI（当前用户作用域）加密/解密敏感配置，如翻译密钥。
/// </summary>
public static class DpapiProtector
{
    public static string Protect(string plaintext)
    {
        if (string.IsNullOrEmpty(plaintext))
            return "";

        var bytes = Encoding.UTF8.GetBytes(plaintext);
        var encrypted = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(encrypted);
    }

    public static string Unprotect(string encrypted)
    {
        if (string.IsNullOrEmpty(encrypted))
            return "";

        try
        {
            var bytes = Convert.FromBase64String(encrypted);
            var decrypted = ProtectedData.Unprotect(bytes, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(decrypted);
        }
        catch
        {
            return encrypted; // 兼容明文存储
        }
    }
}
