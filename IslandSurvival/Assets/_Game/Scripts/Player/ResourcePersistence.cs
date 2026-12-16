using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using IslandSurvival.UI;

namespace IslandSurvival.Player
{
    public sealed class ResourcePersistence : MonoBehaviour
    {
        [Serializable] private class Entry {public string id;public int remaining;public long respawnAt;}
        [Serializable] private class State {public string scene;public List<Entry> nodes;}
        [Serializable] private class Snapshot {public long revision;public State payload;}
        [Serializable] private class HarvestTransaction
        {
            public string id, scene, node;
            public ResourceKind kind;
            public int amount, previousRemaining, remaining;
            public long respawnAt;
        }
        private readonly Dictionary<string,ResourceNode> nodes=new Dictionary<string,ResourceNode>();
        private readonly Dictionary<string,int> initial=new Dictionary<string,int>();
        private bool ready,busy,remote;
        private bool nodesInitialized;
        private bool harvestPending;
        private long revision;
        private float next;
        private string lastLocal,lastRemote;
        private const int InitialRespawnOverlapCapacity = 32;
        private const int MaximumRespawnOverlapCapacity = 256;
        private Collider[] respawnOverlapHits = new Collider[InitialRespawnOverlapCapacity];
#if UNITY_EDITOR
        internal Func<bool> resourceSaveOverride;
        internal Func<bool> resourceRecoveryOverride;
        internal Func<bool> harvestJournalDeleteOverride;
#endif
        internal readonly HostWorldStartup Startup = new();
        private string hostResourcePath;
        private string PathName => hostResourcePath ?? PersistencePaths.WorldSnapshotPath("resources",
            gameObject.scene.name, SandboxNetwork.RequestedMode != 0, LocalSession.Active ? LocalSession.PlayerId : null);
        private string Endpoint=>LocalSession.Url+"/v2/saves/test-island/resources";
        public bool Ready=>ready;
        internal bool NodesInitialized => nodesInitialized;
        private IEnumerator Start()
        {
            if (SandboxNetwork.RequestedMode == 1)
            {
                var startup = LoadHostResources(GetComponent<PlayerInventory>(), PathName);
                while (startup.MoveNext()) yield return startup.Current;
                yield break;
            }

            if (!InitializeNodes()) yield break;
            State state=null;
            if(SandboxNetwork.RequestedMode!=0&&LocalSession.Active)
            {
                using(var req=UnityWebRequest.Get(Endpoint))
                {
                    LocalSession.PreventRedirects(req);
                    req.timeout=8;req.SetRequestHeader("Authorization","Bearer "+LocalSession.Token);
                    yield return req.SendWebRequest();
                    if(req.result==UnityWebRequest.Result.Success)
                    {
                        try
                        {
                            if(TryReadRemoteSnapshot(req.downloadHandler.text,out var payload,out var remoteRevision))
                            {
                                state=payload;revision=remoteRevision;remote=true;
                            }
                            else Debug.LogWarning("Некорректное удалённое сохранение ресурсов; будет использована локальная копия");
                        }catch(Exception e){Debug.LogWarning(e.Message);}
                    }
                    else if(req.responseCode==404)remote=true;
                }
            }
            if(SandboxNetwork.RequestedMode == 0 && state == null &&
                (File.Exists(PathName) || File.Exists(PathName + ".bak")))
            {
                try{state=ReadLocalResources(PathName);}
                catch(Exception e){Debug.LogError("Ошибка сохранения ресурсов: "+e.Message);yield break;}
            }
            if (state != null && (state.scene != gameObject.scene.name || state.nodes == null))
            { Debug.LogError("Несовместимое сохранение ресурсов"); yield break; }
            RestoreResources(state);
            if (SandboxNetwork.RequestedMode == 0 && !RecoverLocalHarvest(GetComponent<PlayerInventory>()))
            {
                ready = false;
                var inventory = GetComponent<PlayerInventory>();
                if (inventory) inventory.SetHarvestRecoveryBlocked(true);
                Debug.LogError("Не удалось восстановить одиночную добычу; остров заблокирован для защиты сохранения");
                yield break;
            }
            SaveLocal();
        }

        internal IEnumerator LoadHostResources(PlayerInventory profile, string path)
        {
            hostResourcePath = path;
            return Startup.Run(this, profile, () =>
            {
                if (!InitializeNodes()) return;
                try { RestoreHostResources(SandboxNetwork.ReadHostFile(path)); }
                catch (Exception e) { Debug.LogError("Ошибка загрузки ресурсов: " + e.Message); return; }
                SaveLocal();
            });
        }

