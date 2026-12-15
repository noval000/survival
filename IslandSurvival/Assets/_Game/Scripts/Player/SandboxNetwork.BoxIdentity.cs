using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed partial class SandboxNetwork
    {
        private const int KeyBytes = 256;
        private const int NonceBytes = 32;
        private const string OwnerPrefix = "lan-box-v1:";
        private readonly Dictionary<ulong, byte[]> challenges = new();
        private readonly Dictionary<ulong, string> verifiedOwners = new();
        private readonly Dictionary<ulong, MessageBudget> identityBudgets = new();
        private Task<byte[]> pendingProof;
        private float nextHello;
        private bool awaitingChallenge;
        private string expectedOwner;
        internal string VerifiedBoxOwner { get; private set; }

        private void ForgetIdentity(ulong id)
        {
            challenges.Remove(id);
            verifiedOwners.Remove(id);
            identityBudgets.Remove(id);
        }

        private void ResetBoxIdentity()
        {
            challenges.Clear();
            verifiedOwners.Clear();
            identityBudgets.Clear();
            pendingProof = null;
            nextHello = 0;
            awaitingChallenge = false;
            VerifiedBoxOwner = expectedOwner = null;
        }

        private static byte[] SigningData(byte[] nonce)
        {
            var prefix = System.Text.Encoding.ASCII.GetBytes("IslandSurvival/box-owner/v1/");
            var data = new byte[prefix.Length + NonceBytes];
            prefix.CopyTo(data, 0);
            nonce.CopyTo(data, prefix.Length);
            return data;
        }

        private static string Fingerprint(byte[] proof)
        {
            using var hash = SHA256.Create();
            return OwnerPrefix + Convert.ToBase64String(hash.ComputeHash(proof, 0, KeyBytes));
        }

        // Run key creation and signing off the Unity thread. Never replace a damaged key.
        private static byte[] CreateProof(string path, byte[] nonce)
        {
            using var rsa = new RSACryptoServiceProvider(2048) { PersistKeyInCsp = false };
            if (!File.Exists(path))
            {
                string temporary = path + "." + Guid.NewGuid().ToString("N");
                try
                {
                    File.WriteAllBytes(temporary, rsa.ExportCspBlob(true));
                    File.Move(temporary, path);
                }
                finally { File.Delete(temporary); }
            }
            if (new FileInfo(path).Length > 4096) throw new InvalidDataException();
            rsa.ImportCspBlob(File.ReadAllBytes(path));
            var key = rsa.ExportParameters(false);
            if (key.Modulus.Length != KeyBytes || Convert.ToBase64String(key.Exponent) != "AQAB")
                throw new InvalidDataException();
            var proof = new byte[KeyBytes * 2];
            key.Modulus.CopyTo(proof, 0);
            rsa.SignData(SigningData(nonce), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
                .CopyTo(proof, KeyBytes);
            return proof;
        }

        private byte[] Challenge(ulong sender)
        {
            var nonce = new byte[NonceBytes];
            using var random = RandomNumberGenerator.Create();
            random.GetBytes(nonce);
            challenges[sender] = nonce;
            return nonce;
        }

        private bool BindOwner(ulong sender, byte[] proof)
        {
            if (!challenges.TryGetValue(sender, out var nonce)) return false;
            challenges.Remove(sender);
            if (verifiedOwners.ContainsKey(sender) || proof.Length != KeyBytes * 2 ||
                proof[0] < 128 || (proof[KeyBytes - 1] & 1) == 0) return false;
            var modulus = new byte[KeyBytes];
            var signature = new byte[KeyBytes];
            Array.Copy(proof, modulus, KeyBytes);
            Array.Copy(proof, KeyBytes, signature, 0, KeyBytes);
            try
            {
                using var rsa = RSA.Create();
                rsa.ImportParameters(new RSAParameters { Modulus = modulus, Exponent = new byte[] { 1, 0, 1 } });
                if (!rsa.VerifyData(SigningData(nonce), signature, HashAlgorithmName.SHA256,
                    RSASignaturePadding.Pkcs1)) return false;
            }
            catch (CryptographicException) { return false; }
            catch (ArgumentException) { return false; }
            var owner = Fingerprint(proof);
            if (verifiedOwners.ContainsValue(owner)) return false;
            verifiedOwners.Add(sender, owner);
            return true;
        }

        private static byte[] ReadIdentity(FastBufferReader reader, int size)
        {
            var bytes = new byte[size];
            for (int i = 0; i < size; i++) reader.ReadValueSafe(out bytes[i]);
            return bytes;
        }

        private void SendIdentity(string message, ulong target, byte[] bytes)
        {
            using var writer = new FastBufferWriter(bytes.Length, Allocator.Temp);
            foreach (byte value in bytes) writer.WriteValueSafe(value);
            net.CustomMessagingManager.SendNamedMessage(message, target, writer, NetworkDelivery.ReliableSequenced);
        }

        private void TickBoxIdentity()
        {
            if (!stationInventory.HostSupportsIdentity || VerifiedBoxOwner != null) return;
            if (pendingProof != null)
            {
                if (!pendingProof.IsCompleted) return;
                var task = pendingProof;
                pendingProof = null;
                if (task.IsFaulted)
                {
                    _ = task.Exception;
                    nextHello = float.PositiveInfinity;
                    Debug.LogWarning("Не удалось прочитать или создать ключ владельца ящиков LAN");
                    return;
                }
                expectedOwner = Fingerprint(task.Result);
                nextHello = Time.unscaledTime + 10;
                SendIdentity("sandbox.boxProof1", NetworkManager.ServerClientId, task.Result);
            }
            else if (Time.unscaledTime >= nextHello)
            {
                nextHello = Time.unscaledTime + 10;
                awaitingChallenge = true;
                SendIdentity("sandbox.boxHello1", NetworkManager.ServerClientId, new byte[] { 1 });
            }
        }

        private void ReceiveHello(ulong sender, FastBufferReader reader)
        {
            if (!IsWorldChangeSender(sender) || reader.Length - reader.Position != 1 ||
                !SpendToken(identityBudgets, sender, Time.unscaledTimeAsDouble, 1, 0.2)) return;
            reader.ReadValueSafe(out byte version);
            if (version != 1) return;
            if (verifiedOwners.ContainsKey(sender)) ConfirmOwner(sender);
            else SendIdentity("sandbox.boxChallenge1", sender, Challenge(sender));
        }

        private void ReceiveChallenge(ulong sender, FastBufferReader reader)
        {
            if (!IsWorldSnapshotSender(sender) || !InitialSyncReady || !stationInventory ||
                !stationInventory.HostSupportsIdentity || pendingProof != null || VerifiedBoxOwner != null ||
                reader.Length - reader.Position != NonceBytes || !awaitingChallenge ||
                Time.unscaledTime >= nextHello) return;
            awaitingChallenge = false;
            var nonce = ReadIdentity(reader, NonceBytes);
            string path = stationInventory.BoxIdentityPath;
            pendingProof = Task.Run(() => CreateProof(path, nonce));
        }

        private void ReceiveProof(ulong sender, FastBufferReader reader)
        {
            if (!IsWorldChangeSender(sender) || !challenges.ContainsKey(sender) ||
                reader.Length - reader.Position != KeyBytes * 2) return;
            var proof = ReadIdentity(reader, KeyBytes * 2);
            if (BindOwner(sender, proof)) ConfirmOwner(sender);
        }

        private void ConfirmOwner(ulong sender) =>
            SendIdentity("sandbox.boxVerified1", sender,
                Convert.FromBase64String(verifiedOwners[sender].Substring(OwnerPrefix.Length)));

#if UNITY_EDITOR
        private void CheckBoxIdentity()
        {
            string path = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
            try
            {
                var proof = CreateProof(path, Challenge(1));
                var owner = Fingerprint(proof);
                if (!BindOwner(1, proof) || verifiedOwners[1] != owner ||
                    BindOwner(2, CreateProof(path, Challenge(2))))
                    throw new InvalidOperationException("Ошибка привязки владельца ящика");
                RemovePeer(1);
                Challenge(2);
                if (BindOwner(2, proof) || verifiedOwners.Count != 0)
                    throw new InvalidOperationException("Принята старая подпись");
                var other = CreateProof(path + ".other", Challenge(3));
                if (!BindOwner(3, other) || verifiedOwners[3] == owner)
                    throw new InvalidOperationException("Совпали владельцы разных профилей");
                var changed = CreateProof(path, Challenge(2));
                changed[KeyBytes] ^= 1;
                if (BindOwner(2, changed) || !BindOwner(2, CreateProof(path, Challenge(2))) ||
                    verifiedOwners[2] != owner)
                    throw new InvalidOperationException("Ошибка восстановления владельца ящика");
                ResetClientSync();
                if (verifiedOwners.Count != 0 || challenges.Count != 0)
                    throw new InvalidOperationException("Сохранена привязка прошлой сессии");
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".other");
            }
        }
#endif

        private void ReceiveVerified(ulong sender, FastBufferReader reader)
        {
            if (!IsWorldSnapshotSender(sender) || expectedOwner == null || reader.Length - reader.Position != 32) return;
            var digest = ReadIdentity(reader, 32);
            if (expectedOwner == OwnerPrefix + Convert.ToBase64String(digest)) VerifiedBoxOwner = expectedOwner;
        }
    }
}
