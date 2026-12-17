using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.Networking;

namespace IslandSurvival.Player
{
    internal static class NetworkTransportSecurity
    {
        internal const string ServerCommonName = "island39.local";
        private const string ClientCaResource = "Island39ServerCA";
        private const string CertificateBegin = "-----BEGIN CERTIFICATE-----";
        private const string CertificateEnd = "-----END CERTIFICATE-----";
        private const string PrivateKeyBegin = "-----BEGIN PRIVATE KEY-----";
        private const string RsaPrivateKeyBegin = "-----BEGIN RSA PRIVATE KEY-----";

        private sealed class ApiCertificateHandler : CertificateHandler
        {
            private readonly string expectedHost;
            private readonly byte[] trustedRootData;

            internal ApiCertificateHandler(string expectedHost, byte[] trustedRootData)
            {
                this.expectedHost = expectedHost;
                this.trustedRootData = trustedRootData;
            }

            protected override bool ValidateCertificate(byte[] certificateData)
            {
                if (certificateData == null || certificateData.Length == 0 || trustedRootData == null ||
                    trustedRootData.Length == 0) return false;
                try
                {
                    using (var leaf = new X509Certificate2(certificateData))
                    using (var trustedRoot = new X509Certificate2(trustedRootData))
                    using (var chain = new X509Chain())
                    {
                        if (!string.Equals(leaf.GetNameInfo(X509NameType.DnsName, false)?.TrimEnd('.'),
                                expectedHost, StringComparison.OrdinalIgnoreCase)) return false;

                        chain.ChainPolicy.ExtraStore.Add(trustedRoot);
                        chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
                        if (!chain.Build(leaf))
                        {
                            foreach (var status in chain.ChainStatus)
                                if (status.Status != X509ChainStatusFlags.UntrustedRoot) return false;
                        }

                        if (chain.ChainElements.Count < 2) return false;
                        string rootThumbprint = chain.ChainElements[chain.ChainElements.Count - 1].Certificate.Thumbprint;
                        if (!string.Equals(rootThumbprint, trustedRoot.Thumbprint, StringComparison.OrdinalIgnoreCase))
                            return false;

                        bool hasServerAuth = false;
                        foreach (X509Extension extension in leaf.Extensions)
                        {
                            if (!(extension is X509EnhancedKeyUsageExtension usage)) continue;
                            foreach (Oid purpose in usage.EnhancedKeyUsages)
                                if (purpose.Value == "1.3.6.1.5.5.7.3.1") hasServerAuth = true;
                            if (!hasServerAuth) return false;
                        }
                        return hasServerAuth && DateTime.UtcNow >= leaf.NotBefore.ToUniversalTime() &&
                               DateTime.UtcNow <= leaf.NotAfter.ToUniversalTime();
                    }
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        private sealed class RejectApiCertificateHandler : CertificateHandler
        {
            protected override bool ValidateCertificate(byte[] certificateData) => false;
        }

        internal static CertificateHandler CreateApiCertificateHandler(string url)
        {
            try
            {
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
                    string.IsNullOrEmpty(uri.Host)) return new RejectApiCertificateHandler();
                if (!TryLoadClientRootCertificate(Resources.Load<TextAsset>(ClientCaResource),
                        out var root, out _)) return new RejectApiCertificateHandler();
                byte[] rootData;
                using (root)
                {
                    rootData = root.RawData;
                }
                return new ApiCertificateHandler(uri.IdnHost.TrimEnd('.'), rootData);
            }
            catch (Exception)
            {
                return new RejectApiCertificateHandler();
            }
        }

        internal static bool TryConfigureClient(UnityTransport transport, out string error)
        {
            error = null;
            if (!transport)
            {
                error = "Сетевой транспорт не создан.";
                return false;
            }

            if (!TryLoadClientRootCertificate(Resources.Load<TextAsset>(ClientCaResource),
                    out var root, out string caError))
            {
                error = caError;
                return false;
            }

            try
            {
                using (root)
                {
                    transport.SetClientSecrets(ServerCommonName, PemEncode(root.RawData));
                }
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Не удалось настроить защищённый игровой транспорт: " + exception.GetType().Name);
                error = "Не удалось настроить защищённое соединение с игровым сервером.";
                return false;
            }
        }

        internal static bool TryConfigureServer(UnityTransport transport, out string error)
        {
            error = null;
            if (!transport)
            {
                error = "Сетевой транспорт не создан.";
                return false;
            }

            string certificatePath = Environment.GetEnvironmentVariable("ISLAND39_SERVER_CERTIFICATE_FILE");
            string privateKeyPath = Environment.GetEnvironmentVariable("ISLAND39_SERVER_PRIVATE_KEY_FILE");
            if (string.IsNullOrWhiteSpace(certificatePath) || string.IsNullOrWhiteSpace(privateKeyPath))
            {
                error = "Не заданы пути к сертификату и закрытому ключу игрового сервера.";
                return false;
            }

            try
            {
                string certificate = File.ReadAllText(certificatePath);
                string privateKey = File.ReadAllText(privateKeyPath);
                if (!HasCertificatePem(certificate) || !HasPrivateKeyPem(privateKey))
                {
                    error = "Файлы сертификата игрового сервера имеют неверный формат PEM.";
                    return false;
                }

                transport.SetServerSecrets(certificate, privateKey);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Не удалось загрузить сертификаты игрового сервера: " + exception.GetType().Name);
                error = "Не удалось загрузить сертификат игрового сервера из внешних файлов.";
                return false;
            }
        }

        internal static bool HasCertificatePem(string value) =>
            !string.IsNullOrWhiteSpace(value) &&
            value.Contains(CertificateBegin) && value.Contains(CertificateEnd) &&
            value.IndexOf(CertificateBegin, StringComparison.Ordinal) <
            value.IndexOf(CertificateEnd, StringComparison.Ordinal);

        internal static bool HasPrivateKeyPem(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || !value.Contains("-----END ") || !value.Contains("PRIVATE KEY-----"))
                return false;
            return HasPrivateKeyBlock(value, PrivateKeyBegin) || HasPrivateKeyBlock(value, RsaPrivateKeyBegin);
        }

