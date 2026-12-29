using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
        [SerializeField] private bool useDatabase;
        [SerializeField] private string databaseUrl = "http://127.0.0.1:8010";
        [SerializeField] private string databaseWorld = "test-island";
        [SerializeField] private string databasePlayer = "local-player";
        [SerializeField] private string databaseToken = "local-survival-test";
        private bool databaseReady, databaseBusy;
        private long databaseRevision;
        private bool TrackProfile => Authenticated &&
            (databaseWorld == "sandbox-01" || databaseWorld == "Island 39");
        private string profileAttempt, syncedPickups, syncedStations;
        private bool profileConflict;
        private long hostSequence, syncedHostSequence;
        private string hostReceipt;
        private bool Authenticated => !SandboxNetwork.OfflineSandbox && IslandSurvival.UI.LocalSession.Active;
        private string DatabaseEndpoint => Authenticated ? databaseUrl.TrimEnd('/') + "/v2/saves/" + UnityWebRequest.EscapeURL(databaseWorld) + "/player" : databaseUrl.TrimEnd('/') + "/v1/saves/" +
            UnityWebRequest.EscapeURL(databaseWorld) + "/" +
            UnityWebRequest.EscapeURL(databasePlayer) + "/player";

        [Serializable]
        private sealed class DatabaseSnapshot
        {
            public long revision;
            public SaveData payload;
        }

        [Serializable]
        private sealed class LegacyProfileMigrationResponse
        {
            public string status;
            public long revision;
        }

        [Serializable]
        private sealed class PickupList
        {
            public System.Collections.Generic.List<PickupTransaction> entries;
        }

        private static string PickupStamp(SaveData data)
        {
            if (data.pickups == null || data.pickups.Count == 0) return "empty";
            var json = JsonUtility.ToJson(new PickupList { entries = data.pickups });
            // Keep the v1 baseline for journals written before tool reservations.
            return Hash128.Compute(json.Replace(",\"reservedWear\":0}", "}")).ToString();
        }

        [Serializable]
        private sealed class StationSnapshot
        {
            public string scene;
            public StationRecord[] records;
        }

        private static string StationStamp(SaveData data)
        {
            if (data.stations == null || data.stations.Length == 0) return "empty";
            var snapshot = new StationSnapshot { scene = StationScene(data), records = data.stations };
            return Hash128.Compute(JsonUtility.ToJson(snapshot)).ToString();
        }

        // At the base revision the server must match the last acknowledged island.
        // Legacy saves without a baseline can only prove equality.
        private static bool MatchesStationBase(SaveData local, SaveData remote) =>
            StationStamp(remote) == (string.IsNullOrEmpty(local.syncedStations)
                ? StationStamp(local) : local.syncedStations);

        private static bool CanReplaceStations(SaveData local, SaveData remote)
        {
            string current = StationStamp(local);
            return current == local.syncedStations || current == StationStamp(remote);
        }

        // One attempt per base revision. A timeout can leave any retry of this
        // revision on the server while later receipts already exist on disk.
        private void StampProfile(SaveData data)
        {
            profileAttempt ??= Guid.NewGuid().ToString("N");
            data.syncBlocked = profileConflict;
            data.profileRevision = databaseRevision;
            data.profileAttempt = profileAttempt;
            data.syncedPickups = syncedPickups;
            data.syncedStations = syncedStations;
            data.hostSequence = hostSequence;
            data.hostReceipt = hostReceipt;
            data.syncedHostSequence = syncedHostSequence;
        }

        private void ResumeProfile(SaveData local)
        {
            databaseRevision = local.profileRevision;
            profileAttempt = string.IsNullOrEmpty(local.profileAttempt) ? null : local.profileAttempt;
            syncedPickups = local.syncedPickups;
            syncedStations = local.syncedStations;
            hostSequence = local.hostSequence;
            hostReceipt = local.hostReceipt;
            syncedHostSequence = local.syncedHostSequence;
        }

        private void AcceptProfile(long revision, SaveData uploaded)
        {
            databaseRevision = revision;
            profileAttempt = null;
            syncedPickups = PickupStamp(uploaded);
            syncedStations = StationStamp(uploaded);
            // The live inventory can already contain another host pickup.
            syncedHostSequence = uploaded.hostSequence;
        }

        private static bool OwnWrite(SaveData local, DatabaseSnapshot remote) =>
            remote?.payload != null && remote.revision == local.profileRevision + 1 &&
            !string.IsNullOrEmpty(local.profileAttempt) && local.profileAttempt == remote.payload.profileAttempt;

        private enum ProfileSource { Local, Remote, Accepted, Conflict }

        private static bool PreservesHost(long prior, string receipt, long current, string currentReceipt) =>
            current > prior || (current == prior && (prior == 0 || receipt == currentReceipt));

        private static bool PreservesProfile(SaveData prior, SaveData current) =>
            PreservesHost(prior.hostSequence, prior.hostReceipt, current.hostSequence, current.hostReceipt) &&
            PreservesPickups(prior.pickups, current.pickups);

        // A higher counter from another device cannot prove it received an unsent pickup.
        private static bool CanReplaceLocal(SaveData local, SaveData remote) =>
            (local.hostSequence == local.syncedHostSequence ||
             (local.hostSequence == remote.hostSequence && local.hostReceipt == remote.hostReceipt)) &&
            PreservesProfile(local, remote) && CanReplaceStations(local, remote);

        private static ProfileSource ChooseProfile(SaveData local, DatabaseSnapshot remote)
        {
            if (local == null) return ProfileSource.Remote;
            if (OwnWrite(local, remote))
            {
                // A retry shares its attempt ID with earlier snapshots of this revision.
                if (StationStamp(local) != StationStamp(remote.payload)) return ProfileSource.Conflict;
                if (PreservesProfile(remote.payload, local)) return ProfileSource.Accepted;
                return CanReplaceLocal(local, remote.payload)
                    ? ProfileSource.Remote : ProfileSource.Conflict;
            }
            long revision = remote?.revision ?? 0;
            if (local.profileRevision == revision)
                return remote == null || (PreservesProfile(remote.payload, local) && MatchesStationBase(local, remote.payload))
                    ? ProfileSource.Local : ProfileSource.Conflict;
            if (local.profileRevision > revision) return ProfileSource.Conflict;
            // Old v1 files have no baseline. Preserve differing local receipts.
            bool dirty = string.IsNullOrEmpty(local.syncedPickups)
                ? local.pickups?.Count > 0 && PickupStamp(local) != PickupStamp(remote.payload)
                : PickupStamp(local) != local.syncedPickups;
            // A clean baseline only proves that this device has no unsent pickups.
            return !dirty && CanReplaceLocal(local, remote.payload)
                ? ProfileSource.Remote : ProfileSource.Conflict;
        }

