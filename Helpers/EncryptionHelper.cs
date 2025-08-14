using System;
using System.Text;

public static class EncryptionHelper
{
    public static string Encrypt(string plainText)
    {
        var bytes = Encoding.UTF8.GetBytes(plainText);
        return Convert.ToBase64String(bytes);
    }

    public static string Decrypt(string encodedText)
    {
        var bytes = Convert.FromBase64String(encodedText);
        return Encoding.UTF8.GetString(bytes);
    }
}