        private bool InitializeNodes()
        {
            if (nodesInitialized) return true;
            IslandFoodSources.Generate();
            var found = new List<KeyValuePair<string, ResourceNode>>();
            var seen = new HashSet<string>();
            foreach(var node in FindObjectsByType<ResourceNode>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(node.gameObject.scene!=gameObject.scene)continue;
                var p=node.transform.position;
                string id=FormattableString.Invariant($"{(int)node.Kind}:{p.x:F3}:{p.y:F3}:{p.z:F3}");
                if(nodes.ContainsKey(id)||!seen.Add(id)){Debug.LogError("Duplicate resource ID: "+id);return false;}
                found.Add(new KeyValuePair<string, ResourceNode>(id,node));
            }
            foreach(var pair in found){nodes.Add(pair.Key,pair.Value);initial.Add(pair.Key,pair.Value.Remaining);}
            nodesInitialized=true;
            return true;
        }
        private static bool CanRespawn(long deadline,long now,bool occupied)
        {
            return deadline>0&&deadline<=now&&!occupied;
        }
        private const float PlayerRespawnRadius = 15f;
        private const float ClaimRespawnRadius = 30f;
        internal static bool WithinRespawnRadius(Vector3 resource, Vector3 protectedPosition, float radius)
        {
            if (float.IsNaN(radius) || float.IsInfinity(radius) || radius < 0 ||
                !Finite(resource) || !Finite(protectedPosition)) return true;
            return (resource - protectedPosition).sqrMagnitude < radius * radius;
        }
        private static bool Finite(Vector3 value) =>
            !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
            !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
            !float.IsNaN(value.z) && !float.IsInfinity(value.z);
        private bool HasNearbyPlayer(Vector3 position)
        {
            if (WithinRespawnRadius(position, transform.position, PlayerRespawnRadius)) return true;
            var network = GetComponent<SandboxNetwork>();
            return network && network.HasPeerNear(position, PlayerRespawnRadius);
        }
        private bool HasNearbyClaim(Vector3 position)
        {
            var inventory = GetComponent<PlayerInventory>();
            return inventory && inventory.HasClaimNear(position, ClaimRespawnRadius);
        }

        private bool HasBlockingRespawnCollider(Vector3 position)
        {
            var center = position + Vector3.up;
            var halfExtents = Vector3.one * 3f;
            while (true)
            {
                int count = Physics.OverlapBoxNonAlloc(center, halfExtents, respawnOverlapHits,
                    Quaternion.identity, ~0, QueryTriggerInteraction.UseGlobal);
                if (count == respawnOverlapHits.Length)
                {
                    if (respawnOverlapHits.Length >= MaximumRespawnOverlapCapacity) return true;
                    int nextCapacity = Mathf.Min(respawnOverlapHits.Length * 2, MaximumRespawnOverlapCapacity);
                    Array.Resize(ref respawnOverlapHits, nextCapacity);
                    continue;
                }

                for (int i = 0; i < count; i++)
                {
                    var hit = respawnOverlapHits[i];
                    if (hit is TerrainCollider || (hit && hit.GetComponentInParent<ResourceNode>())) continue;
                    if (hit) return true;
                }
                return false;
            }
        }

        private void RestoreResources(State state)
        {
            if (state != null)
            {
                foreach(var e in state.nodes)if(e!=null&&e.id!=null&&nodes.TryGetValue(e.id,out var node))node.RestoreRemaining(Mathf.Clamp(e.remaining,0,initial[e.id]),e.respawnAt);
            }
            ready=true;
        }
        private void RestoreHostResources(string json)
        {
            if (json == null) { RestoreResources(null); return; }
            RestoreResources(ReadResources(json, false));
        }

        private State ReadResources(string json, bool network)
        {
            State state;
            try { state = JsonUtility.FromJson<State>(json); }
            catch (ArgumentException) { throw new InvalidDataException("Повреждённый JSON сохранения ресурсов"); }
            if (state == null) throw new InvalidDataException("Пустое сохранение ресурсов");
            if (state.scene != gameObject.scene.name || state.nodes == null)
                throw new InvalidDataException("Несовместимое сохранение ресурсов");
            var seen = new HashSet<string>();
            foreach (var entry in state.nodes)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.id) || !seen.Add(entry.id) ||
                    entry.remaining < 0 || entry.respawnAt < 0)
                    throw new InvalidDataException("Повреждённая или повторная запись ресурса");
                // Старые файлы могут содержать узлы из предыдущей версии острова.
                if (network && (!nodes.TryGetValue(entry.id, out var node) || !node ||
                    entry.remaining > initial[entry.id] || (entry.remaining == 0) != (entry.respawnAt > 0)))
                    throw new InvalidDataException("Несовместимый узел ресурсов LAN");
            }
            return state;
        }

        private State ReadLocalResources(string path)
        {
            Exception primaryFailure = null;
            if (File.Exists(path))
            {
                try { return ReadResources(File.ReadAllText(path), false); }
                catch (Exception e) { primaryFailure = e; }
            }

            string backupPath = path + ".bak";
            if (!File.Exists(backupPath))
            {
                if (primaryFailure != null)
                    throw new InvalidDataException("Основное сохранение ресурсов повреждено, резервная копия отсутствует", primaryFailure);
                return null;
            }

            string backupJson;
            State backupState;
            try
            {
                backupJson = File.ReadAllText(backupPath);
                backupState = ReadResources(backupJson, false);
            }
            catch (Exception e)
            {
                throw new InvalidDataException("Основное и резервное сохранения ресурсов недоступны", primaryFailure ?? e);
            }

            // Never promote the ordinary .tmp file: it may be a partial write.
            // Repair from the validated backup while preserving that backup until
            // the next successful regular save.
            string recoveryPath = path + ".recovery.tmp";
            try
            {
#if UNITY_EDITOR
                if (resourceRecoveryOverride != null && !resourceRecoveryOverride())
                    throw new IOException("Тестовый отказ восстановления сохранения ресурсов");
#endif
                File.WriteAllText(recoveryPath, backupJson);
                if (File.Exists(path)) File.Replace(recoveryPath, path, null);
                else File.Move(recoveryPath, path);
            }
            catch (Exception e)
            {
                throw new InvalidDataException("Резервное сохранение ресурсов найдено, но восстановить основной файл не удалось", e);
            }
            return backupState;
        }