        internal static bool TryValidateClientCaResource(out string error)
        {
            bool valid = TryLoadClientRootCertificate(Resources.Load<TextAsset>(ClientCaResource),
                out var root, out error);
            if (root != null) root.Dispose();
            return valid;
        }

        private static bool TryLoadClientRootCertificate(TextAsset asset, out X509Certificate2 certificate,
            out string error)
        {
            certificate = null;
            error = null;
            if (!asset)
            {
                error = "Не найден публичный CA-файл Resources/Island39ServerCA.txt. Добавьте сертификат центра сертификации в клиентский проект.";
                return false;
            }

            string pem = asset.text;
            if (!HasCertificatePem(pem) || pem.IndexOf(CertificateBegin, CertificateBegin.Length,
                    StringComparison.Ordinal) >= 0 || pem.IndexOf("PRIVATE KEY", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                error = "Ресурс Island39ServerCA должен содержать один публичный сертификат PEM без закрытого ключа.";
                return false;
            }

            try
            {
                string encoded = pem.Replace(CertificateBegin, string.Empty)
                    .Replace(CertificateEnd, string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty)
                    .Replace(" ", string.Empty).Replace("\t", string.Empty);
                var parsed = new X509Certificate2(Convert.FromBase64String(encoded));
                bool isCertificateAuthority = false;
                bool canSignCertificates = false;
                bool keyUsagePresent = false;
                foreach (X509Extension extension in parsed.Extensions)
                {
                    if (extension is X509BasicConstraintsExtension constraints && constraints.CertificateAuthority)
                        isCertificateAuthority = true;
                    if (extension is X509KeyUsageExtension usage)
                    {
                        keyUsagePresent = true;
                        canSignCertificates = (usage.KeyUsages & X509KeyUsageFlags.KeyCertSign) != 0;
                    }
                }

                DateTime now = DateTime.UtcNow;
                if (!isCertificateAuthority || !keyUsagePresent || !canSignCertificates ||
                    now < parsed.NotBefore.ToUniversalTime() || now > parsed.NotAfter.ToUniversalTime())
                {
                    parsed.Dispose();
                    error = "Публичный CA должен быть действующим, иметь Basic Constraints CA:TRUE и Key Usage keyCertSign.";
                    return false;
                }

                certificate = parsed;
                return true;
            }
            catch (Exception)
            {
                error = "Публичный CA в Resources/Island39ServerCA.txt не удалось разобрать как X.509 сертификат.";
                return false;
            }
        }

        private static string PemEncode(byte[] certificateData)
        {
            string encoded = Convert.ToBase64String(certificateData, Base64FormattingOptions.InsertLineBreaks);
            return CertificateBegin + "\n" + encoded + "\n" + CertificateEnd;
        }

        private static bool HasPrivateKeyBlock(string value, string begin)
        {
            int start = value.IndexOf(begin, StringComparison.Ordinal);
            if (start < 0) return false;
            string endMarker = begin.Replace("BEGIN", "END");
            int end = value.IndexOf(endMarker, start + begin.Length, StringComparison.Ordinal);
            return end > start + begin.Length;
        }

#if UNITY_EDITOR
        internal static void CheckPemValidation()
        {
            const string certificate = "-----BEGIN CERTIFICATE-----\nAQID\n-----END CERTIFICATE-----";
            const string privateKey = "-----BEGIN PRIVATE KEY-----\nAQID\n-----END PRIVATE KEY-----";
            const string rsaPrivateKey = "-----BEGIN RSA PRIVATE KEY-----\nAQID\n-----END RSA PRIVATE KEY-----";
            if (!HasCertificatePem(certificate) || HasCertificatePem("-----BEGIN PRIVATE KEY-----\nx\n-----END PRIVATE KEY-----") ||
                HasCertificatePem("-----END CERTIFICATE-----\nx\n-----BEGIN CERTIFICATE-----") ||
                !HasPrivateKeyPem(privateKey) || !HasPrivateKeyPem(rsaPrivateKey) ||
                HasPrivateKeyPem(certificate) || HasPrivateKeyPem("-----BEGIN PRIVATE KEY-----\nx\n-----END CERTIFICATE-----"))
                throw new InvalidOperationException("Проверка формата PEM сертификатов UTP");
        }
#endif
    }
}