#if UNITY_EDITOR
        private void CheckProfileRecovery(string before, string after)
        {
            var pending = JsonUtility.FromJson<SaveData>(before);
            var granted = JsonUtility.FromJson<SaveData>(after);
            var server = new DatabaseSnapshot { revision = 7, payload = pending };
            void Expect(ProfileSource expected)
            {
                var disk = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(granted));
                var response = JsonUtility.FromJson<DatabaseSnapshot>(JsonUtility.ToJson(server));
                if (ChooseProfile(disk, response) != expected)
                    throw new InvalidOperationException("Ошибка выбора профиля " + expected);
            }

            CheckPickupJournal(before, after);
            CheckBackupRecovery(before, after);
            CheckLocalBackupRevision(before, after);
            CheckBackupSettlement(after);
            CheckOwnWriteRecovery(before, after);
            CheckOtherWriteRecovery(before, after);
            Expect(ProfileSource.Conflict); // Legacy v1 with a different receipt.
            AcceptProfile(7, pending);
            StampProfile(pending);
            StampProfile(granted);
            Expect(ProfileSource.Local);
            server.revision = 8;
            Expect(ProfileSource.Accepted); // PUT succeeded before grant, response lost.
            string attempt = granted.profileAttempt;
            AcceptProfile(8, pending);
            StampProfile(granted);
            if (granted.profileAttempt == attempt || granted.syncedPickups == PickupStamp(granted))
                throw new InvalidOperationException("Выдача во время отправки ошибочно подтверждена");
            Expect(ProfileSource.Local);
            server.revision = 9;
            Expect(ProfileSource.Conflict); // Another writer advanced the revision.
            if (ChooseProfile(granted, null) != ProfileSource.Conflict)
                throw new InvalidOperationException("Потеря ревизии при отсутствии профиля");
            AcceptProfile(8, granted);
            StampProfile(granted);
            Expect(ProfileSource.Conflict); // A clean grant cannot revert to a pending request.
            granted.profileRevision = 0;
            if (ChooseProfile(granted, null) != ProfileSource.Local)
                throw new InvalidOperationException("Создание профиля");
            CheckHostProfileRecovery(before);
        }

        private void CheckHostBackupAfterPickup(SaveData prior, SaveData collected)
        {
            string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string path = Path.Combine(directory, "sandbox-player-v1.json");
                collected = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(collected));
                collected.kinds[0] = ResourceKind.Wood;
                collected.counts[0] = 3;
                string old = JsonUtility.ToJson(prior);
                File.WriteAllText(path, old);
                File.WriteAllText(path + ".bak", old);
                var record = new HostPickup
                {
                    file = "sandbox-drops-test.json", world = "after-world",
                    player = JsonUtility.ToJson(collected)
                };
                PublishHostPickup(path, record);
                ReplayHostPickup(path, InstallSnapshot);
                File.WriteAllText(path, "{}");
                var recovered = ReadProfile(File.ReadAllText, path, out bool backup);
                var server = new DatabaseSnapshot { revision = prior.profileRevision, payload = prior };
                if (!backup || File.Exists(path + ".pickup") ||
                    File.ReadAllText(path + ".bak") != record.player ||
                    recovered.kinds[0] != ResourceKind.Wood || recovered.counts[0] != 3 ||
                    recovered.hostReceipt != collected.hostReceipt ||
                    ChooseBackup(recovered, server) != ProfileSource.Local)
                    throw new InvalidOperationException("Откат подбора после повреждения профиля");
                server.revision++;
                if (ChooseBackup(recovered, server) != ProfileSource.Conflict)
                    throw new InvalidOperationException("База вытеснила резервную копию с подбором");
            }
            finally { Directory.Delete(directory, true); }
        }

        private void CheckHostProfileRecovery(string snapshot)
        {
            var sent = JsonUtility.FromJson<SaveData>(snapshot);
            ResumeProfile(sent);
            AcceptProfile(7, sent);
            StampProfile(sent);
            var server = new DatabaseSnapshot { revision = 8, payload = sent };
            SaveData Collect()
            {
                hostSequence++;
                hostReceipt = Guid.NewGuid().ToString("N");
                var data = JsonUtility.FromJson<SaveData>(snapshot);
                StampProfile(data);
                return ReadProfile(_ => JsonUtility.ToJson(data), "main", out _);
            }

            var first = Collect();
            CheckHostBackupAfterPickup(sent, first);
            var second = Collect();
            ResumeProfile(second);
            if (ChooseProfile(second, server) != ProfileSource.Accepted ||
                !CanAcceptRetry(first, server, second.pickups))
                throw new InvalidOperationException("Потерянный ответ PUT до подбора хоста");

            server.payload = first;
            if (!CanAcceptRetry(first, server, second.pickups) ||
                ChooseProfile(second, server) != ProfileSource.Accepted)
                throw new InvalidOperationException("Повтор PUT между подборами хоста");
            AcceptProfile(8, first);
            StampProfile(second);
            if (second.syncedHostSequence != 1 || second.hostSequence != 2 ||
                ChooseProfile(second, server) != ProfileSource.Local)
                throw new InvalidOperationException("Подтверждён неотправленный подбор хоста");

            server.revision = 9;
            if (CanAcceptRetry(second, server, second.pickups) ||
                ChooseProfile(second, server) != ProfileSource.Conflict ||
                ChooseBackup(second, server) != ProfileSource.Conflict)
                throw new InvalidOperationException("Чужая запись вытеснила подбор хоста");

            var other = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(second));
            server.payload = other;
            other.hostReceipt = Guid.NewGuid().ToString("N");
            if (CanAcceptRetry(second, server, second.pickups) ||
                ChooseProfile(second, server) != ProfileSource.Conflict)
                throw new InvalidOperationException("Разные квитанции с одинаковым номером");
            other.profileAttempt = "other";
            other.hostSequence++;
            if (ChooseProfile(second, server) != ProfileSource.Conflict)
                throw new InvalidOperationException("Чужой счётчик подтвердил локальный подбор");
            AcceptProfile(8, second);
            StampProfile(second);
            if (ChooseProfile(second, server) != ProfileSource.Remote)
                throw new InvalidOperationException("Не принята новая ревизия после синхронизации");

            other.syncedHostSequence = other.hostSequence + 1;
            try { ParseDatabaseProfile(JsonUtility.ToJson(server)); }
            catch (InvalidDataException) { return; }
            throw new InvalidOperationException("Принята повреждённая квитанция хоста");
        }

        private void CheckPickupJournal(string before, string after)
        {
            void Reject(SaveData invalid)
            {
                string json = JsonUtility.ToJson(invalid);
                ReadProfile(path => path == "main" ? json : before, "main", out bool backup);
                if (!backup) throw new InvalidOperationException("Принят повреждённый локальный журнал");
                var server = new DatabaseSnapshot { revision = 2, payload = invalid };
                try { ParseDatabaseProfile(JsonUtility.ToJson(server)); }
                catch (InvalidDataException) { return; }
                throw new InvalidOperationException("Принят повреждённый серверный журнал");
            }

            var data = JsonUtility.FromJson<SaveData>(before);
            data.pickups = null;
            ValidateInventory(data);
            data = JsonUtility.FromJson<SaveData>(before);
            ParseDatabaseProfile(JsonUtility.ToJson(new DatabaseSnapshot { revision = 1, payload = data }));
            data.pickups.Add(data.pickups[0].Copy());
            Reject(data);
            data.pickups.RemoveAt(1);
            data.pickups[0] = new PickupTransaction();
            Reject(data);
            foreach (string patch in new[] {
                "{\"savedSequence\":18446744073709551615}",
                "{\"savedSequence\":0}", "{\"owner\":0}", "{\"endpoint\":\" \"}",
                "{\"savedId\":\"bad\"}", "{\"savedCapacity\":1001}",
                "{\"returned\":true}", "{\"savedCount\":1}"
            })
            {
                data = JsonUtility.FromJson<SaveData>(before);
                JsonUtility.FromJsonOverwrite(patch, data.pickups[0]);
                Reject(data);
            }
            data = JsonUtility.FromJson<SaveData>(after);
            var receipt = data.pickups[0];
            receipt.RecordOverflow(-1);
            Reject(data);
            receipt.RecordOverflow(receipt.Count + 1);
            Reject(data);
            receipt.RecordOverflow(receipt.Count);
            ValidateInventory(data);
            if (!receipt.Settle(receipt.Sequence, receipt.Count))
                throw new InvalidOperationException("Подтверждение полного остатка");
            ValidateInventory(data);
        }

        private void CheckOtherWriteRecovery(string before, string after)
        {
            void Expect(SaveData local, SaveData payload, long revision, ProfileSource expected)
            {
                local.profileRevision = 7;
                local.profileAttempt = "local";
                local.syncedPickups = PickupStamp(local);
                payload.profileAttempt = "other";
                payload.profileRevision = revision - 1;
                var disk = ReadProfile(path => JsonUtility.ToJson(local), "main", out bool backup);
                var remote = ParseDatabaseProfile(JsonUtility.ToJson(
                    new DatabaseSnapshot { revision = revision, payload = payload }));
                if (backup || ChooseProfile(disk, remote) != expected)
                    throw new InvalidOperationException($"Ошибка выбора профиля другого устройства, ревизия {revision}, ожидалось {expected}");
            }

            var pending = JsonUtility.FromJson<SaveData>(before);
            var open = JsonUtility.FromJson<SaveData>(after);
            Expect(pending, open, 8, ProfileSource.Remote);
            Expect(open, pending, 9, ProfileSource.Conflict);
            Expect(pending, open, 7, ProfileSource.Conflict);
            Expect(open, pending, 7, ProfileSource.Local);
            foreach (int amount in new[] { 0, 2, 4 })
            {
                open.pickups[0].RecordOverflow(amount);
                var closed = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(open));
                var receipt = closed.pickups[0];
                if (!receipt.Settle(receipt.Sequence, amount))
                    throw new InvalidOperationException("Ошибка подготовки подтверждения возврата");
                Expect(open, closed, 9, ProfileSource.Remote);
                Expect(closed, open, 8, ProfileSource.Conflict);
                Expect(open, closed, 7, ProfileSource.Conflict);
                Expect(closed, open, 7, ProfileSource.Local);
                open.pickups[0].RecordOverflow(amount == 0 ? 1 : 0);
                Expect(open, closed, 8, ProfileSource.Conflict);
            }

            var multiple = JsonUtility.FromJson<SaveData>(after);
            var second = new PickupTransaction(43, "second");
            if (!second.Begin(1, Guid.NewGuid().ToString("N"), open.pickups[0].Kind, 4))
                throw new InvalidOperationException("Ошибка подготовки второго адреса");
            multiple.pickups.Add(second);
            var single = JsonUtility.FromJson<SaveData>(after);
            Expect(multiple, single, 8, ProfileSource.Conflict);
            Expect(single, multiple, 8, ProfileSource.Remote);
            Expect(single, multiple, 7, ProfileSource.Conflict);
            if (!single.pickups[0].Begin(2, Guid.NewGuid().ToString("N"), second.Kind, 4))
                throw new InvalidOperationException("Ошибка подготовки следующего запроса");
            Expect(single, pending, 9, ProfileSource.Conflict);
            Expect(pending, single, 9, ProfileSource.Remote);
            Expect(multiple, single, 9, ProfileSource.Conflict);
        }

        private void CheckOwnWriteRecovery(string before, string after)
        {
            var pending = JsonUtility.FromJson<SaveData>(before);
            var open = JsonUtility.FromJson<SaveData>(after);
            pending.profileRevision = open.profileRevision = 7;
            pending.profileAttempt = open.profileAttempt = "retry";

            void Expect(SaveData sent, SaveData payload, ProfileSource expected, SaveData live, bool accept)
            {
                var disk = ReadProfile(path => JsonUtility.ToJson(sent), "main", out bool backup);
                var remote = ParseDatabaseProfile(JsonUtility.ToJson(
                    new DatabaseSnapshot { revision = 8, payload = payload }));
                if (backup || ChooseProfile(disk, remote) != expected ||
                    CanAcceptRetry(disk, remote, live.pickups) != accept)
                    throw new InvalidOperationException($"Ошибка сверки повторного PUT, ожидалось {expected}, принятие после 409 = {accept}");
            }

            Expect(pending, open, ProfileSource.Remote, pending, false);
            Expect(open, pending, ProfileSource.Accepted, open, true);
            foreach (int amount in new[] { 0, 2, 4 })
            {
                open.pickups[0].RecordOverflow(amount);
                var closed = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(open));
                var receipt = closed.pickups[0];
                if (!receipt.Settle(receipt.Sequence, amount))
                    throw new InvalidOperationException("Ошибка подготовки подтверждения PUT");

                Expect(open, closed, ProfileSource.Remote, open, false);
                Expect(open, closed, ProfileSource.Remote, closed, true);
                Expect(closed, open, ProfileSource.Accepted, closed, true);
                Expect(closed, open, ProfileSource.Accepted, open, false);
                Expect(closed, closed, ProfileSource.Accepted, closed, true);
                Expect(open, open, ProfileSource.Accepted, closed, true);
                open.pickups[0].RecordOverflow(amount == 0 ? 1 : 0);
                Expect(open, closed, ProfileSource.Conflict, open, false);
                Expect(closed, open, ProfileSource.Conflict, closed, false);
            }
            pending.profileAttempt = "other";
            Expect(pending, open, ProfileSource.Conflict, open, false);
        }

        private void CheckBackupSettlement(string after)
        {
            foreach (int amount in new[] { 0, 2, 4 })
            {
                var open = JsonUtility.FromJson<SaveData>(after);
                open.profileRevision = 7;
                open.profileAttempt = "same";
                open.pickups[0].RecordOverflow(amount);
                var closed = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(open));
                var receipt = closed.pickups[0];
                if (!receipt.Settle(receipt.Sequence, amount))
                    throw new InvalidOperationException("Не удалось подтвердить остаток");

                void Expect(SaveData backup, SaveData payload, long revision, ProfileSource expected)
                {
                    var json = JsonUtility.ToJson(backup);
                    var disk = ReadProfile(path => path == "main" ? "{}" : json, "main", out bool recovered);
                    var server = ParseDatabaseProfile(JsonUtility.ToJson(
                        new DatabaseSnapshot { revision = revision, payload = payload }));
                    if (!recovered || ChooseBackup(disk, server) != expected)
                        throw new InvalidOperationException($"Ошибка восстановления остатка {amount}, ожидалось {expected}");
                }

                Expect(open, closed, 8, ProfileSource.Remote);
                Expect(closed, open, 8, ProfileSource.Conflict);
                Expect(closed, closed, 8, ProfileSource.Remote);
                Expect(open, open, 8, ProfileSource.Remote);
                Expect(closed, open, 7, ProfileSource.Local);
                Expect(open, closed, 7, ProfileSource.Conflict);
                open.pickups[0].RecordOverflow(amount == 0 ? 1 : 0);
                Expect(open, closed, 8, ProfileSource.Conflict);
            }
        }

        private void CheckBackupRecovery(string before, string after)
        {
            var pending = JsonUtility.FromJson<SaveData>(before);
            var granted = JsonUtility.FromJson<SaveData>(after);
            pending.profileRevision = granted.profileRevision = 7;
            pending.profileAttempt = granted.profileAttempt = "same";
            var server = new DatabaseSnapshot { revision = 8, payload = granted };
            string backupJson = JsonUtility.ToJson(pending);
            var disk = ReadProfile(path => path == "main" ? "{}" : backupJson, "main", out bool backup);
            if (!backup || !disk.pickups[0].Pending || ChooseBackup(disk, server) != ProfileSource.Remote ||
                ChooseProfile(disk, server) != ProfileSource.Remote)
                throw new InvalidOperationException("Резервный запрос вытеснил выдачу");
            server.payload = pending;
            if (ChooseBackup(granted, server) != ProfileSource.Conflict)
                throw new InvalidOperationException("Утеря локальной квитанции");
            server.revision = 7;
            if (ChooseBackup(disk, server) != ProfileSource.Local ||
                ChooseBackup(disk, null) != ProfileSource.Conflict)
                throw new InvalidOperationException("Ошибка сверки ревизии резервной копии");
            string Missing(string path) => throw new FileNotFoundException();
            if (ReadProfile(Missing, "main", out _) != null)
                throw new InvalidOperationException("Новый профиль");
            var only = ReadProfile(path => path == "main" ? Missing(path) : backupJson, "main", out backup);
            if (!backup || only.profileRevision != 7)
                throw new InvalidOperationException("Отсутствует основной файл");
            try { ReadProfile(path => throw new FileNotFoundException(), "main", out _); }
            catch (InvalidDataException) { return; }
            throw new InvalidOperationException("Ошибку чтения приняли за новый профиль");
        }

        private void CheckLocalBackupRevision(string before, string after)
        {
            var older = JsonUtility.FromJson<SaveData>(before);
            var newer = JsonUtility.FromJson<SaveData>(after);
            older.profileRevision = 4;
            newer.profileRevision = 5;
            newer.hostSequence = older.hostSequence;
            newer.hostReceipt = older.hostReceipt;
            newer.syncedHostSequence = older.syncedHostSequence;
            string olderJson = JsonUtility.ToJson(older);
            string newerJson = JsonUtility.ToJson(newer);
            SaveData Read(string main, string backupFile, out bool recovered) =>
                ReadProfile(path => path == "main" ? main : backupFile, "main", out recovered);

            if (Read(olderJson, newerJson, out bool recovered) != newer || !recovered)
                throw new InvalidOperationException("Не выбрана более новая резервная копия");
            if (Read(newerJson, olderJson, out recovered) != newer || recovered)
                throw new InvalidOperationException("Более старая резервная копия вытеснила основное сохранение");

            var altered = JsonUtility.FromJson<SaveData>(olderJson);
            altered.counts[0] = 1;
            try
            {
                Read(olderJson, JsonUtility.ToJson(altered), out _);
                throw new InvalidOperationException("Приняты разные данные на одинаковой ревизии");
            }
            catch (InvalidDataException) { }

            var legacy = JsonUtility.FromJson<SaveData>(olderJson);
            legacy.profileRevision = 0;
            string legacyJson = JsonUtility.ToJson(legacy);
            if (Read(legacyJson, legacyJson, out recovered) == null || recovered)
                throw new InvalidOperationException("Нарушена совместимость legacy v1");
        }
