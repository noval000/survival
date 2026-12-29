using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using IslandSurvival.UI;

namespace IslandSurvival.Player
{
    public sealed class DropPersistence : MonoBehaviour
    {
        [Serializable] private class Entry {public string id;public ResourceKind kind;public int count,durability;public long expiresAt;public Vector3 position;public Quaternion rotation;}
        [Serializable] private class State {public string scene;public List<Entry> drops=new List<Entry>();}
        [Serializable] private class RetiredDrop { public string id; public long expiresAt; }
        [Serializable] private class HostState : State { public List<FieldRecord> expeditions; public List<RetiredDrop> retired; public List<PickupTransaction> pickups; }
        private Dictionary<string,RetiredDrop> retired = new(StringComparer.OrdinalIgnoreCase);
        private bool ready;
#if UNITY_EDITOR
        internal Func<string> deathPersistenceSaveOverride;
#endif
        private float next;
        private string lastLocal;
        private string PathName => PersistencePaths.WorldSnapshotPath("drops", gameObject.scene.name,
            SandboxNetwork.RequestedMode != 0, !SandboxNetwork.OfflineSandbox && LocalSession.Active ? LocalSession.PlayerId : null);
        public bool Ready=>ready;
        internal bool WaitingForProfile { get; private set; }
        internal bool ProfileRejected { get; private set; }

        private IEnumerator Start() => RestoreDrops(GetComponent<PlayerInventory>());

        private IEnumerator RestoreDrops(PlayerInventory inventory, string hostPath = null)
        {
            if (SandboxNetwork.RequestedMode == 1)
            {
                while (inventory && inventory.HostProfileLoading)
                {
                    WaitingForProfile = true;
                    yield return null;
                    WaitingForProfile = false;
                    if (!isActiveAndEnabled || SandboxNetwork.RequestedMode != 1) yield break;
                }
                if (!inventory || !inventory.HostProfileReady)
                {
                    ProfileRejected = true;
                    yield break;
                }
            }
            if (SandboxNetwork.RequestedMode==0 && inventory && !inventory.FlushHostPickup()) yield break;
            State state=null;
            // Network clients wait for SandboxNetwork's authoritative drops
            // snapshot instead of restoring an account-scoped copy of the world.
            if (SandboxNetwork.RequestedMode != 2 && state == null)
            {
                try
                {
                    if (SandboxNetwork.RequestedMode == 1)
                        state = LoadHostWorld(hostPath ?? PathName, gameObject.scene.name);
                    else if (File.Exists(PathName))
                        state = JsonUtility.FromJson<State>(File.ReadAllText(PathName));
                }
                catch(Exception e){Debug.LogError("Ошибка загрузки предметов. Запись отключена. " + e.Message);yield break;}
            }
            if(state!=null)
            {
                if(state.scene!=gameObject.scene.name||state.drops==null){Debug.LogError("Несовместимое сохранение предметов");yield break;}
                foreach(var e in state.drops)
                {
                    if(e==null||!Enum.IsDefined(typeof(ResourceKind),e.kind)||e.count<=0||e.count>1000||float.IsNaN(e.position.sqrMagnitude)||float.IsInfinity(e.position.sqrMagnitude))continue;
                    if(e.id!=null && retired.ContainsKey(e.id))continue;
                    if(e.expiresAt>0&&e.expiresAt<=DateTimeOffset.UtcNow.ToUnixTimeSeconds())continue;
                    var item=DroppedItem.Spawn(e.position,e.kind,e.count,e.durability,e.expiresAt,e.id);
                    item.transform.rotation=e.rotation;
                }
            }
            ready=true;SaveLocal();ProcessDeathJournal();
        }
        // A live ID in any broadcast also acknowledges the client's creation.
        private readonly HashSet<string> unpublished = new(StringComparer.OrdinalIgnoreCase);
        public string NetworkDrops()=>ready?Capture(forNetwork: true):null;
        [Serializable] private class Delta {public List<Entry> upserts=new();public List<string> removals=new();}
        [Serializable] private class DropReply : State { public List<string> collected; }
        // Keep the original creation independent of physics, snapshots and reconnect baselines.
        private readonly Dictionary<string,Entry> pending = new(StringComparer.OrdinalIgnoreCase);
        private readonly Queue<string> sendOrder = new();

        private static Entry Describe(DroppedItem item) => new Entry
        {
            id=item.WorldId, kind=item.Kind, count=item.Count, durability=item.Durability,
            expiresAt=item.ExpiresAt, position=item.transform.position, rotation=item.transform.rotation
        };

        public void TrackCreation(DroppedItem item)
        {
            if(pending.TryAdd(item.WorldId,Describe(item)))sendOrder.Enqueue(item.WorldId);
        }

        public string PendingDelta()
        {
            if(sendOrder.Count==0)return null;
            var delta=new Delta();
            int remaining=sendOrder.Count;
            while(remaining-- > 0 && delta.upserts.Count<64)
            {
                string id=sendOrder.Dequeue();
                if(!pending.TryGetValue(id,out var entry))continue;
                if(!Valid(entry)){pending.Remove(id);continue;}
                delta.upserts.Add(entry);
                sendOrder.Enqueue(id);
            }
            return delta.upserts.Count==0?null:JsonUtility.ToJson(delta);
        }

        private void ConfirmCreations(DropReply reply)
        {
            if (reply == null) return;
            var acknowledged = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (reply.drops != null) foreach(var entry in reply.drops)
                if(Valid(entry)) { pending.Remove(entry.id); acknowledged.Add(entry.id); }
            if(reply.collected!=null)
                foreach(var id in reply.collected)
                    if(id!=null) { pending.Remove(id); acknowledged.Add(id); }
            var inventory = GetComponent<PlayerInventory>();
            if (inventory && acknowledged.Count > 0) inventory.CompleteDeathDrops(acknowledged);
        }

        internal void ProcessDeathJournal()
        {
            if (!ready) return;
            var inventory = GetComponent<PlayerInventory>();
            if (!inventory) return;
            var journal = inventory.CopyPendingDeathDrops();
            if (journal.Length == 0) return;
            var existing = new Dictionary<string, DroppedItem>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
                if (item && item.gameObject.scene == gameObject.scene && !string.IsNullOrEmpty(item.WorldId))
                    existing[item.WorldId] = item;

            var commitIds = new List<string>(journal.Length);
            var expiredIds = new List<string>();
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (var record in journal)
            {
                if (record == null || string.IsNullOrEmpty(record.id)) continue;
                if (record.expiresAt <= now) { expiredIds.Add(record.id); continue; }
                commitIds.Add(record.id);
                if (retired.ContainsKey(record.id)) continue;
                if (!existing.TryGetValue(record.id, out var item))
                {
                    item = inventory.SpawnDeathDrop(record);
                    existing[record.id] = item;
                }
                if (SandboxNetwork.RequestedMode == 2) TrackCreation(item);
            }

            if (expiredIds.Count > 0) inventory.CompleteDeathDrops(expiredIds);
            if (SandboxNetwork.RequestedMode == 2) return;
            string saved = SaveLocal();
            if (saved == null) return;
            inventory.CompleteDeathDrops(commitIds);
        }