#if UNITY_EDITOR
        internal void CheckLocalBackupRecovery(string directory)
        {
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "resources-test.json");
            var good = JsonUtility.ToJson(new State
            {
                scene = gameObject.scene.name,
                nodes = new List<Entry> { new Entry { id = "legacy-node", remaining = 2, respawnAt = 123 } }
            });
            var suspect = JsonUtility.ToJson(new State
            {
                scene = gameObject.scene.name,
                nodes = new List<Entry> { new Entry { id = "legacy-node", remaining = 1, respawnAt = 456 } }
            });
            try
            {
                File.WriteAllText(path, "{");
                File.WriteAllText(path + ".bak", good);
                File.WriteAllText(path + ".tmp", suspect);
                resourceRecoveryOverride = () => false;
                try
                {
                    ReadLocalResources(path);
                    throw new InvalidOperationException("Отказ записи восстановления ресурсов не обнаружен");
                }
                catch (InvalidDataException) { }
                if (File.ReadAllText(path) != "{" || File.ReadAllText(path + ".bak") != good ||
                    File.ReadAllText(path + ".tmp") != suspect)
                    throw new InvalidOperationException("Отказ восстановления изменил исходные копии ресурсов");

                resourceRecoveryOverride = null;
                var recovered = ReadLocalResources(path);
                if (recovered.nodes.Count != 1 || recovered.nodes[0].remaining != 2 ||
                    File.ReadAllText(path) != good || File.ReadAllText(path + ".bak") != good ||
                    File.ReadAllText(path + ".tmp") != suspect)
                    throw new InvalidOperationException("Не восстановлена проверенная резервная копия ресурсов");

                File.Delete(path);
                File.WriteAllText(path + ".tmp", suspect);
                recovered = ReadLocalResources(path);
                if (recovered.nodes[0].remaining != 2 || !File.Exists(path) ||
                    File.ReadAllText(path) != good || File.ReadAllText(path + ".tmp") != suspect)
                    throw new InvalidOperationException("Не восстановлена резервная копия после отсутствия основного файла");

                File.WriteAllText(path, "{");
                File.WriteAllText(path + ".bak", "{}");
                try
                {
                    ReadLocalResources(path);
                    throw new InvalidOperationException("Принята повреждённая резервная копия ресурсов");
                }
                catch (InvalidDataException) { }
            }
            finally
            {
                resourceRecoveryOverride = null;
                foreach (string suffix in new[] { "", ".bak", ".tmp", ".recovery.tmp" })
                {
                    string candidate = path + suffix;
                    if (File.Exists(candidate)) File.Delete(candidate);
                }
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
#endif

        private bool TryReadRemoteSnapshot(string json,out State state,out long remoteRevision)
        {
            state=null;
            remoteRevision=0;
            if(string.IsNullOrEmpty(json))return false;
            Snapshot snapshot;
            try{snapshot=JsonUtility.FromJson<Snapshot>(json);}
            catch(ArgumentException){return false;}
            if(snapshot==null||snapshot.revision<=0||snapshot.payload==null)return false;
            try
            {
                // Use the local save validator here: older server payloads may contain
                // nodes from a previous generated island, but malformed entries must
                // never reach RestoreResources.
                state=ReadResources(JsonUtility.ToJson(snapshot.payload),false);
                remoteRevision=snapshot.revision;
                return true;
            }
            catch(ArgumentException){state=null;return false;}
            catch(InvalidDataException){state=null;return false;}
        }

#if UNITY_EDITOR
        internal void CheckResourceSnapshots(Action<string, bool> receive)
        {
            var obj = new GameObject("Проверка ресурсов LAN");
            try
            {
                var node = obj.AddComponent<ResourceNode>();
                node.Configure(ResourceKind.Wood, 3);
                nodes.Add("test", node);
                initial.Add("test", 5);
                var first = new Entry { id = "test", remaining = 1 };
                var state = new State { scene = gameObject.scene.name, nodes = new List<Entry> { first } };
                void Reject(string json)
                {
                    receive(json, false);
                    if (ApplyNetworkResources(json, true) || node.Remaining != 3 || node.RespawnAt != 0)
                        throw new InvalidOperationException("Отказ LAN изменил ресурс");
                }
                Reject(null);
                Reject("{");
                Reject("{}");
                Reject(JsonUtility.ToJson(state).Insert(1, "\"padding\":\"" + new string('я', 60000) + "\","));
                state.scene += "-other";
                Reject(JsonUtility.ToJson(state));
                state.scene = gameObject.scene.name;
                state.nodes.Add(first);
                Reject(JsonUtility.ToJson(state));
                state.nodes[1] = new Entry { id = "unknown", remaining = 2 };
                Reject(JsonUtility.ToJson(state));
                state.nodes.RemoveAt(1);
                foreach (int value in new[] { -1, 6, 0 })
                {
                    first.remaining = value;
                    Reject(JsonUtility.ToJson(state));
                }
                first.respawnAt = -1;
                Reject(JsonUtility.ToJson(state));
                first.respawnAt = 123;
                receive(JsonUtility.ToJson(state), true);
                if (node.Remaining != 0 || node.RespawnAt != 123 || obj.activeSelf)
                    throw new InvalidOperationException("Не восстановлено истощение ресурса");
                first.respawnAt = 456;
                if (!ApplyNetworkResources(JsonUtility.ToJson(state), true) || node.RespawnAt != 123)
                    throw new InvalidOperationException("Повтор изменил срок восстановления на хосте");
                state.nodes.Clear();
                receive(JsonUtility.ToJson(state), true);
                if (node.Remaining != 5 || node.RespawnAt != 0 || !obj.activeSelf)
                    throw new InvalidOperationException("Пустой снимок не восстановил ресурс");
            }
            finally
            {
                nodes.Remove("test");
                initial.Remove("test");
                DestroyImmediate(obj);
            }
        }

        internal void CheckBlockedResourceSave()
        {
            lastLocal = null;
            if (SaveLocal() != null) throw new InvalidOperationException("Запись ресурсов при конфликте профиля");
        }

        internal void CheckResourceLoad()
        {
            var nodeObject = new GameObject("Проверка старого узла ресурса");
            var node = nodeObject.AddComponent<ResourceNode>();
            node.Configure(ResourceKind.Wood, 3);
            nodes.Add("test", node);
            initial.Add("test", 5);
            var entry = new Entry { id = "test", remaining = 1 };
            var state = new State { scene = gameObject.scene.name, nodes = new List<Entry> { entry, entry } };
            foreach (string json in new[] { "", "{}", JsonUtility.ToJson(state) })
            {
                try
                {
                    RestoreHostResources(json);
                    throw new InvalidOperationException("Приняты повреждённые ресурсы");
                }
                catch (InvalidDataException) { }
                catch (ArgumentException) { }
                if (Ready || NetworkResources() != null || SaveLocal() != null)
                    throw new InvalidOperationException("Доступ к ресурсам после отказа загрузки");
                SandboxNetwork.CheckAdmission(gameObject, "ресурсы");
            }

            void RejectLocal(State invalid)
            {
                try
                {
                    ReadResources(JsonUtility.ToJson(invalid), false);
                    throw new InvalidOperationException("Локальное сохранение ресурсов принято без проверки");
                }
                catch (InvalidDataException) { }
                catch (ArgumentException) { }
            }
            RejectLocal(new State { scene = gameObject.scene.name, nodes = new List<Entry> { entry, entry } });
            RejectLocal(new State { scene = gameObject.scene.name, nodes = new List<Entry> { new Entry { id = "test", remaining = -1 } } });
            RejectLocal(new State { scene = gameObject.scene.name, nodes = new List<Entry> { new Entry { id = "test", remaining = 0, respawnAt = -1 } } });
            try
            {
                ReadResources("{", false);
                throw new InvalidOperationException("Принят синтаксически повреждённый JSON ресурсов");
            }
            catch (InvalidDataException) { }

            foreach(string json in new[]
            {
                "", "{", "{}", "{\"revision\":0,\"payload\":{}}",
                JsonUtility.ToJson(new Snapshot { revision=1, payload=new State { scene=gameObject.scene.name, nodes=new List<Entry> { entry, entry } } }),
                JsonUtility.ToJson(new Snapshot { revision=1, payload=new State { scene=gameObject.scene.name, nodes=new List<Entry> { new Entry { id="test", remaining=-1 } } } }),
                JsonUtility.ToJson(new Snapshot { revision=1, payload=new State { scene=gameObject.scene.name+"-other", nodes=new List<Entry>() } })
            })
            {
                if(TryReadRemoteSnapshot(json,out _,out _))
                    throw new InvalidOperationException("Принят повреждённый удалённый профиль ресурсов");
            }
            string validRemote=JsonUtility.ToJson(new Snapshot { revision=4, payload=new State
            {
                scene=gameObject.scene.name,
                nodes=new List<Entry> { new Entry { id="removed-node", remaining=2 } }
            }});
            if(!TryReadRemoteSnapshot(validRemote,out var remoteState,out var remoteRevision)||
                remoteRevision!=4||remoteState.nodes.Count!=1||remoteState.nodes[0].id!="removed-node")
                throw new InvalidOperationException("Удалённый legacy-снимок ресурсов не принят");

            // Legacy local saves may retain nodes from a previous generated island.
            var legacy = ReadResources(JsonUtility.ToJson(new State
            {
                scene = gameObject.scene.name,
                nodes = new List<Entry> { new Entry { id = "removed-node", remaining = 2 } }
            }), false);
            if (legacy.nodes.Count != 1 || legacy.nodes[0].id != "removed-node")
                throw new InvalidOperationException("Не сохранена совместимость со старой записью узла");

            state.nodes.Clear();
            RestoreHostResources(JsonUtility.ToJson(state));
            nodes.Remove("test");
            initial.Remove("test");
            DestroyImmediate(nodeObject);
        }
#endif
        public string NetworkResources()=>ready?Capture():null;
        public bool ApplyNetworkResources(string json, bool merge)
        {
            if (!ready || !SandboxNetwork.FitsWorldMessage(json)) return false;
            State state;
            try { state = ReadResources(json, true); }
            catch (ArgumentException) { return false; }
            catch (InvalidDataException) { return false; }

            if (!merge)
                foreach (var pair in nodes)
                    if (pair.Value) pair.Value.RestoreRemaining(initial[pair.Key]);
            foreach (var entry in state.nodes)
            {
                var node = nodes[entry.id];
                if (merge && node.Remaining <= entry.remaining) continue;
                node.RestoreRemaining(entry.remaining, entry.respawnAt);
            }
            return true;
        }

        // A guest's inventory may already be durable when it reports harvested
        // resources. Commit the matching world depletion before acknowledging it.
        // If persistence fails, restore the exact prior node state so the guest can
        // retry without losing the resource or receiving a premature receipt.
        internal bool ApplyNetworkResourceChanges(string json)
        {
            if (SandboxNetwork.RequestedMode != 1 || !Startup.CanWrite || !ready) return false;
            return ApplyNetworkResourceChanges(json, SaveLocal);
        }

        private bool ApplyNetworkResourceChanges(string json, Func<string> persist)
        {
            var previous = Capture();
            if (!ApplyNetworkResources(json, true)) return false;
            if (persist() != null) return true;
            if (previous != null) ApplyNetworkResources(previous, false);
            return false;
        }

#if UNITY_EDITOR
        internal void CheckGuestResourceChanges()
        {
            var nodeObject = new GameObject("Проверка фиксации добычи гостя");
            var node = nodeObject.AddComponent<ResourceNode>();
            bool priorReady = ready;
            try
            {
                node.Configure(ResourceKind.Wood, 3);
                nodes.Add("guest-check", node);
                initial.Add("guest-check", 5);
                ready = true;
                string changed = JsonUtility.ToJson(new State
                {
                    scene = gameObject.scene.name,
                    nodes = new List<Entry> { new Entry { id = "guest-check", remaining = 2 } }
                });
                int writes = 0;
                if (ApplyNetworkResourceChanges(changed, () => { writes++; return null; }) ||
                    writes != 1 || node.Remaining != 3 || node.RespawnAt != 0)
                    throw new InvalidOperationException("Отказ записи гостевой добычи не восстановил ресурс");
                if (!ApplyNetworkResourceChanges(changed, () => { writes++; return changed; }) ||
                    writes != 2 || node.Remaining != 2 || node.RespawnAt != 0)
                    throw new InvalidOperationException("Успешная запись гостевой добычи не сохранила истощение");
                if (ApplyNetworkResourceChanges("{", () => { writes++; return changed; }) ||
                    writes != 2 || node.Remaining != 2)
                    throw new InvalidOperationException("Некорректная гостевая дельта изменила ресурс");
            }
            finally
            {
                ready = priorReady;
                nodes.Remove("guest-check");
                initial.Remove("guest-check");
                DestroyImmediate(nodeObject);
            }
        }
#endif

        private string Capture()
        {
            var state=new State{scene=gameObject.scene.name,nodes=new List<Entry>()};
            foreach(var pair in nodes)if(pair.Value&&pair.Value.Remaining!=initial[pair.Key])state.nodes.Add(new Entry{id=pair.Key,remaining=pair.Value.Remaining,respawnAt=pair.Value.RespawnAt});
            state.nodes.Sort((a,b)=>string.CompareOrdinal(a.id,b.id));
            return JsonUtility.ToJson(state);
        }
        private string SaveLocal()
        {
            if (!ready || !Startup.CanWrite) return null;
            string json=Capture();
            if(json==lastLocal)return json;
#if UNITY_EDITOR
            if(resourceSaveOverride!=null&&!resourceSaveOverride())return null;
#endif
            try{File.WriteAllText(PathName+".tmp",json);if(File.Exists(PathName))File.Replace(PathName+".tmp",PathName,PathName+".bak");else File.Move(PathName+".tmp",PathName);lastLocal=json;return json;}
            catch(Exception e){Debug.LogWarning("Ошибка записи ресурсов: "+e.Message);return null;}
        }
        private string HarvestJournalPath => PathName + ".harvest";

        private void WriteHarvestTransaction(HarvestTransaction transaction)
        {
            string path = HarvestJournalPath;
            string temp = path + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(temp, JsonUtility.ToJson(transaction));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        private bool DeleteHarvestTransaction()
        {
#if UNITY_EDITOR
            if (harvestJournalDeleteOverride != null && !harvestJournalDeleteOverride()) return false;
#endif
            File.Delete(HarvestJournalPath);
            return !File.Exists(HarvestJournalPath);
        }

        private bool RecoverLocalHarvest(PlayerInventory inventory)
        {
            string path = HarvestJournalPath;
            if (!File.Exists(path)) { harvestPending = false; return true; }
            HarvestTransaction transaction;
            try
            {
                transaction = JsonUtility.FromJson<HarvestTransaction>(File.ReadAllText(path));
                if (transaction == null || string.IsNullOrWhiteSpace(transaction.id) ||
                    transaction.scene != gameObject.scene.name || string.IsNullOrWhiteSpace(transaction.node) ||
                    transaction.amount <= 0 || transaction.previousRemaining <= 0 ||
                    transaction.remaining < 0 || transaction.respawnAt < 0 ||
                    !nodes.TryGetValue(transaction.node, out var target) || !target ||
                    target.Kind != transaction.kind ||
                    transaction.previousRemaining > initial[transaction.node] ||
                    transaction.remaining > transaction.previousRemaining ||
                    transaction.amount != transaction.previousRemaining - transaction.remaining ||
                    (transaction.remaining == 0) != (transaction.respawnAt > 0))
                    throw new InvalidDataException("Некорректная запись журнала одиночной добычи");

                target.RestoreRemaining(transaction.remaining, transaction.respawnAt);
                if (SaveLocal() == null || !inventory ||
                    !inventory.ApplyLocalHarvestReceipt(transaction.id, transaction.kind, transaction.amount))
                    return false;
                if (!DeleteHarvestTransaction()) return false;
                inventory.SetHarvestRecoveryBlocked(false);
                harvestPending = false;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("Ошибка восстановления журнала одиночной добычи: " + e.Message);
                return false;
            }
        }

        internal bool TryCommitLocalHarvest(ResourceNode node, int amount, PlayerInventory inventory)
        {
            return CommitLocalHarvest(node, amount, inventory, SaveLocal);
        }

        private bool CommitLocalHarvest(ResourceNode node, int amount, PlayerInventory inventory,
            Func<string> persistResources)
        {
            bool registered = false;
            if (node)
                foreach (var pair in nodes)
                    if (pair.Value == node) { registered = true; break; }
            if (SandboxNetwork.RequestedMode != 0 || !Startup.CanWrite || !ready || harvestPending || !node ||
                !inventory || !inventory.LocalWorldReady || amount <= 0 || !registered ||
                node.Remaining <= 0 || amount > node.Remaining || inventory.FreeFor(node.Kind) < amount)
                return false;

            string nodeId = null;
            foreach (var pair in nodes) if (pair.Value == node) { nodeId = pair.Key; break; }
            int previousRemaining = node.Remaining;
            long previousDeadline = node.RespawnAt;
            int harvested = node.Harvest(amount);
            if (harvested != amount)
            {
                node.RestoreRemaining(previousRemaining, previousDeadline);
                return false;
            }
            var transaction = new HarvestTransaction
            {
                id = Guid.NewGuid().ToString("N"), scene = gameObject.scene.name,
                node = nodeId, kind = node.Kind, amount = harvested, previousRemaining = previousRemaining,
                remaining = node.Remaining, respawnAt = node.RespawnAt
            };
            try
            {
                WriteHarvestTransaction(transaction);
            }
            catch (Exception e)
            {
                node.RestoreRemaining(previousRemaining, previousDeadline);
                Debug.LogWarning("Не удалось записать журнал добычи: " + e.Message);
                return false;
            }
            harvestPending = true;
            inventory.SetHarvestRecoveryBlocked(true);
            if (persistResources() == null || !inventory.ApplyLocalHarvestReceipt(transaction.id, transaction.kind, harvested))
                return false;
            try
            {
                if (!DeleteHarvestTransaction()) return false;
                inventory.SetHarvestRecoveryBlocked(false);
                harvestPending = false;
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Не удалось завершить журнал добычи: " + e.Message); return false; }
        }
#if UNITY_EDITOR
        internal void CheckLocalHarvestCommit(PlayerInventory inventory)
        {
            var root = new GameObject("Проверка сохранения одиночной добычи");
            var node = root.AddComponent<ResourceNode>();
            string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string previousPath = hostResourcePath;
            int previousMode = SandboxNetwork.RequestedMode;
            bool previousReady = ready;
            bool previousProfileReady = inventory.EditorSaveReady;
            int previousWood = inventory.Count(ResourceKind.Wood);
            try
            {
                SandboxNetwork.RequestedMode = 0;
                hostResourcePath = Path.Combine(directory, "resources.json");
                ready = true;
                inventory.EditorSaveReady = true;
                resourceSaveOverride = () => true;
                node.Configure(ResourceKind.Wood, 5);
                nodes.Add("local-harvest-check", node);
                initial.Add("local-harvest-check", 5);
                string validResourcePath = hostResourcePath;
                string blocker = Path.Combine(directory, "blocked-parent");
                File.WriteAllText(blocker, "file");
                hostResourcePath = Path.Combine(blocker, "resources.json");
                if (CommitLocalHarvest(node, 1, inventory, () => "saved") || node.Remaining != 5 ||
                    inventory.Count(ResourceKind.Wood) != previousWood)
                    throw new InvalidOperationException("Отказ записи журнала изменил состояние добычи");
                hostResourcePath = validResourcePath;
                inventory.harvestSaveOverride = () => false;
                int writes = 0;
                if (CommitLocalHarvest(node, 2, inventory, () => { writes++; return "saved"; }) ||
                    writes != 1 || node.Remaining != 3 || inventory.Count(ResourceKind.Wood) != previousWood ||
                    !File.Exists(HarvestJournalPath))
                    throw new InvalidOperationException("Сбой после записи мира не сохранил журнал для повтора");

                inventory.harvestSaveOverride = () => true;
                if (!RecoverLocalHarvest(inventory) || File.Exists(HarvestJournalPath) ||
                    inventory.Count(ResourceKind.Wood) != previousWood + 2)
                    throw new InvalidOperationException("Повтор журнала не зафиксировал выдачу после перезапуска");
                if (!RecoverLocalHarvest(inventory) || inventory.Count(ResourceKind.Wood) != previousWood + 2)
                    throw new InvalidOperationException("Повтор восстановления выдал предмет второй раз");

                writes = 0;
                if (!CommitLocalHarvest(node, 1, inventory, () => { writes++; return "saved"; }) ||
                    writes != 1 || node.Remaining != 2 || inventory.Count(ResourceKind.Wood) != previousWood + 3)
                    throw new InvalidOperationException("Успешная добыча не записала оба результата");

                // A failed world write leaves a durable intent; replay then completes it once.
                if (CommitLocalHarvest(node, 1, inventory, () => null) || !File.Exists(HarvestJournalPath) ||
                    node.Remaining != 1 || inventory.Count(ResourceKind.Wood) != previousWood + 3 ||
                    !RecoverLocalHarvest(inventory) || inventory.Count(ResourceKind.Wood) != previousWood + 4)
                    throw new InvalidOperationException("Повтор после отказа записи мира потерял или продублировал добычу");

                harvestJournalDeleteOverride = () => false;
                if (CommitLocalHarvest(node, 1, inventory, () => "saved") ||
                    !File.Exists(HarvestJournalPath) || inventory.Count(ResourceKind.Wood) != previousWood + 5)
                    throw new InvalidOperationException("Отказ удаления журнала не оставил повторяемую квитанцию");
                harvestJournalDeleteOverride = () => true;
                if (!RecoverLocalHarvest(inventory) || File.Exists(HarvestJournalPath) ||
                    inventory.Count(ResourceKind.Wood) != previousWood + 5)
                    throw new InvalidOperationException("Повтор после отказа удаления журнала выдал предмет второй раз");
            }
            finally
            {
                inventory.harvestSaveOverride = null;
                resourceSaveOverride = null;
                harvestJournalDeleteOverride = null;
                inventory.EditorSaveReady = previousProfileReady;
                ready = previousReady;
                harvestPending = false;
                inventory.SetHarvestRecoveryBlocked(false);
                hostResourcePath = previousPath;
                nodes.Remove("local-harvest-check"); initial.Remove("local-harvest-check");
                SandboxNetwork.RequestedMode = previousMode;
                DestroyImmediate(root);
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
#endif
        private void Update()
        {
            if (!ready || Time.unscaledTime < next || !Startup.CanWrite) return;
            next=Time.unscaledTime+5;
            // In LAN, only the host owns the resource clock and may restore depleted nodes.
            // Guests receive the resulting snapshot through SandboxNetwork instead.
            if(SandboxNetwork.RequestedMode==2)return;
            long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            List<KeyValuePair<ResourceNode,long>> respawns=null;
            foreach(var pair in nodes)
            {
                var node=pair.Value;
                if(!node||node.Remaining!=0||!CanRespawn(node.RespawnAt,now,false))continue;
                var p=node.transform.position;
                if(HasNearbyPlayer(p)||HasNearbyClaim(p))continue;
                bool blocked = HasBlockingRespawnCollider(p);
                if(CanRespawn(node.RespawnAt,now,blocked))
                {
                    if(respawns==null)respawns=new List<KeyValuePair<ResourceNode,long>>();
                    respawns.Add(new KeyValuePair<ResourceNode,long>(node,node.RespawnAt));
                }
            }
            string json=respawns!=null?CommitRespawns(respawns,SaveLocal):SaveLocal();
            if(respawns!=null&&json!=null&&SandboxNetwork.RequestedMode==1)
            {
                var network=GetComponent<SandboxNetwork>();
                if(network)network.NotifyResourceStateChanged();
            }
            if(remote&&!busy&&json!=null&&json!=lastRemote)StartCoroutine(Push(json));
        }
        private string CommitRespawns(List<KeyValuePair<ResourceNode,long>> respawns,Func<string> persist)
        {
            if(respawns==null||respawns.Count==0)return persist();
            for(int i=0;i<respawns.Count;i++)
            {
                var node=respawns[i].Key;
                if(node)node.RestoreRemaining(initial[FindId(node)]);
            }
            string saved=persist();
            if(saved!=null)return saved;
            for(int i=0;i<respawns.Count;i++)
            {
                var pair=respawns[i];
                if(pair.Key)pair.Key.RestoreRemaining(0,pair.Value);
            }
            return null;
        }
        private string FindId(ResourceNode node)
        {
            foreach(var pair in nodes)if(pair.Value==node)return pair.Key;
            throw new InvalidOperationException("Неизвестный узел возрождения ресурса");
        }
#if UNITY_EDITOR
        internal static void CheckResourceRespawn()
        {
            if(CanRespawn(0,100,false)||CanRespawn(101,100,false)||CanRespawn(100,100,true)||
                !CanRespawn(100,100,false)||!CanRespawn(1,100,false)||
                !WithinRespawnRadius(Vector3.zero,new Vector3(14.99f,0,0),15)||
                WithinRespawnRadius(Vector3.zero,new Vector3(15,0,0),15)||
                !WithinRespawnRadius(Vector3.zero,new Vector3(29.99f,0,0),30)||
                WithinRespawnRadius(Vector3.zero,new Vector3(30,0,0),30)||
                !WithinRespawnRadius(Vector3.zero,new Vector3(float.NaN,0,0),30))
                throw new InvalidOperationException("Некорректен срок или занятость площадки возрождения ресурса");
        }
        internal void CheckRespawnSave()
        {
            var root=new GameObject("Проверка сохранения возрождения ресурса");
            var node=root.AddComponent<ResourceNode>();
            node.Configure(ResourceKind.Wood,5);
            node.RestoreRemaining(0,123);
            nodes.Add("respawn-check",node);initial.Add("respawn-check",5);
            try
            {
                var pending=new List<KeyValuePair<ResourceNode,long>> { new KeyValuePair<ResourceNode,long>(node,123) };
                int writes=0;
                if(CommitRespawns(pending,()=>{writes++;return null;})!=null||writes!=1||node.Remaining!=0||node.RespawnAt!=123||root.activeSelf)
                    throw new InvalidOperationException("Отказ записи должен откатить возрождение ресурса и сохранить срок");
                if(CommitRespawns(pending,()=>{writes++;return "saved";})!="saved"||writes!=2||node.Remaining!=5||node.RespawnAt!=0||!root.activeSelf)
                    throw new InvalidOperationException("Повтор записи должен зафиксировать ровно одно возрождение");
                if(CommitRespawns(pending,()=>{writes++;return "duplicate";})!="duplicate"||node.Remaining!=5||writes!=3)
                    throw new InvalidOperationException("Повторное сохранение изменило уже возрождённый узел");
            }
            finally{nodes.Remove("respawn-check");initial.Remove("respawn-check");DestroyImmediate(root);}
        }

        internal void CheckRespawnOverlapBuffer()
        {
            var blockers = new GameObject[40];
            try
            {
                for (int i = 0; i < blockers.Length; i++)
                {
                    blockers[i] = new GameObject("Проверка препятствия возрождения");
                    blockers[i].transform.position = new Vector3((i % 5) * .1f, 1f, (i / 5) * .1f);
                    blockers[i].AddComponent<BoxCollider>();
                }
                Physics.SyncTransforms();
                if (!HasBlockingRespawnCollider(Vector3.zero) || respawnOverlapHits.Length < blockers.Length)
                    throw new InvalidOperationException("Плотная область не расширила буфер поиска препятствий");
            }
            finally
            {
                foreach (var blocker in blockers) if (blocker) DestroyImmediate(blocker);
            }
        }
#endif
        private IEnumerator Push(string json)
        {
            busy=true;
            using(var req=new UnityWebRequest(Endpoint,"PUT"))
            {
                LocalSession.PreventRedirects(req);
                req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Snapshot{revision=revision,payload=JsonUtility.FromJson<State>(json)})));
                req.downloadHandler=new DownloadHandlerBuffer();req.timeout=8;
                req.SetRequestHeader("Content-Type","application/json");req.SetRequestHeader("Authorization","Bearer "+LocalSession.Token);
                yield return req.SendWebRequest();
                if(req.result==UnityWebRequest.Result.Success){var s=JsonUtility.FromJson<Snapshot>(req.downloadHandler.text);if(s!=null&&s.revision>revision){revision=s.revision;lastRemote=json;}}
                else if(req.responseCode==409){remote=false;Debug.LogError("Конфликт сохранения ресурсов");}
            }
            busy=false;
        }
        private void OnApplicationPause(bool paused){if(paused)SaveLocal();}
        private void OnApplicationQuit(){SaveLocal();}
    }
}
