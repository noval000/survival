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
    public sealed class DropPersistence : MonoBehaviour
    {
        [Serializable] private class Entry {public string id;public ResourceKind kind;public int count,durability;public long expiresAt;public Vector3 position;public Quaternion rotation;}
        [Serializable] private class State {public string scene;public List<Entry> drops=new List<Entry>();}
        [Serializable] private class RetiredDrop { public string id; public long expiresAt; }
        [Serializable] private class HostState : State { public List<RetiredDrop> retired; }
        private readonly Dictionary<string,RetiredDrop> retired = new(StringComparer.OrdinalIgnoreCase);
        [Serializable] private class Snapshot {public long revision;public State payload;}
        private bool ready,busy,remote;
        private long revision;
        private float next;
        private string lastLocal,lastRemote;
        private string PathName=>Path.Combine(Application.persistentDataPath,(SandboxNetwork.RequestedMode!=0?"sandbox-":"")+"drops-"+(LocalSession.Active?LocalSession.PlayerId+"-":"")+gameObject.scene.name+".json");
        private string Endpoint=>LocalSession.Url+"/v2/saves/test-island/drops";
        public bool Ready=>ready;
        private IEnumerator Start()
        {
            State state=null;
            if(SandboxNetwork.RequestedMode==0&&LocalSession.Active)
            {
                using(var req=UnityWebRequest.Get(Endpoint))
                {
                    req.timeout=8;req.SetRequestHeader("Authorization","Bearer "+LocalSession.Token);
                    yield return req.SendWebRequest();
                    if(req.result==UnityWebRequest.Result.Success)
                    {
                        try{var s=JsonUtility.FromJson<Snapshot>(req.downloadHandler.text);
                            if(s!=null&&s.revision>0&&s.payload!=null&&s.payload.scene==gameObject.scene.name&&s.payload.drops!=null){state=s.payload;revision=s.revision;remote=true;}
                        }catch(Exception e){Debug.LogWarning(e.Message);}
                    }
                    else if(req.responseCode==404)remote=true;
                }
            }
            if(SandboxNetwork.RequestedMode!=2&&state==null&&File.Exists(PathName))
            {
                try
                {
                    var json=File.ReadAllText(PathName);
                    state=SandboxNetwork.RequestedMode==1?JsonUtility.FromJson<HostState>(json):JsonUtility.FromJson<State>(json);
                }
                catch(Exception e){Debug.LogError("Ошибка сохранения предметов: "+e.Message);yield break;}
            }
            if(state!=null)
            {
                if(state.scene!=gameObject.scene.name||state.drops==null){Debug.LogError("Несовместимое сохранение предметов");yield break;}
                if(state is HostState host) RestoreRetired(host, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                foreach(var e in state.drops)
                {
                    if(e==null||!Enum.IsDefined(typeof(ResourceKind),e.kind)||e.count<=0||e.count>1000||float.IsNaN(e.position.sqrMagnitude)||float.IsInfinity(e.position.sqrMagnitude))continue;
                    if(e.id!=null && retired.ContainsKey(e.id))continue;
                    if(e.expiresAt>0&&e.expiresAt<=DateTimeOffset.UtcNow.ToUnixTimeSeconds())continue;
                    var item=DroppedItem.Spawn(e.position,e.kind,e.count,e.durability,e.expiresAt,e.id);
                    item.transform.rotation=e.rotation;
                }
            }
            ready=true;SaveLocal();
        }
        public string NetworkDrops()=>ready?Capture():null;
        [Serializable] private class Delta {public List<Entry> upserts=new();public List<string> removals=new();}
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
        private void RestoreRetired(HostState state, long now)
        {
            retired.Clear();
            if(state.retired==null)return; // Older host saves contain only live drops.
            foreach(var entry in state.retired)
                if(entry!=null && entry.expiresAt>now && Guid.TryParseExact(entry.id,"N",out _))
                    retired[entry.id]=entry;
        }

        public void SaveHostPickup(DroppedItem item)
        {
            if(!ready || SandboxNetwork.RequestedMode!=1 || !item)return;
            RecordPickup(item.WorldId,item.Count,item.ExpiresAt);
            SaveLocal();
        }

        private void RecordPickup(string id, int remaining, long expiresAt)
        {
            if(remaining==0)retired[id]=new RetiredDrop{id=id,expiresAt=expiresAt};
        }

        private bool MergeCreations(Dictionary<string,Entry> live, Delta delta)
        {
            bool changed=false;
            // Only the host may remove or reduce existing stacks.
            foreach(var entry in delta.upserts)
            {
                if(!Valid(entry) || retired.ContainsKey(entry.id) || live.ContainsKey(entry.id))continue;
                live.Add(entry.id,entry);
                changed=true;
            }
            return changed && live.Count<=2000;
        }

        public void ApplyDropDelta(string json)
        {
            if(!ready || SandboxNetwork.RequestedMode!=1)return;
            var delta=JsonUtility.FromJson<Delta>(json);
            if(delta?.upserts==null||delta.removals==null||delta.upserts.Count+delta.removals.Count>500)return;
            var state=Index(Capture());
            if(!MergeCreations(state,delta))return;
            ApplyNetworkDrops(JsonUtility.ToJson(new State{scene=gameObject.scene.name,drops=new List<Entry>(state.Values)}));
            SaveLocal();
        }
        private static bool Valid(Entry e)=>e!=null&&Guid.TryParseExact(e.id,"N",out _)&&Enum.IsDefined(typeof(ResourceKind),e.kind)&&e.count>0&&e.count<=1000&&e.expiresAt>DateTimeOffset.UtcNow.ToUnixTimeSeconds()&&!float.IsNaN(e.position.sqrMagnitude)&&!float.IsInfinity(e.position.sqrMagnitude);
        public void ApplyNetworkDrops(string json)
        {
            if(!ready)return;
            var state=JsonUtility.FromJson<State>(json);
            if(state?.drops==null||state.scene!=gameObject.scene.name||state.drops.Count>2000)return;
            var existing=new Dictionary<string,DroppedItem>();
            foreach(var item in FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
                if(item.gameObject.scene==gameObject.scene&&!string.IsNullOrEmpty(item.WorldId))existing[item.WorldId]=item;
            foreach(var e in state.drops)
            {
                if(!Valid(e))continue;
                if(existing.TryGetValue(e.id,out var item)){item.ApplyWorldCount(e.count);existing.Remove(e.id);}
                else {item=DroppedItem.Spawn(e.position,e.kind,e.count,e.durability,e.expiresAt,e.id);item.transform.rotation=e.rotation;}
            }
            foreach(var item in existing.Values)item.ApplyWorldCount(0);
        }
        private string Capture(bool hostSave=false)
        {
            State state;
            if(hostSave)
            {
                var history=new List<RetiredDrop>(retired.Values);
                long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                history.RemoveAll(entry=>entry.expiresAt<=now && retired.Remove(entry.id));
                state=new HostState{retired=history};
            }
            else state=new State();
            state.scene=gameObject.scene.name;
            foreach(var item in FindObjectsByType<DroppedItem>(FindObjectsSortMode.None))
                if(item.gameObject.scene==gameObject.scene&&item.Count>0&&!item.Expired)
                    state.drops.Add(new Entry{id=item.WorldId,kind=item.Kind,count=item.Count,durability=item.Durability,expiresAt=item.ExpiresAt,position=item.transform.position,rotation=item.transform.rotation});
            state.drops.Sort((a,b)=>{int x=a.position.x.CompareTo(b.position.x);if(x!=0)return x;int y=a.position.y.CompareTo(b.position.y);return y!=0?y:a.position.z.CompareTo(b.position.z);});
            return JsonUtility.ToJson(state);
        }
        private string SaveLocal()
        {
            if(!ready||SandboxNetwork.RequestedMode==2)return null;
            string json=Capture(SandboxNetwork.RequestedMode==1);
            if(json==lastLocal)return json;
            try{File.WriteAllText(PathName+".tmp",json);if(File.Exists(PathName))File.Replace(PathName+".tmp",PathName,PathName+".bak");else File.Move(PathName+".tmp",PathName);lastLocal=json;return json;}
            catch(Exception e){Debug.LogWarning("Ошибка записи предметов: "+e.Message);return null;}
        }
#if UNITY_EDITOR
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
                host.RestoreRetired(JsonUtility.FromJson<HostState>(JsonUtility.ToJson(new State())),now);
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

                var saved=JsonUtility.FromJson<HostState>(host.Capture(true));
                host.RestoreRetired(saved,now);
                entry.id=id.ToUpperInvariant();
                if(host.MergeCreations(live,delta) || host.retired.Count!=1)
                    throw new InvalidOperationException("Повтор после загрузки или смены регистра");
                host.RestoreRetired(saved,entry.expiresAt);
                entry.expiresAt=now;
                if(host.retired.Count!=0 || host.MergeCreations(live,delta))
                    throw new InvalidOperationException("Истечение срока жизни стопки");
            }
            finally { DestroyImmediate(obj); }
        }
#endif
        private void Update()
        {
            if(!ready||Time.unscaledTime<next)return;
            next=Time.unscaledTime+5;
            string json=SaveLocal();
            if(remote&&!busy&&json!=null&&json!=lastRemote)StartCoroutine(Push(json));
        }
        private IEnumerator Push(string json)
        {
            busy=true;
            using(var req=new UnityWebRequest(Endpoint,"PUT"))
            {
                req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Snapshot{revision=revision,payload=JsonUtility.FromJson<State>(json)})));
                req.downloadHandler=new DownloadHandlerBuffer();req.timeout=8;
                req.SetRequestHeader("Content-Type","application/json");req.SetRequestHeader("Authorization","Bearer "+LocalSession.Token);
                yield return req.SendWebRequest();
                if(req.result==UnityWebRequest.Result.Success){var s=JsonUtility.FromJson<Snapshot>(req.downloadHandler.text);if(s!=null&&s.revision>revision){revision=s.revision;lastRemote=json;}}
                else if(req.responseCode==409){remote=false;Debug.LogError("Конфликт сохранения предметов");}
            }
            busy=false;
        }
        private void OnApplicationPause(bool paused){if(paused)SaveLocal();}
        private void OnApplicationQuit(){SaveLocal();}
    }
}