        private static Dictionary<string,Entry> Index(string json)
        {
            var result=new Dictionary<string,Entry>(StringComparer.OrdinalIgnoreCase);
            var state=JsonUtility.FromJson<State>(json);
            if(state?.drops!=null)foreach(var e in state.drops)if(e!=null&&!string.IsNullOrEmpty(e.id))result[e.id]=e;
            return result;
        }
        public string BuildDelta(string before,string after)
        {
            var old=Index(before);var current=Index(after);var delta=new Delta();
            foreach(var p in current)
                if(!old.TryGetValue(p.Key,out var e)||e.count!=p.Value.count)delta.upserts.Add(p.Value);
            foreach(var p in old)if(!current.ContainsKey(p.Key))delta.removals.Add(p.Key);
            return delta.upserts.Count+delta.removals.Count==0?null:JsonUtility.ToJson(delta);
        }
        private static bool CheckArray(string json, string name, out bool present)
        {
            var fields = System.Text.RegularExpressions.Regex.Matches(json, $@"""{name}""\s*:\s*(\[)?");
            present = fields.Count != 0;
            return !present || (fields.Count == 1 && fields[0].Groups[1].Success);
        }

        private static string ReadOptional(string path)
        {
            try { return File.ReadAllText(path); }
            catch (FileNotFoundException) { return null; }
        }

        private HostState LoadHostWorld(string path, string sceneName)
        {
            string json = ReadOptional(path);
            string hash = ReadOptional(path + ".hash");
            bool repair = hash != null && (json == null || Hash128.Compute(json).ToString() != hash);
            if (repair)
            {
                json = ReadOptional(path + ".bak");
                if (json == null || Hash128.Compute(json).ToString() != hash)
                    throw new InvalidDataException("Нет актуальной копии мира после подбора.");
            }
            if (json == null)
            {
                if (ReadOptional(path + ".bak") != null)
                    throw new InvalidDataException("Актуальность копии мира неизвестна.");
                return null;
            }

            var state = ReadHostState(json, sceneName);
            if (state == null) throw new InvalidDataException("Повреждены предметы или журнал выдач хоста.");
            if (repair)
            {
                File.WriteAllText(path + ".tmp", json);
                if (File.Exists(path)) File.Replace(path + ".tmp", path, null);
                else File.Move(path + ".tmp", path);
            }
            lastLocal = json;
            return state;
        }

        private HostState ReadHostState(string json, string sceneName, long? timestamp = null)
        {
            if (!CheckArray(json, "drops", out bool drops) || !drops ||
                !CheckArray(json, "retired", out bool history) ||
                !CheckArray(json, "pickups", out bool journal)) return null;

            var state = JsonUtility.FromJson<HostState>(json);
            if (state == null || state.scene != sceneName || state.drops == null ||
                (history && state.retired == null) || (journal && state.pickups == null)) return null;

            long now = timestamp ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var removed = new Dictionary<string, RetiredDrop>(StringComparer.OrdinalIgnoreCase);
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (state.retired != null)
                foreach (var entry in state.retired)
                {
                    if (entry == null || !ValidId(entry.id) || entry.expiresAt <= 0 ||
                        !ids.Add(entry.id)) return null;
                    if (entry.expiresAt > now) removed.Add(entry.id, entry);
                }

            // Before stable world IDs, the entire file lacked IDs and both histories.
            bool legacy = !history && !journal &&
                !System.Text.RegularExpressions.Regex.IsMatch(json, @"""id""\s*:");
            ids.Clear();
            foreach (var entry in state.drops)
            {
                if (!ValidStack(entry)) return null;
                if (legacy && string.IsNullOrEmpty(entry.id)) entry.id = Guid.NewGuid().ToString("N");
                if (!ValidId(entry.id) || !ids.Add(entry.id) ||
                    (entry.expiresAt > now && removed.ContainsKey(entry.id))) return null;
            }

            var results = new Dictionary<ulong, PickupTransaction>();
            if (state.pickups != null)
                foreach (var record in state.pickups)
                    if (record == null || !record.IsValidHostRecord() ||
                        !results.TryAdd(record.Owner, record)) return null;

            if (!FieldRecord.Valid(state.expeditions)) return null;
            fieldRecords = state.expeditions ?? new List<FieldRecord>();
            retired = removed;
            pickupResults = results;
            unsavedGrants.Clear();
            unpublished.Clear();
            return state;
        }

        private Dictionary<ulong, PickupTransaction> pickupResults = new();

        internal PickupTransaction GetResult(ulong owner) =>
            pickupResults.TryGetValue(owner, out var result) ? result : null;

        // A successful host snapshot persists all outstanding grants together.
        private readonly HashSet<ulong> unsavedGrants = new();

        internal PickupTransaction CommitGrant(ulong owner, ulong sequence, string id, ResourceKind kind,
            int capacity, Vector3? position)
        {
            if (!ready || SandboxNetwork.RequestedMode != 1) return null;
            return CommitGrant(owner, sequence, id, kind, capacity, position, SaveLocal);
        }

        private PickupTransaction CommitGrant(ulong owner, ulong sequence, string id, ResourceKind kind,
            int capacity, Vector3? position, Func<string> save)
        {
            var previous = GetResult(owner);
            if (owner == 0 || sequence == 0) return null;
            if (previous != null && previous.Sequence == sequence)
            {
                if (previous.Pending || previous.Settled || !previous.Matches(sequence, id, kind, capacity))
                    return null;
                return !unsavedGrants.Contains(owner) || save() != null ? previous : null;
            }

            if (previous != null && !previous.Settled) return null;
            var result = previous?.Copy() ?? new PickupTransaction(owner);
            if (!result.Begin(sequence, id, kind, capacity)) return null;
            DroppedItem match = null;
            if (position.HasValue)
            {
                foreach (var item in FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
                {
                    if (item.gameObject.scene != gameObject.scene ||
                        !string.Equals(item.WorldId, id, StringComparison.OrdinalIgnoreCase) ||
                        !((item.transform.position - position.Value).sqrMagnitude <= 16f)) continue;
                    match = item;
                    break;
                }
            }

            int available = match ? match.Count : 0;
            result.Resolve(match);
            if (result.Count > 0) RecordPickup(result.Id, available - result.Count, result.ExpiresAt);
            pickupResults[owner] = result;
            unsavedGrants.Add(owner);
            return save() != null ? result : null;
        }

        internal PickupTransaction CommitReturn(ulong owner, ulong sequence, int amount)
        {
            if (!ready || SandboxNetwork.RequestedMode != 1) return null;
            return CommitReturn(owner, sequence, amount, SaveLocal);
        }

        private PickupTransaction CommitReturn(ulong owner, ulong sequence, int amount, Func<string> save)
        {
            var original = GetResult(owner);
            if (unsavedGrants.Contains(owner) || original == null || original.Sequence != sequence) return null;
            if (original.Settled)
                return original.Overflow == amount ? original : null;

            var receipt = original.Copy();
            if (!receipt.Settle(sequence, amount)) return null;

            DroppedItem remainder = null;
            bool committed = false;
            try
            {
                if (amount > 0 && receipt.ExpiresAt > DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                {
                    remainder = DroppedItem.Spawn(receipt.Position, receipt.Kind, amount,
                        receipt.Durability, receipt.ExpiresAt);
                    if (remainder.gameObject.scene != gameObject.scene)
                        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(remainder.gameObject, gameObject.scene);
                }
                // Capture the receipt and its stack in the same synchronous host snapshot.
                pickupResults[owner] = receipt;
                committed = save() != null;
                return committed ? receipt : null;
            }
            finally
            {
                if (!committed)
                {
                    pickupResults[owner] = original;
                    if (remainder)
                    {
                        // Destroy is deferred. Exclude the stack from same-frame retries immediately.
                        remainder.gameObject.SetActive(false);
                        if (Application.isPlaying) Destroy(remainder.gameObject);
                        else DestroyImmediate(remainder.gameObject);
                    }
                }
            }
        }

        private List<FieldRecord> fieldRecords = new List<FieldRecord>();
        internal FieldRecord RecordFor(string id)
        {
            foreach (var record in fieldRecords)
                if (record!=null && record.id==id) return record;
            var fresh=new FieldRecord { id=id };
            fieldRecords.Add(fresh);
            return fresh;
        }

        // World spawn and the corresponding cooldown must appear in the same host snapshot.
        internal bool DepositFieldLoot(int style,Vector3 position,ResourceKind kind,int amount,long expires)
        {
            if (!ready || SandboxNetwork.RequestedMode!=1) return false;
            string id="fc3900"+style.ToString("x2")+Guid.NewGuid().ToString("N").Substring(8);
            var item=DroppedItem.Spawn(position,kind,amount,0,expires,id);
            if (SaveLocal()!=null) return true;
            item.ApplyWorldCount(0);
            return false;
        }

        internal bool TakeSolo(DroppedItem item, PlayerInventory inventory)
        {
            if (!ready || SandboxNetwork.RequestedMode!=0 || !inventory.LocalWorldReady ||
                !item.isActiveAndEnabled || item.gameObject.scene!=gameObject.scene || item.Expired) return false;
            int amount=Mathf.Min(item.Count,inventory.FreeFor(item.Kind));
            if (amount<=0) return false;
            int remaining=item.Count-amount;
            string world=Capture(false,false,item,remaining);
            if (!inventory.SaveHostPickup(item,amount,Path.GetFileName(PathName),world)) return false;
            item.ApplyWorldCount(remaining);
            MarkSaved(world,false);
            return true;
        }

        internal bool TakeLocal(DroppedItem item, PlayerInventory inventory)
        {
            if (!ready || SandboxNetwork.RequestedMode != 1 || !inventory.HostProfileReady ||
                !item.isActiveAndEnabled || item.gameObject.scene != gameObject.scene ||
                retired.ContainsKey(item.WorldId)) return false;
            int amount = Mathf.Min(item.Count, inventory.FreeFor(item.Kind));
            if (amount <= 0) return false;
            int remaining = item.Count - amount;
            string world = Capture(true, false, item, remaining);
            if (!inventory.SaveHostPickup(item, amount, Path.GetFileName(PathName), world)) return false;

            RecordPickup(item.WorldId, remaining, item.ExpiresAt);
            item.ApplyWorldCount(remaining);
            MarkSaved(world, true);
            return true;
        }

        private void RecordPickup(string id, int remaining, long expiresAt)
        {
            if (remaining != 0) return;
            retired[id] = new RetiredDrop { id = id, expiresAt = expiresAt };
            unpublished.Add(id);
        }

        private bool MergeCreations(Dictionary<string,Entry> live, Delta delta, List<Entry> additions = null)
        {
            bool changed=false;
            // Only the host may remove or reduce existing stacks.
            foreach(var entry in delta.upserts)
            {
                if(!Valid(entry) || DroppedItem.FieldStyle(entry.id)>=0 || retired.ContainsKey(entry.id) || live.ContainsKey(entry.id))continue;
                if(live.Count>=2000)break;
                live.Add(entry.id,entry);
                additions?.Add(entry);
                changed=true;
            }
            return changed && live.Count<=2000;
        }

        private List<string> CollectedIds(Delta delta)
        {
            var ids=new List<string>();
            foreach(var entry in delta.upserts)
                if(Valid(entry) && !unpublished.Contains(entry.id) && retired.ContainsKey(entry.id))ids.Add(entry.id);
            return ids;
        }

        public List<string> ApplyDropDelta(string json)
        {
            if(!ready || SandboxNetwork.RequestedMode!=1)return null;
            return CommitCreations(json, SaveLocal);
        }

        private List<string> CommitCreations(string json, Func<string> save)
        {
            var delta = JsonUtility.FromJson<Delta>(json);
            if (delta?.upserts == null || delta.removals == null ||
                delta.upserts.Count + delta.removals.Count > 500) return null;

            // Include uncommitted stacks in the index so retries cannot spawn them twice.
            var additions = new List<Entry>();
            MergeCreations(Index(Capture()), delta, additions);
            foreach (var entry in additions)
            {
                unpublished.Add(entry.id);
                var item = DroppedItem.Spawn(entry.position, entry.kind, entry.count,
                    entry.durability, entry.expiresAt, entry.id);
                if (item.gameObject.scene != gameObject.scene)
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(item.gameObject, gameObject.scene);
                item.transform.rotation = entry.rotation;
            }
            if (unpublished.Count != 0 && save() == null) return null;
            // A retry can arrive after another player has taken the entire stack.
            return CollectedIds(delta);
        }

        public static string WithCollectedIds(string snapshot,List<string> ids)
        {
            if(ids.Count==0)return snapshot;
            var reply=JsonUtility.FromJson<DropReply>(snapshot);
            reply.collected=ids;
            return JsonUtility.ToJson(reply);
        }
        private static bool ValidId(string id) =>
            id != null && id.Length == 32 && Guid.TryParseExact(id, "N", out var value) && value != Guid.Empty;

        private static bool ValidStack(Entry entry) =>
            entry != null && entry.count > 0 && entry.count <= 1000 && entry.expiresAt > 0 &&
            Enum.IsDefined(typeof(ResourceKind), entry.kind) &&
            !float.IsNaN(entry.position.sqrMagnitude) && !float.IsInfinity(entry.position.sqrMagnitude);

        private static bool Valid(Entry entry) =>
            ValidStack(entry) && ValidId(entry.id) && entry.expiresAt > DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        private static bool ValidNetworkRotation(Quaternion rotation)
        {
            if (float.IsNaN(rotation.x) || float.IsInfinity(rotation.x) ||
                float.IsNaN(rotation.y) || float.IsInfinity(rotation.y) ||
                float.IsNaN(rotation.z) || float.IsInfinity(rotation.z) ||
                float.IsNaN(rotation.w) || float.IsInfinity(rotation.w)) return false;
            float magnitudeSquared = rotation.x * rotation.x + rotation.y * rotation.y +
                                     rotation.z * rotation.z + rotation.w * rotation.w;
            return !float.IsNaN(magnitudeSquared) && !float.IsInfinity(magnitudeSquared) &&
                   magnitudeSquared >= 0.25f && magnitudeSquared <= 4f;
        }

        private static bool TryReadNetworkSnapshot(string json, string sceneName, out DropReply state)
        {
            state = null;
            if (!SandboxNetwork.FitsWorldMessage(json)) return false;
            try { state = JsonUtility.FromJson<DropReply>(json); }
            catch (ArgumentException) { return false; }
            if (state?.drops == null || state.scene != sceneName || state.drops.Count > 2000) return false;

            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in state.drops)
            {
                // Validate the entire authoritative snapshot before reconciliation. Skipping
                // a malformed entry while returning success could mark initial sync ready
                // with a silently lost item; repeated IDs could spawn duplicate objects.
                if (!ValidStack(entry) || !ValidId(entry.id) ||
                    !ValidNetworkRotation(entry.rotation) || !ids.Add(entry.id))
                {
                    state = null;
                    return false;
                }
            }
            if (state.collected != null)
            {
                if (state.collected.Count > 2000) { state = null; return false; }
                foreach (string id in state.collected)
                    if (!ValidId(id) || !ids.Add(id)) { state = null; return false; }
            }
            return true;
        }

#if UNITY_EDITOR
        internal static void CheckNetworkSnapshotValidation()
        {
            long expiresAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 1800;
            string id = Guid.NewGuid().ToString("N");
            var valid = new DropReply
            {
                scene = "Island 39",
                drops = new List<Entry>
                {
                    new Entry { id = id, kind = ResourceKind.Wood, count = 2, expiresAt = expiresAt,
                        position = Vector3.zero, rotation = Quaternion.identity }
                }
            };
            string json = JsonUtility.ToJson(valid);
            if (!TryReadNetworkSnapshot(json, "Island 39", out _) ||
                TryReadNetworkSnapshot("{", "Island 39", out _) ||
                TryReadNetworkSnapshot(json, "Other Island", out _))
                throw new InvalidOperationException("Проверка формата начального снимка предметов");

            valid.drops.Add(new Entry { id = id.ToUpperInvariant(), kind = ResourceKind.Stone,
                count = 1, expiresAt = expiresAt, position = Vector3.one, rotation = Quaternion.identity });
            if (TryReadNetworkSnapshot(JsonUtility.ToJson(valid), "Island 39", out _))
                throw new InvalidOperationException("Повторный ID предмета прошёл проверку снимка");

            valid.drops.RemoveAt(1);
            valid.drops[0].count = 0;
            if (TryReadNetworkSnapshot(JsonUtility.ToJson(valid), "Island 39", out _))
                throw new InvalidOperationException("Некорректное количество предметов прошло проверку снимка");

            valid.drops[0].count = 2;
            valid.drops[0].rotation = default;
            if (TryReadNetworkSnapshot(JsonUtility.ToJson(valid), "Island 39", out _))
                throw new InvalidOperationException("Некорректный поворот предмета прошёл проверку снимка");

            valid.drops[0].rotation = Quaternion.identity;
            valid.collected = new List<string> { "invalid-id" };
            if (TryReadNetworkSnapshot(JsonUtility.ToJson(valid), "Island 39", out _))
                throw new InvalidOperationException("Некорректный ID подбора прошёл проверку снимка");
        }
#endif

#if UNITY_EDITOR
        internal static void CheckNetworkRotationValidation()
        {
            if (!ValidNetworkRotation(Quaternion.identity) ||
                !ValidNetworkRotation(new Quaternion(0.5f, 0, 0, 0)) ||
                !ValidNetworkRotation(new Quaternion(2, 0, 0, 0)) ||
                ValidNetworkRotation(default) ||
                ValidNetworkRotation(new Quaternion(float.NaN, 0, 0, 1)) ||
                ValidNetworkRotation(new Quaternion(2.01f, 0, 0, 0)))
                throw new InvalidOperationException("Проверка сетевого поворота выброшенного предмета");
        }
#endif

        public bool ApplyNetworkDrops(string json)
        {
            if(!ready)return false;
            if (!TryReadNetworkSnapshot(json, gameObject.scene.name, out var state)) return false;
            var existing=new Dictionary<string,DroppedItem>(StringComparer.OrdinalIgnoreCase);
            foreach(var item in FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
                if(item.gameObject.scene==gameObject.scene&&!string.IsNullOrEmpty(item.WorldId))existing[item.WorldId]=item;
            Reconcile(state,existing);
            return true;
        }

        private void Reconcile(DropReply state, Dictionary<string,DroppedItem> existing)
        {
            if(pending.Count>0)ConfirmCreations(state);
            foreach(var e in state.drops)
            {
                if(!Valid(e))continue;
                if(existing.TryGetValue(e.id,out var item)){item.ApplyWorldCount(e.count);existing.Remove(e.id);}
                else {item=DroppedItem.Spawn(e.position,e.kind,e.count,e.durability,e.expiresAt,e.id);item.transform.rotation=e.rotation;}
            }
            foreach(var item in existing.Values)
                if(!pending.ContainsKey(item.WorldId))item.ApplyWorldCount(0);
        }
        private string Capture(bool hostSave=false, bool forNetwork=false, DroppedItem taking=null, int remaining=0)
        {
            State state;
            if(hostSave)
            {
                var history=new List<RetiredDrop>(retired.Values);
                long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                history.RemoveAll(entry=>entry.expiresAt<=now && retired.Remove(entry.id));
                if (taking && remaining == 0)
                    history.Add(new RetiredDrop { id = taking.WorldId, expiresAt = taking.ExpiresAt });
                state=new HostState{expeditions=fieldRecords, retired=history, pickups=new List<PickupTransaction>(pickupResults.Values)};
            }
            else state=new State();
            state.scene=gameObject.scene.name;
            foreach(var item in FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
                if(item.gameObject.scene==gameObject.scene&&item.Count>0&&!item.Expired &&
                    (!forNetwork || !unpublished.Contains(item.WorldId)))
                {
                    if (item == taking && remaining == 0) continue;
                    var entry = Describe(item);
                    if (item == taking) entry.count = remaining;
                    state.drops.Add(entry);
                }
            state.drops.Sort((a,b)=>{int x=a.position.x.CompareTo(b.position.x);if(x!=0)return x;int y=a.position.y.CompareTo(b.position.y);return y!=0?y:a.position.z.CompareTo(b.position.z);});
            return JsonUtility.ToJson(state);
        }
        private string SaveLocal()
        {
#if UNITY_EDITOR
            if (deathPersistenceSaveOverride != null) return deathPersistenceSaveOverride();
#endif
            if(!ready||SandboxNetwork.RequestedMode==2)return null;
            if (SandboxNetwork.RequestedMode==0 && GetComponent<PlayerInventory>() is PlayerInventory owner &&
                !owner.FlushHostPickup()) return null;
            if (SandboxNetwork.RequestedMode == 1)
            {
                var inventory = GetComponent<PlayerInventory>();
                if (!inventory || !inventory.HostProfileReady || !inventory.FlushHostPickup()) return null;
            }
            return SaveSnapshot(SandboxNetwork.RequestedMode == 1, WriteLocal);
        }

        private string SaveSnapshot(bool host, Func<string, bool> write)
        {
            string json = Capture(host);
            if (json != lastLocal && !write(json)) return null;
            MarkSaved(json, host);
            return json;
        }

        private void MarkSaved(string json, bool host)
        {
            lastLocal = json;
            if (host)
            {
                unsavedGrants.Clear();
                unpublished.Clear();
            }
        }

        private bool WriteLocal(string json)
        {
            try
            {
                return WriteSnapshot(PathName, json, SandboxNetwork.RequestedMode == 1);
            }
            catch(Exception e){Debug.LogWarning("Ошибка записи предметов: "+e.Message);return false;}
        }

        private static bool WriteSnapshot(string path, string json, bool host)
        {
            File.WriteAllText(path + ".tmp", json);
            // A normal save rotates the previous world into .bak. Revoke recovery
            // before replacement so a crash cannot authorize an older snapshot.
            if (host) File.Delete(path + ".hash");
            if (File.Exists(path)) File.Replace(path + ".tmp", path, path + ".bak");
            else File.Move(path + ".tmp", path);
            return true;
        }
#if UNITY_EDITOR
        internal void CheckProfileRejection(PlayerInventory inventory, Action reject, string path)
        {
            var startup = RestoreDrops(inventory, path);
            SandboxNetwork.CheckAdmission(gameObject, "профиль и станции", inventory, () =>
            {
                if (!startup.MoveNext() || !WaitingForProfile || ready || SaveLocal() != null)
                    throw new InvalidOperationException("Предметы доступны до загрузки профиля");
                reject();
                if (startup.MoveNext() || WaitingForProfile || !ProfileRejected || ready ||
                    NetworkDrops() != null || SaveLocal() != null)
                    throw new InvalidOperationException("Предметы доступны после отказа профиля");
            });
            ProfileRejected = false;
        }

        internal void CheckProfileSuccess(PlayerInventory inventory, Action accept, string path)
        {
            int previous = SandboxNetwork.RequestedMode;
            try
            {
                SandboxNetwork.RequestedMode = 1;
                // The test root has no inventory, so SaveLocal cannot write a real profile.
                var startup = RestoreDrops(inventory, path);
                if (!startup.MoveNext() || !WaitingForProfile || ready)
                    throw new InvalidOperationException("Пропущено ожидание профиля");
                accept();
                if (startup.MoveNext() || WaitingForProfile || ProfileRejected || !ready)
                    throw new InvalidOperationException("Не загружены предметы после допуска профиля");
            }
            finally
            {
                ready = false;
                SandboxNetwork.RequestedMode = previous;
            }
        }

        public static void CheckHostWorldRecovery()
        {
            string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var root = new GameObject("Проверка копии мира хоста");
            var item = DroppedItem.Spawn(Vector3.zero, ResourceKind.Wood, 7, -1);
            try
            {
                string componentPath = Path.Combine(directory, "component.json");
                if (SandboxNetwork.ReadHostFile(componentPath) != null)
                    throw new InvalidOperationException("Ошибка создания нового мира");
                foreach (string suffix in new[] { ".bak", ".tmp" })
                {
                    File.WriteAllText(componentPath + suffix, "copy");
                    try
                    {
                        SandboxNetwork.ReadHostFile(componentPath);
                        throw new InvalidOperationException("Пропажа основного файла не обнаружена");
                    }
                    catch (InvalidDataException) { }
                    if (File.ReadAllText(componentPath + suffix) != "copy")
                        throw new InvalidOperationException("Изменена оставшаяся копия");
                    File.Delete(componentPath + suffix);
                }
                SandboxNetwork.CheckSessionStartup(root, false);
                var host = root.AddComponent<DropPersistence>();
                string path = Path.Combine(directory, "sandbox-drops-test.json");
                string scene = root.scene.name;
                string before = host.Capture(true);
                if (host.LoadHostWorld(path, scene) != null || !Index(before).ContainsKey(item.WorldId))
                    throw new InvalidOperationException("Ошибка начального состояния мира");

                void RejectStale()
                {
                    try
                    {
                        host.LoadHostWorld(path, scene);
                        throw new InvalidOperationException("Принята устаревшая копия мира");
                    }
                    catch (InvalidDataException) { }
                    SandboxNetwork.CheckSessionStartup(root, false);
                    if (host.Ready || host.SaveLocal() != null || File.ReadAllText(path + ".bak") != before)
                        throw new InvalidOperationException("Изменена копия после отказа загрузки");
                }

                foreach (int remaining in new[] { 4, 0 })
                {
                    string after = host.Capture(true, false, item, remaining);
                    File.WriteAllText(path + ".hash", Hash128.Compute(after).ToString());
                    File.WriteAllText(path + ".bak", before);
                    File.WriteAllText(path, "повреждено");
                    RejectStale();
                    File.WriteAllText(path + ".bak", after);
                    foreach (string damaged in new[] { "повреждено", before, null })
                    {
                        if (damaged == null) File.Delete(path);
                        else File.WriteAllText(path, damaged);
                        var state = host.LoadHostWorld(path, scene);
                        var entry = state.drops.Find(drop => drop.id == item.WorldId);
                        if ((entry?.count ?? 0) != remaining ||
                            host.retired.ContainsKey(item.WorldId) != (remaining == 0) ||
                            File.ReadAllText(path) != after || File.ReadAllText(path + ".bak") != after)
                            throw new InvalidOperationException("Откат подбора при восстановлении мира");
                    }
                }

                var profile = new GameObject("Проверка загрузки предметов LAN");
                profile.SetActive(false);
                try { profile.AddComponent<PlayerInventory>().CheckDropStartup(host, componentPath + ".empty"); }
                finally { DestroyImmediate(profile); }

                host.ready = true;
                try { SandboxNetwork.CheckSessionStartup(root, true); }
                finally { host.ready = false; }

                WriteSnapshot(path, before, true);
                if (File.Exists(path + ".hash") || host.LoadHostWorld(path, scene) == null)
                    throw new InvalidOperationException("Ошибка смены снимка мира");
                File.Delete(path);
                File.WriteAllText(path + ".bak", before);
                RejectStale();
            }
            finally
            {
                DestroyImmediate(item.gameObject);
                DestroyImmediate(root);
                Directory.Delete(directory, true);
            }
        }

        public static void CheckLocalHostCounts()
        {
            var root = new GameObject("Проверка локального подбора");
            var item = DroppedItem.Spawn(Vector3.zero, ResourceKind.Wood, 7, -1);
            try
            {
                var host = root.AddComponent<DropPersistence>();
                foreach (int remaining in new[] { 4, 0 })
                {
                    var json = host.Capture(true, false, item, remaining);
                    var state = host.ReadHostState(json, root.scene.name);
                    var entry = state?.drops.Find(drop => drop.id == item.WorldId);
                    if (state == null || item.Count != 7 || (entry?.count ?? 0) != remaining ||
                        host.retired.ContainsKey(item.WorldId) != (remaining == 0))
                        throw new InvalidOperationException("Ошибка снимка локального подбора");
                }
            }
            finally
            {
                DestroyImmediate(item.gameObject);
                DestroyImmediate(root);
            }
        }

        public static void CheckHostDrops()
        {
            var obj = new GameObject("Проверка восстановления стопок");
            try
            {
                var host = obj.AddComponent<DropPersistence>();
                const long now = 100;
                const string scene = "Island";
                const string id = "abcdef0123456789abcdef0123456789";
                string upper = id.ToUpperInvariant();
                string Stack(string key, int count = 4) =>
                    "{"+ (key == null ? "" : "\"id\":\"" + key + "\",") +
                    "\"kind\":" + (int)ResourceKind.Wood + ",\"count\":" + count + ",\"expiresAt\":200}";
                string Removed(string key, long expiry = 200) =>
                    "{\"id\":\"" + key + "\",\"expiresAt\":" + expiry + "}";
                string FileOf(string stacks, string history = null) =>
                    "{\"scene\":\"Island\",\"drops\":[" + stacks + "]" +
                    (history == null ? "" : ",\"retired\":[" + history + "]") + "}";

                var legacy = host.ReadHostState(FileOf(Stack(null) + "," + Stack(null)), scene, now);
                if (legacy == null || legacy.drops.Count != 2 || !ValidId(legacy.drops[0].id) ||
                    !ValidId(legacy.drops[1].id) || legacy.drops[0].id == legacy.drops[1].id ||
                    host.ReadHostState(FileOf(Stack(id)), scene, now)?.drops[0].id != id ||
                    host.ReadHostState(FileOf(Stack(id), Removed(upper, now)), scene, now) == null ||
                    host.retired.Count != 0)
                    throw new InvalidOperationException("Старые стопки и истёкшая история");

                if (host.ReadHostState(FileOf("", Removed(id)), scene, now) == null)
                    throw new InvalidOperationException("Восстановление истории");
                var original = host.retired[id];
                void Reject(string json)
                {
                    if (host.ReadHostState(json, scene, now) != null || host.retired.Count != 1 ||
                        host.retired[id] != original || host.Ready || host.SaveLocal() != null)
                        throw new InvalidOperationException("Принят повреждённый снимок стопок");
                }

                Reject(FileOf(Stack(id) + "," + Stack(upper)));
                Reject(FileOf(Stack(id) + "," + Stack(null)));
                Reject(FileOf(Stack(null), ""));
                Reject(FileOf(Stack(id), Removed(upper)));
                Reject(FileOf("", Removed(id) + "," + Removed(upper, now)));
                Reject(FileOf("", Removed(id, 0)));
                Reject(FileOf(Stack(id, 0)));
                Reject(FileOf(Stack(id, 1001)));
                foreach (string key in new[] { "", "bad", id + " ", Guid.Empty.ToString("N") })
                {
                    Reject(FileOf(Stack(key)));
                    Reject(FileOf("", Removed(key)));
                }
                Reject("{\"scene\":\"Island\"}");
                Reject("{\"scene\":\"Island\",\"drops\":null}");
                Reject("{\"scene\":\"Island\",\"drops\":[],\"drops\":[]}");
                Reject("{\"scene\":\"Island\",\"drops\":[],\"retired\":{}}");
                Reject("{\"scene\":\"Island\",\"drops\":[],\"retired\":[],\"retired\":[]}");
            }
            finally { DestroyImmediate(obj); }
        }

        public static void CheckHostJournal()
        {
            var obj = new GameObject("Проверка журнала выдач");
            try
            {
                var host = obj.AddComponent<DropPersistence>();
                const string scene = "Island";
                string id = Guid.NewGuid().ToString("N");
                PickupTransaction Request(ulong owner, ulong sequence = 1, string endpoint = null)
                {
                    var request = new PickupTransaction(owner, endpoint);
                    if (!request.Begin(sequence, id, ResourceKind.Wood, 4))
                        throw new InvalidOperationException("Создание запроса");
                    return request;
                }
                PickupTransaction Miss(ulong owner, ulong sequence = 1, string endpoint = null)
                {
                    var result = Request(owner, sequence, endpoint);
                    result.Resolve(null);
                    return result;
                }
                string SnapshotOf(params PickupTransaction[] records) =>
                    JsonUtility.ToJson(new HostState { scene = scene, pickups = new List<PickupTransaction>(records) });

                var legacy = JsonUtility.ToJson(new State { scene = scene });
                var closed = Miss(8);
                closed.Settle(1, 0);
                if (host.ReadHostState(legacy, scene) == null ||
                    host.ReadHostState(SnapshotOf(), scene) == null ||
                    host.ReadHostState(SnapshotOf(Miss(7), closed), scene) == null ||
                    host.GetResult(7) == null || host.GetResult(8)?.Settled != true)
                    throw new InvalidOperationException("Совместимость журнала хоста");

                var original = host.GetResult(7);
                host.unsavedGrants.Add(7);
                host.RecordPickup(id, 0, DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 1800);
                void Reject(string json)
                {
                    if (host.ReadHostState(json, scene) != null || host.GetResult(7) != original ||
                        host.GetResult(9) != null || !host.retired.ContainsKey(id) ||
                        !host.unsavedGrants.Contains(7) || host.Ready || host.SaveLocal() != null)
                        throw new InvalidOperationException("Повреждённый журнал изменил состояние хоста");
                }

                Reject(SnapshotOf(Miss(9), Miss(9, 2)));
                Reject(SnapshotOf(Miss(9), Miss(0)));
                Reject(SnapshotOf(Request(9)));
                Reject(SnapshotOf(Miss(9, 1, "client")));
                Reject(SnapshotOf(new PickupTransaction(9)));
                var invalid = Miss(9);
                invalid.RecordOverflow(1);
                Reject(SnapshotOf(invalid));
                var missingExpiry = Request(9);
                missingExpiry.Complete(1, id, ResourceKind.Wood, 2, 37);
                Reject(SnapshotOf(missingExpiry));
                Reject("{\"scene\":\"Island\",\"drops\":[],\"pickups\":null}");
                Reject("{\"scene\":\"Island\",\"drops\":[],\"pickups\":{}}");
                Reject("{\"scene\":\"Island\",\"drops\":[],\"pickups\":[],\"pickups\":[]}");
                Reject(legacy.Replace(scene, "Other"));
            }
            finally { DestroyImmediate(obj); }
        }

        public static void CheckGrantRecovery()
        {
            foreach (int capacity in new[] { 4, 10 })
            foreach (bool autosave in new[] { false, true })
            {
                var obj = new GameObject("Проверка записи выдачи");
                var host = obj.AddComponent<DropPersistence>();
                var source = DroppedItem.Spawn(Vector3.zero, ResourceKind.Wood, 10, 37);
                string id = source.WorldId;
                long expiry = source.ExpiresAt;
                try
                {
                    bool fail = true;
                    int attempts = 0;
                    string saved = null;
                    string Save() => host.SaveSnapshot(true, json =>
                    {
                        attempts++;
                        var state = JsonUtility.FromJson<HostState>(json);
                        var stack = state.drops.Find(entry => entry.id == id);
                        var grant = state.pickups[0];
                        if ((capacity == 10 ? stack != null : stack == null || stack.count != 10 - capacity) ||
                            state.retired.Exists(entry => entry.id == id) != (capacity == 10) ||
                            grant.Count != capacity || grant.Durability != 37 || grant.ExpiresAt != expiry ||
                            grant.Pending || grant.Settled || grant.Owner != 7)
                            throw new InvalidOperationException("Снимок выдачи и остатка");
                        if (fail) return false;
                        saved = json;
                        return true;
                    });
                    string UnexpectedSave() => throw new InvalidOperationException("Лишняя запись выдачи");
                    PickupTransaction Request(Func<string> save) =>
                        host.CommitGrant(7, 1, id, ResourceKind.Wood, capacity, Vector3.zero, save);

                    if (Request(Save) != null || Request(Save) != null || attempts != 2 ||
                        host.CommitReturn(7, 1, 0, UnexpectedSave) != null ||
                        host.CommitGrant(7, 1, id, ResourceKind.Wood, capacity + 1, null, UnexpectedSave) != null ||
                        host.CommitGrant(7, 2, id, ResourceKind.Wood, capacity, null, UnexpectedSave) != null)
                        throw new InvalidOperationException("Повтор до сохранения выдачи");

                    fail = false;
                    if (autosave) Save();
                    var result = autosave ? Request(UnexpectedSave) : Request(Save);
                    if (result == null || attempts != 3 || saved == null || Request(UnexpectedSave) != result)
                        throw new InvalidOperationException("Повтор после сохранения выдачи");

                    if (host.ReadHostState(saved, obj.scene.name) == null)
                        throw new InvalidOperationException("Загрузка выдачи");
                    var replay = Request(UnexpectedSave);
                    if (replay == null || replay.Count != capacity || replay.Durability != 37 ||
                        host.retired.ContainsKey(id) != (capacity == 10) ||
                        (capacity == 10 ? source && source.gameObject.activeSelf : !source || source.Count != 6))
                        throw new InvalidOperationException("Восстановление выдачи без повторного списания");
                }
                finally
                {
                    if (source) DestroyImmediate(source.gameObject);
                    DestroyImmediate(obj);
                }
            }
        }

        public static void CheckReturnRecovery()
        {
            foreach (int amount in new[] { 0, 2, 4 })
            {
                var obj = new GameObject("Проверка записи возврата");
                var host = obj.AddComponent<DropPersistence>();
                var source = DroppedItem.Spawn(Vector3.zero, ResourceKind.Wood, 10, 37);
                var created = new HashSet<string>();
                try
                {
                    var grant = new PickupTransaction(7);
                    if (!grant.Begin(1, source.WorldId, source.Kind, 4))
                        throw new InvalidOperationException("Начало подбора");
                    grant.Resolve(source);
                    host.pickupResults[7] = grant;
                    var baseline = Index(host.Capture(true));
                    string saved = null;
                    string CaptureAttempt(bool fail)
                    {
                        var json = host.Capture(true);
                        var state = JsonUtility.FromJson<HostState>(json);
                        var added = state.drops.FindAll(entry => !baseline.ContainsKey(entry.id));
                        foreach (var entry in added) created.Add(entry.id);
                        if (added.Count != (amount == 0 ? 0 : 1) ||
                            (amount > 0 && (added[0].count != amount || added[0].kind != source.Kind ||
                                added[0].durability != source.Durability || added[0].expiresAt != source.ExpiresAt)) ||
                            !state.pickups[0].Settled || state.pickups[0].Overflow != amount)
                            throw new InvalidOperationException("Остаток и квитанция в снимке");
                        if (fail) return null;
                        saved = json;
                        return json;
                    }

                    if (host.CommitReturn(7, 1, amount, () => CaptureAttempt(true)) != null ||
                        host.GetResult(7) != grant || grant.Settled || Index(host.Capture(true)).Count != baseline.Count)
                        throw new InvalidOperationException("Откат после ошибки записи возврата");
                    if (host.CommitReturn(7, 1, amount, () => CaptureAttempt(false)) == null || saved == null)
                        throw new InvalidOperationException("Повтор записи возврата");

                    if (host.ReadHostState(saved, obj.scene.name) == null)
                        throw new InvalidOperationException("Загрузка возврата");
                    var restored = host.GetResult(7);
                    string UnexpectedWrite() => throw new InvalidOperationException("Повторная запись квитанции");
                    if (host.CommitReturn(7, 1, amount, UnexpectedWrite) != restored ||
                        host.CommitReturn(7, 1, amount + 1, UnexpectedWrite) != null ||
                        host.CommitReturn(7, 2, amount, UnexpectedWrite) != null ||
                        Index(host.Capture(true)).Count != baseline.Count + (amount == 0 ? 0 : 1))
                        throw new InvalidOperationException("Повтор после потери подтверждения");
                }
                finally
                {
                    foreach (var item in FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
                        if (created.Contains(item.WorldId)) DestroyImmediate(item.gameObject);
                    DestroyImmediate(source.gameObject);
                    DestroyImmediate(obj);
                }
            }
        }

        public static void CheckPendingDrops()
        {
            var obj=new GameObject("Проверка очереди выбросов");
            var item=DroppedItem.Spawn(Vector3.zero,ResourceKind.Wood,10,-1);
            try
            {
                var client=obj.AddComponent<DropPersistence>();
                var host=obj.AddComponent<DropPersistence>();
                var existing=new Dictionary<string,DroppedItem>{{item.WorldId,item}};
                client.TrackCreation(item);
                var empty=JsonUtility.ToJson(new State());
                client.Reconcile(JsonUtility.FromJson<DropReply>(empty),existing);
                string first=client.PendingDelta();
                if(item.Count!=10 || first==null)
                    throw new InvalidOperationException("Снимок до первой отправки");

                var live=Index(empty);
                if(!host.MergeCreations(live,JsonUtility.FromJson<Delta>(first)))
                    throw new InvalidOperationException("Хост не принял выброс");
                // Lose the first reply. A different player takes everything.
                live.Clear();
                host.RecordPickup(item.WorldId,0,item.ExpiresAt);
                client.Reconcile(JsonUtility.FromJson<DropReply>(empty),existing);
                string retry=client.PendingDelta();
                if(retry!=first)throw new InvalidOperationException("Изменение повторной отправки");
                var delta=JsonUtility.FromJson<Delta>(retry);
                if(host.MergeCreations(live,delta))throw new InvalidOperationException("Повторное создание");
                // The client replica shares this test scene but is absent on the host.
                item.gameObject.SetActive(false);
                host.SaveSnapshot(true, _ => true);
                item.gameObject.SetActive(true);
                var reply=WithCollectedIds(empty,host.CollectedIds(delta));
                client.ConfirmCreations(JsonUtility.FromJson<DropReply>(reply));
                if(client.PendingDelta()!=null)throw new InvalidOperationException("Нет подтверждения подбора");

                client.TrackCreation(item);
                var partial=Describe(item);
                partial.count=3;
                client.Reconcile(new DropReply{drops=new List<Entry>{partial}},existing);
                if(item.Count!=3 || client.PendingDelta()!=null)
                    throw new InvalidOperationException("Подтверждение после частичного подбора");
            }
            finally
            {
                DestroyImmediate(item.gameObject);
                DestroyImmediate(obj);
            }
        }

        public static void CheckCreationRecovery()
        {
            CheckCreationRecovery(false);
            CheckCreationRecovery(true);
        }

        private static void CheckCreationRecovery(bool autosave)
        {
            var obj = new GameObject("Проверка записи выброса");
            string id = Guid.NewGuid().ToString("N");
            List<DroppedItem> Matches() => new List<DroppedItem>(
                FindObjectsByType<DroppedItem>(FindObjectsSortMode.None)).FindAll(item => item.WorldId == id);
            try
            {
                var host = obj.AddComponent<DropPersistence>();
                host.ready = true;
                var client = obj.AddComponent<DropPersistence>();
                var entry = new Entry { id = id, count = 8, kind = ResourceKind.Wood,
                    expiresAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 1800, rotation = Quaternion.identity };
                client.pending.Add(id, entry);
                client.sendOrder.Enqueue(id);
                string wire = client.PendingDelta();
                int writes = 0;
                bool writable = false;
                string disk = null;
                string Save() => host.SaveSnapshot(true, json =>
                {
                    writes++;
                    if (!writable) return false;
                    disk = json;
                    return true;
                });

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    if (host.CommitCreations(wire, Save) != null || Matches().Count != 1)
                        throw new InvalidOperationException("Сбой записи или повтор выброса");
                    client.ConfirmCreations(JsonUtility.FromJson<DropReply>(host.NetworkDrops()));
                    if (client.PendingDelta() != wire || writes != attempt + 1)
                        throw new InvalidOperationException("Преждевременное подтверждение выброса");
                }
                Matches()[0].ApplyWorldCount(3);
                writable = true;
                if ((autosave && Save() == null) ||
                    host.CommitCreations(wire, Save) == null || Index(disk)[id].count != 3 ||
                    host.CommitCreations(wire, Save) == null || writes != 3 || Matches().Count != 1 ||
                    Index(host.NetworkDrops())[id].count != 3)
                    throw new InvalidOperationException("Повтор после автосохранения");
                client.ConfirmCreations(JsonUtility.FromJson<DropReply>(host.NetworkDrops()));
                if (client.PendingDelta() != null)
                    throw new InvalidOperationException("Нет подтверждения записи");

                Matches()[0].ApplyWorldCount(0);
                host.RecordPickup(id, 0, entry.expiresAt);
                writable = false;
                if (host.CommitCreations(wire, Save) != null || Matches().Count != 0)
                    throw new InvalidOperationException("Подтверждение несохранённого подбора");
                writable = true;
                var collected = host.CommitCreations(wire, Save);
                if (collected == null || collected.Count != 1 || collected[0] != id ||
                    writes != 5 || Matches().Count != 0 || Index(disk).ContainsKey(id))
                    throw new InvalidOperationException("Повтор после записи подбора");
            }
            finally
            {
                foreach (var item in Matches()) DestroyImmediate(item.gameObject);
                DestroyImmediate(obj);
            }
        }

        public static void CheckDropReplay()
        {
            var obj=new GameObject("Проверка повторного создания предметов");
            try
            {
                var host=obj.AddComponent<DropPersistence>();
                long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                string id=Guid.NewGuid().ToString("N");
                var entry=new Entry{id=id,kind=ResourceKind.Wood,count=10,expiresAt=now+1800};
                var delta=new Delta();
                delta.upserts.Add(entry);
                string wire=JsonUtility.ToJson(delta);
                var live=Index(JsonUtility.ToJson(new State()));
                if (host.ReadHostState(JsonUtility.ToJson(new State { scene = obj.scene.name }), obj.scene.name, now) == null)
                    throw new InvalidOperationException("Старое сохранение");
                if(!host.MergeCreations(live,JsonUtility.FromJson<Delta>(wire)))
                    throw new InvalidOperationException("Создание после загрузки старого сохранения");
                live[id].count=6;
                host.RecordPickup(id,6,entry.expiresAt);
                if(host.MergeCreations(live,delta) || live[id].count!=6 || host.retired.Count!=0)
                    throw new InvalidOperationException("Повтор после частичного подбора");
                live.Remove(id);
                host.RecordPickup(id,0,entry.expiresAt);
                if(host.MergeCreations(live,JsonUtility.FromJson<Delta>(wire)) || live.Count!=0)
                    throw new InvalidOperationException("Повтор после полного подбора");

                var saved = host.Capture(true);
                if (host.ReadHostState(saved, obj.scene.name, now) == null)
                    throw new InvalidOperationException("Загрузка истории подбора");
                entry.id=id.ToUpperInvariant();
                if(host.MergeCreations(live,delta) || host.retired.Count!=1)
                    throw new InvalidOperationException("Повтор после загрузки или смены регистра");
                if (host.ReadHostState(saved, obj.scene.name, entry.expiresAt) == null)
                    throw new InvalidOperationException("Загрузка истёкшей истории");
                entry.expiresAt=now;
                if(host.retired.Count!=0 || host.MergeCreations(live,delta))
                    throw new InvalidOperationException("Истечение срока жизни стопки");
            }
            finally { DestroyImmediate(obj); }
        }

        public static void CheckDeathJournalRecovery()
        {
            int previousMode = SandboxNetwork.RequestedMode;
            var root = new GameObject("Проверка восстановления потери при смерти");
            try
            {
                SandboxNetwork.RequestedMode = 0;
                var inventory = root.AddComponent<PlayerInventory>();
                inventory.EditorSaveReady = true;
                inventory.deathSaveOverride = () => true;
                string id = Guid.NewGuid().ToString("N");
                inventory.EditorSetDeathJournal(new PlayerInventory.DeathDropRecord
                {
                    id = id, position = new Vector3(3, 1, -2), kind = ResourceKind.Wood,
                    count = 7, durability = 0, expiresAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 1800
                });
                var persistence = root.AddComponent<DropPersistence>();
                persistence.ready = true;
                int writes = 0;
                persistence.deathPersistenceSaveOverride = () => ++writes > 1 ? "world committed" : null;

                persistence.ProcessDeathJournal();
                int count = 0;
                foreach (var item in FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
                    if (item && item.WorldId == id) count++;
                if (inventory.EditorPendingDeathDropCount != 1 || count != 1)
                    throw new InvalidOperationException("Отказ записи мира должен оставить журнал и одну стопку для повтора");

                persistence.ProcessDeathJournal();
                count = 0;
                foreach (var item in FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
                    if (item && item.WorldId == id) count++;
                if (inventory.EditorPendingDeathDropCount != 0 || count != 1 || writes != 2)
                    throw new InvalidOperationException("Повтор должен сохранить одну стопку и закрыть журнал профиля");

                persistence.ProcessDeathJournal();
                count = 0;
                foreach (var item in FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
                    if (item && item.WorldId == id) count++;
                if (count != 1 || writes != 2)
                    throw new InvalidOperationException("Повтор закрытой смерти создал дубликат");
            }
            finally
            {
                foreach (var item in FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
                    if (item && item.gameObject.scene == root.scene) item.ApplyWorldCount(0);
                if (root) DestroyImmediate(root);
                SandboxNetwork.RequestedMode = previousMode;
            }
        }
#endif
        private void Update()
        {
            if(!ready||Time.unscaledTime<next)return;
            next=Time.unscaledTime+5;
            ProcessDeathJournal();
            string json=SaveLocal();
        }
        private void OnApplicationPause(bool paused){if(paused)SaveLocal();}
        private void OnApplicationQuit(){SaveLocal();}
    }
}
