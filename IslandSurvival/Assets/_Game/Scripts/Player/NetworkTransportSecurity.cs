using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.Networking;

namespace IslandSurvival.Player
{
    internal static class NetworkTransportSecurity
    {
        // The build supplies the pair. A catalog response never changes the trust root.
        private static string configuredName;
        internal static string ServerCommonName
        {
            get
            {
                if (configuredName != null) return configuredName;
                var pinned = Resources.Load<TextAsset>("Island39OnlineHost");
                configuredName = pinned ? pinned.text.Trim().ToLowerInvariant() : "island39.local";
                return configuredName;
            }
        }
        private static string ClientCaResource => Resources.Load<TextAsset>("Island39OnlineHost")
            ? "Island39OnlineCA" : "Island39ServerCA";
        private const string CertificateBegin = "-----BEGIN CERTIFICATE-----";
        private const string CertificateEnd = "-----END CERTIFICATE-----";
        private const string PrivateKeyBegin = "-----BEGIN PRIVATE KEY-----";
        private const string RsaPrivateKeyBegin = "-----BEGIN RSA PRIVATE KEY-----";

        private sealed class ApiCertificateHandler : CertificateHandler
        {
            private readonly string expectedHost, leafPin;
            private readonly byte[] trustedRootData;

            internal ApiCertificateHandler(string expectedHost, byte[] trustedRootData, string leafPin)
            {
                this.expectedHost = expectedHost;
                this.leafPin = leafPin;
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
                        if (!HasExactDnsSubjectAlternativeName(leaf, expectedHost)) return false;

                        if (leafPin != null)
                        {
                            using var sha = SHA256.Create();
                            var fingerprint = BitConverter.ToString(sha.ComputeHash(leaf.RawData)).Replace("-", "");
                            if (!string.Equals(fingerprint, leafPin, StringComparison.OrdinalIgnoreCase)) return false;
                            // The offline LAN CA has no OCSP or CRL service. Require
                            // this exact deployed leaf as well as the CA and DNS SAN.
                            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                        }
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
                string pin = null;
                if (Resources.Load<TextAsset>("Island39OnlineHost"))
                {
                    var leaf = Resources.Load<TextAsset>("Island39OnlineLeaf");
                    if (!leaf || leaf.text.Trim().Length != 64) return new RejectApiCertificateHandler();
                    pin = leaf.text.Trim();
                }
                return new ApiCertificateHandler(uri.IdnHost.TrimEnd('.'), rootData, pin);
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
                    transport.UseEncryption = true;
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

                transport.UseEncryption = true;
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

        // The Common Name is not an endpoint identity. Require the exact DNS
        // name in Subject Alternative Name and reject wildcard/fallback matches.
        internal static bool HasExactDnsSubjectAlternativeName(X509Certificate2 certificate,
            string expectedHost)
        {
            if (certificate == null || string.IsNullOrWhiteSpace(expectedHost) ||
                expectedHost.IndexOf('*') >= 0 || expectedHost.IndexOf('.') < 0) return false;

            foreach (X509Extension extension in certificate.Extensions)
            {
                if (!string.Equals(extension.Oid?.Value, "2.5.29.17", StringComparison.Ordinal)) continue;
                return HasExactDnsSubjectAlternativeName(extension.RawData, expectedHost);
            }
            return false;
        }

        internal static bool HasExactDnsSubjectAlternativeName(byte[] der, string expectedHost)
        {
            if (der == null || string.IsNullOrWhiteSpace(expectedHost) ||
                expectedHost.IndexOf('*') >= 0 || expectedHost.IndexOf('.') < 0) return false;

            int offset = 0;
            if (!TryReadDerElement(der, ref offset, out byte sequenceTag,
                    out int sequenceStart, out int sequenceLength) || sequenceTag != 0x30 || offset != der.Length)
                return false;

            int end = sequenceStart + sequenceLength;
            bool matched = false;
            offset = sequenceStart;
            while (offset < end)
            {
                if (!TryReadDerElement(der, ref offset, out byte tag, out int valueStart, out int valueLength) ||
                    offset > end || !IsGeneralNameTag(tag)) return false;
                if (tag != 0x82) continue; // GeneralName.dNSName, encoded as IA5String.

                var name = new StringBuilder(valueLength);
                for (int i = valueStart; i < valueStart + valueLength; i++)
                {
                    byte value = der[i];
                    if (value < 0x21 || value > 0x7e) return false;
                    name.Append((char)value);
                }
                if (string.Equals(name.ToString(), expectedHost, StringComparison.OrdinalIgnoreCase))
                    matched = true;
            }
            return offset == end && matched;
        }

        private static bool IsGeneralNameTag(byte tag) => tag == 0xa0 || tag == 0x81 || tag == 0x82 ||
            tag == 0xa3 || tag == 0xa4 || tag == 0xa5 || tag == 0x86 || tag == 0x87 || tag == 0x88;

        private static bool TryReadDerElement(byte[] data, ref int offset, out byte tag,
            out int contentStart, out int contentLength)
        {
            tag = 0;
            contentStart = 0;
            contentLength = 0;
            if (data == null || offset < 0 || offset > data.Length || data.Length - offset < 2) return false;
            tag = data[offset++];
            byte firstLength = data[offset++];
            if ((firstLength & 0x80) == 0)
            {
                contentLength = firstLength;
            }
            else
            {
                int lengthBytes = firstLength & 0x7f;
                if (lengthBytes == 0 || lengthBytes > 4 || data.Length - offset < lengthBytes ||
                    data[offset] == 0) return false;
                for (int i = 0; i < lengthBytes; i++)
                {
                    if (contentLength > (int.MaxValue >> 8)) return false;
                    contentLength = (contentLength << 8) | data[offset++];
                }
                if (contentLength < 128) return false; // DER requires short form for these lengths.
            }
            if (contentLength < 0 || contentLength > data.Length - offset) return false;
            contentStart = offset;
            offset += contentLength;
            return true;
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

            byte[] exactDnsSan = { 0x30, 0x10, 0x82, 0x0e,
                (byte)'i', (byte)'s', (byte)'l', (byte)'a', (byte)'n', (byte)'d', (byte)'3', (byte)'9',
                (byte)'.', (byte)'l', (byte)'o', (byte)'c', (byte)'a', (byte)'l' };
            byte[] wrongDnsSan = { 0x30, 0x12, 0x82, 0x10,
                (byte)'x', (byte)'.', (byte)'i', (byte)'s', (byte)'l', (byte)'a', (byte)'n', (byte)'d',
                (byte)'3', (byte)'9', (byte)'.', (byte)'l', (byte)'o', (byte)'c', (byte)'a', (byte)'l' };
            byte[] wildcardDnsSan = { 0x30, 0x12, 0x82, 0x10,
                (byte)'*', (byte)'.', (byte)'i', (byte)'s', (byte)'l', (byte)'a', (byte)'n', (byte)'d',
                (byte)'3', (byte)'9', (byte)'.', (byte)'l', (byte)'o', (byte)'c', (byte)'a', (byte)'l' };
            if (!HasExactDnsSubjectAlternativeName(exactDnsSan, "island39.local") ||
                !HasExactDnsSubjectAlternativeName(exactDnsSan, "ISLAND39.LOCAL") ||
                HasExactDnsSubjectAlternativeName(wrongDnsSan, "island39.local") ||
                HasExactDnsSubjectAlternativeName(wildcardDnsSan, "island39.local") ||
                HasExactDnsSubjectAlternativeName(exactDnsSan, "other.local") ||
                HasExactDnsSubjectAlternativeName(new byte[] { 0x30, 0x81, 0x01, 0x00 }, "island39.local") ||
                HasExactDnsSubjectAlternativeName(new byte[] { 0x30, 0x03, 0x82, 0x01, 0x61 }, "island39.local"))
                throw new InvalidOperationException("Проверка точного DNS Subject Alternative Name сертификата API");
        }
#endif
    }
}