#endif

        private void BlockProfileSync()
        {
            databaseReady = false;
            profileConflict = true;
        }

        private void StopProfileSync()
        {
            BlockProfileSync();
            // Save the conflict marker while the authenticated account still
            // selects its own file; the profile path changes after session clear.
            bool saved = saveReady && SaveNow();
            Debug.LogWarning(saved
                ? "Конфликт профиля. Локальная копия сохранена, синхронизация остановлена."
                : "Конфликт профиля. Синхронизация остановлена, записать локальную копию не удалось.");
        }

        private void ExpireAuthenticatedProfileSession()
        {
            StopProfileSync();
            recoveryFailed = true;
            IslandSurvival.UI.LocalSession.Clear();
            Debug.LogWarning("Сессия истекла. Профиль закрыт для изменений; войдите снова.");
        }

        internal static bool IsExpiredAuthenticatedProfileResponse(bool authenticatedProfile, long responseCode) =>
            authenticatedProfile && responseCode == 401;

#if UNITY_EDITOR
        internal static void CheckExpiredAuthenticatedProfileResponse()
        {
            if (!IsExpiredAuthenticatedProfileResponse(true, 401) ||
                IsExpiredAuthenticatedProfileResponse(false, 401) ||
                IsExpiredAuthenticatedProfileResponse(true, 403) ||
                IsExpiredAuthenticatedProfileResponse(true, 0))
                throw new InvalidOperationException("Проверка истечения авторизованного профиля");

            string previousUrl = IslandSurvival.UI.LocalSession.Url;
            string previousPlayer = IslandSurvival.UI.LocalSession.PlayerId;
            string previousToken = IslandSurvival.UI.LocalSession.Token;
            var root = new GameObject("Проверка блокировки истёкшего профиля");
            root.SetActive(false);
            try
            {
                var inventory = root.AddComponent<PlayerInventory>();
                IslandSurvival.UI.LocalSession.Set("https://island39.local:8010", "test-player",
                    new string('t', 48));
                inventory.databaseReady = true;
                inventory.ExpireAuthenticatedProfileSession();
                if (IslandSurvival.UI.LocalSession.Active || inventory.databaseReady ||
                    !inventory.profileConflict || !inventory.recoveryFailed)
                    throw new InvalidOperationException("Истёкшая сессия оставила профиль доступным");
            }
            finally
            {
                if (previousToken == null) IslandSurvival.UI.LocalSession.Clear();
                else IslandSurvival.UI.LocalSession.Set(previousUrl, previousPlayer, previousToken);
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
#endif

        private SaveData ReadProfile(Func<string, string> read, string path, out bool backup)
        {
            backup = false;
            SaveData main = ReadCandidate(read, path, out Exception mainFailure);
            SaveData savedBackup = ReadCandidate(read, path + ".bak", out Exception backupFailure);
            if (main == null && savedBackup == null)
            {
                Exception failure = mainFailure ?? backupFailure;
                if (failure != null) throw new InvalidDataException("Нет исправной локальной копии", failure);
                return null;
            }
            if (main == null) { backup = true; return savedBackup; }
            if (savedBackup == null) return main;

            // Version 1 predates local revisions. Preserve the established main-file
            // preference for those saves; revisioned profiles must never roll back.
            if (main.profileRevision == 0 && savedBackup.profileRevision == 0) return main;
            if (main.profileRevision > savedBackup.profileRevision) return main;
            if (savedBackup.profileRevision > main.profileRevision)
            {
                backup = true;
                return savedBackup;
            }
            if (SameProfileSnapshot(main, savedBackup)) return main;
            throw new InvalidDataException("Основное сохранение и резервная копия расходятся на одной ревизии");
        }

        private SaveData ReadCandidate(Func<string, string> read, string path, out Exception failure)
        {
            failure = null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(read(path));
                ValidateInventory(data);
                if (data.profileRevision < 0) throw new InvalidDataException("Некорректная ревизия");
                return data;
            }
            catch (FileNotFoundException) { return null; }
            catch (Exception e) { failure = e; return null; }
        }

        private static bool SameProfileSnapshot(SaveData left, SaveData right) =>
            JsonUtility.ToJson(left) == JsonUtility.ToJson(right);

        // A backup may predate the upload even when both files share an attempt ID.
        private static ProfileSource ChooseBackup(SaveData backup, DatabaseSnapshot remote)
        {
            if (remote == null || remote.revision < backup.profileRevision)
                return ChooseProfile(backup, remote);

            // At the base revision the backup may contain unsent progress.
            // In either direction the selected snapshot must preserve prior acknowledgements.
            bool newer = remote.revision > backup.profileRevision;
            var prior = newer ? backup : remote.payload;
            var selected = newer ? remote.payload : backup;
            var source = newer ? ProfileSource.Remote : ProfileSource.Local;
            return (newer ? CanReplaceLocal(prior, selected) :
                PreservesProfile(prior, selected) && MatchesStationBase(selected, prior))
                ? source : ProfileSource.Conflict;
        }

        private static bool PreservesPickups(List<PickupTransaction> prior, List<PickupTransaction> selected)
        {
            if (prior == null) return true;
            foreach (var old in prior)
            {
                if (old == null) return false;
                var current = selected?.Find(entry => entry != null &&
                    entry.Endpoint == old.Endpoint && entry.Owner == old.Owner);
                if (current == null || current.Sequence < old.Sequence) return false;
                if (current.Sequence > old.Sequence) continue;
                if (!current.Matches(old.Sequence, old.Id, old.Kind, old.Capacity) ||
                    current.ReservedWear != old.ReservedWear ||
                    (old.Settled && !current.Settled) ||
                    (!old.Pending && (current.Pending || old.Count != current.Count ||
                    old.Durability != current.Durability || old.Overflow != current.Overflow)))
                    return false;
            }
            return true;
        }

        // A 409 must never restore over live slots. Progress may continue during both requests.
        private bool CanAcceptRetry(SaveData sent, DatabaseSnapshot remote, List<PickupTransaction> live) =>
            OwnWrite(sent, remote) &&
            StationStamp(sent) == StationStamp(remote.payload) &&
            PreservesHost(sent.hostSequence, sent.hostReceipt, hostSequence, hostReceipt) &&
            PreservesHost(remote.payload.hostSequence, remote.payload.hostReceipt, hostSequence, hostReceipt) &&
            PreservesPickups(sent.pickups, live) &&
            PreservesPickups(remote.payload.pickups, live);

        private void LoadProfile(DatabaseSnapshot remote, bool online)
        {
            var local = ReadProfile(File.ReadAllText, SavePath, out bool backup);
            if (backup && !online)
                throw new InvalidDataException("Для проверки резервной копии нужна связь с базой");
            if (local == null && remote == null)
            {
                GrantStarterTool();
                EnsureTestSupplies();
                saveReady = true;
                databaseReady = online;
                SaveNow();
                return;
            }
            preserveBackup = backup;
            var source = !online ? ProfileSource.Local :
                backup ? ChooseBackup(local, remote) : ChooseProfile(local, remote);
            if (backup && source == ProfileSource.Conflict)
                throw new InvalidDataException("Резервная копия расходится с базой");
            if (source == ProfileSource.Remote)
            {
                Restore(remote.payload);
                ResumeProfile(remote.payload);
                AcceptProfile(remote.revision, remote.payload);
            }
            else
            {
                Restore(local);
                ResumeProfile(local);
                if (source == ProfileSource.Accepted) AcceptProfile(remote.revision, remote.payload);
                profileConflict = source == ProfileSource.Conflict || (!online && local.syncBlocked);
            }
            saveReady = true;
            databaseReady = online && !profileConflict;
            EnsureTestSupplies();
            SaveNow();
        }

        private DatabaseSnapshot ParseDatabaseProfile(string json)
        {
            var snapshot = JsonUtility.FromJson<DatabaseSnapshot>(json);
            if (snapshot == null || snapshot.revision < 1)
                throw new InvalidDataException("Некорректная версия");
            ValidateInventory(snapshot.payload);
            return snapshot;
        }

        private IEnumerator LoadDatabase()
        {
            databaseBusy = true;
            bool trackedProfile = TrackProfile;
            bool expiredSession = false;
            bool legacyMigrationFailed = false;
            DatabaseSnapshot profile = null;
            bool missing = false, invalidProfile = false;
            if (trackedProfile && databaseWorld == "Island 39")
            {
                using (var migration = new UnityWebRequest(databaseUrl.TrimEnd('/') +
                           "/v2/player-profile/migrate-island-39", "POST"))
                {
                    IslandSurvival.UI.LocalSession.PreventRedirects(migration);
                    migration.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{}"));
                    migration.downloadHandler = new DownloadHandlerBuffer();
                    migration.timeout = 10;
                    migration.SetRequestHeader("Content-Type", "application/json");
                    migration.SetRequestHeader("Authorization", "Bearer " +
                        IslandSurvival.UI.LocalSession.Token);
                    yield return migration.SendWebRequest();
                    if (migration.result != UnityWebRequest.Result.Success)
                    {
                        if (migration.responseCode == 401)
                            expiredSession = true;
                        else
                        {
                            legacyMigrationFailed = true;
                            Debug.LogWarning("Не удалось проверить перенос старого профиля: " + migration.error);
                        }
                    }
                    else
                    {
                        LegacyProfileMigrationResponse result = null;
                        try
                        {
                            result = JsonUtility.FromJson<LegacyProfileMigrationResponse>(
                                migration.downloadHandler.text);
                        }
                        catch (Exception exception)
                        {
                            Debug.LogWarning("Не удалось прочитать результат переноса профиля: " +
                                exception.GetType().Name);
                        }
                        if (result == null ||
                            (result.status == "source_missing" ? result.revision != 0 :
                             (result.status != "migrated" && result.status != "target_exists") ||
                             result.revision < 1))
                        {
                            legacyMigrationFailed = true;
                            Debug.LogWarning("Сервер вернул некорректный результат переноса профиля.");
                        }
                    }
                }
            }
            if (expiredSession)
            {
                ExpireAuthenticatedProfileSession();
                databaseBusy = false;
                yield break;
            }
            using (var request = UnityWebRequest.Get(DatabaseEndpoint))
            {
                IslandSurvival.UI.LocalSession.PreventRedirects(request);
                request.timeout = 5;
                if(Authenticated)request.SetRequestHeader("Authorization","Bearer "+IslandSurvival.UI.LocalSession.Token);
                else request.SetRequestHeader("X-Dev-Token", databaseToken);
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        var snapshot = ParseDatabaseProfile(request.downloadHandler.text);
                        if (TrackProfile)
                        {
                            profile = snapshot;
                        }
                        else
                        {
                            Restore(snapshot.payload);
                            databaseRevision = snapshot.revision;
                            saveReady = databaseReady = true;
                            EnsureTestSupplies();
                            SaveNow();
                        }
                    }
                    catch (StationSceneMismatch e) { BlockStationRecovery(e); }
                    catch (Exception e)
                    {
                        invalidProfile = true;
                        Debug.LogWarning("Ошибка загрузки из базы: " + e.Message);
                    }
                }
                else if (request.responseCode == 404)
                {
                    missing = true;
                    invalidProfile = legacyMigrationFailed;
                }
                else if (IsExpiredAuthenticatedProfileResponse(trackedProfile, request.responseCode))
                {
                    expiredSession = true;
                }
                else
                {
                    if (trackedProfile && databaseWorld == "Island 39")
                        invalidProfile = true;
                    Debug.LogWarning("База недоступна: " + request.error);
                }
            }
            if (expiredSession)
            {
                ExpireAuthenticatedProfileSession();
                databaseBusy = false;
                yield break;
            }
            if (trackedProfile)
            {
                try
                {
                    if (invalidProfile) throw new InvalidDataException("Повреждён серверный профиль");
                    LoadProfile(profile, missing || profile != null);
                }
                catch (StationSceneMismatch e) { BlockStationRecovery(e); }
                catch (Exception e)
                {
                    recoveryFailed = profileConflict = true;
                    saveReady = databaseReady = false;
                    Debug.LogError("Восстановление профиля остановлено: " + e.Message);
                }
            }
            else if (!saveReady && !RecoveryBlocked)
            {
                InitializeLocalSave();
                databaseReady = missing && saveReady;
            }
            databaseBusy = false;
        }

        private IEnumerator PushDatabase()
        {
            databaseBusy = true;
            string body;
            SaveData payload;
            try
            {
                payload = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                ValidateInventory(payload);
                body = JsonUtility.ToJson(new DatabaseSnapshot { revision = databaseRevision, payload = payload });
            }
            catch (Exception e)
            {
                Debug.LogWarning("Ошибка подготовки сохранения: " + e.Message);
                databaseBusy = false;
                yield break;
            }
            using (var request = new UnityWebRequest(DatabaseEndpoint, "PUT"))
            {
                IslandSurvival.UI.LocalSession.PreventRedirects(request);
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                if(Authenticated)request.SetRequestHeader("Authorization","Bearer "+IslandSurvival.UI.LocalSession.Token);
                else request.SetRequestHeader("X-Dev-Token", databaseToken);
                request.timeout = 5;
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        var result = JsonUtility.FromJson<DatabaseSnapshot>(request.downloadHandler.text);
                        if (result == null || result.revision != databaseRevision + 1)
                            throw new InvalidDataException("Некорректная ревизия ответа");
                        if (TrackProfile)
                        {
                            AcceptProfile(result.revision, payload);
                            SaveNow(); // Capture current slots, never restore the in-flight PUT.
                        }
                        else databaseRevision = result.revision;
                    }
                    catch (Exception e) { Debug.LogWarning("Ошибка подтверждения записи: " + e.Message); }
                }
                else if (request.responseCode == 409)
                {
                    if (TrackProfile) yield return VerifyProfileWrite(payload);
                    else
                    {
                        databaseReady = false;
                        Debug.LogError("Конфликт сохранений. Запись в базу остановлена.");
                    }
                }
                else if (IsExpiredAuthenticatedProfileResponse(TrackProfile, request.responseCode))
                {
                    ExpireAuthenticatedProfileSession();
                }
                else Debug.LogWarning("Ошибка записи в базу: " + request.error);
            }
            databaseBusy = false;
        }

        private IEnumerator VerifyProfileWrite(SaveData sent)
        {
            using (var request = UnityWebRequest.Get(DatabaseEndpoint))
            {
                IslandSurvival.UI.LocalSession.PreventRedirects(request);
                request.timeout = 5;
                request.SetRequestHeader("Authorization", "Bearer " + IslandSurvival.UI.LocalSession.Token);
                yield return request.SendWebRequest();
                if (IsExpiredAuthenticatedProfileResponse(TrackProfile, request.responseCode))
                {
                    ExpireAuthenticatedProfileSession();
                    yield break;
                }
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        var remote = ParseDatabaseProfile(request.downloadHandler.text);
                        if (CanAcceptRetry(sent, remote, pickups))
                        {
                            AcceptProfile(remote.revision, remote.payload);
                            SaveNow();
                            yield break;
                        }
                    }
                    catch (Exception e) { Debug.LogWarning("Ошибка сверки профиля: " + e.Message); }
                }
                StopProfileSync();
            }
        }
    }
}
