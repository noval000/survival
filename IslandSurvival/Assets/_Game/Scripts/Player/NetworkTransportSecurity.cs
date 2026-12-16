using System;
using System.IO;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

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

        internal static bool TryConfigureClient(UnityTransport transport, out string error)
        {
            error = null;
            if (!transport)
            {
                error = "Сетевой транспорт не создан.";
                return false;
            }

            var ca = Resources.Load<TextAsset>(ClientCaResource);
            if (!ca || !HasCertificatePem(ca.text))
            {
                error = "Не настроен сертификат доверия игрового сервера.";
                return false;
            }

            try
            {
                transport.SetClientSecrets(ServerCommonName, ca.text);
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
