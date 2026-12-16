using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Embarance.Security;

/// <summary>
/// The certificate that signs and encrypts tokens. It must survive container recreation, otherwise every issued token
/// stops working, so it lives in the mounted keys directory. The first start of a new server creates it; an operator
/// can instead place a certificate from their own PKI at the same path.
/// </summary>
public static class SigningCertificateFile
{
    private const string Subject = "CN=Embarance Token Signing";
    private static readonly TimeSpan Validity = TimeSpan.FromDays(3 * 365);

    public static void EnsureExists(string path, string passphrase)
    {
        if (string.IsNullOrWhiteSpace(passphrase))
        {
            throw new InvalidOperationException("AuthServer:CertificatePassPhrase must be set when the development certificate is off.");
        }

        if (File.Exists(path))
        {
            return;
        }

        using var key = RSA.Create(3072);
        var request = new CertificateRequest(Subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, critical: true));

        var now = DateTimeOffset.UtcNow;
        using var certificate = request.CreateSelfSigned(now.AddMinutes(-5), now.Add(Validity));

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporaryPath = path + ".tmp";
        File.WriteAllBytes(temporaryPath, certificate.Export(X509ContentType.Pfx, passphrase));
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(temporaryPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        File.Move(temporaryPath, path);
    }
}
