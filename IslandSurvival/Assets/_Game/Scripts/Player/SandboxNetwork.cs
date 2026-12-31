using IslandSurvival.UI;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;

namespace IslandSurvival.Player
{
    internal sealed class HostWorldStartup
    {
        private PlayerInventory profile;
        internal bool Waiting { get; private set; }
        private bool started;
        internal bool CanWrite => started
            ? SandboxNetwork.RequestedMode == 1 && profile && profile.HostProfileReady
            : SandboxNetwork.RequestedMode == 0;

        internal System.Collections.IEnumerator Run(MonoBehaviour owner, PlayerInventory inventory, System.Action restore)
        {
            started = true;
            profile = inventory;
            while (profile && profile.HostProfileLoading)
            {
                Waiting = true;
                yield return null;
                Waiting = false;
                if (!owner || !owner.isActiveAndEnabled || SandboxNetwork.RequestedMode != 1) yield break;
            }
            if (CanWrite) restore();
        }
    }

    public sealed partial class SandboxNetwork : MonoBehaviour
    {
        private NetworkManager net;
        internal bool IsAdmittedHost => net && net.IsServer && InitialSyncReady && CanProcessHostMessages;
#if UNITY_SERVER && !UNITY_EDITOR
        internal static bool Dedicated => true;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void PrepareServer()
        {
            LocalSession.Clear();
            RequestedMode = 1;
            RequestedAddress = "127.0.0.1";
            RequireSecureGameTransport = true;
            Application.runInBackground = true;
            Application.targetFrameRate = 30;
        }
#else
        internal static bool Dedicated => false;
#endif
        internal static bool ServerPrepared => !Dedicated ||
            (System.Environment.GetEnvironmentVariable(AdmissionTicketServerEnvironmentVariable) == "1" &&
             !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable(PersistencePaths.DataDirectoryEnvironmentVariable)) &&
             System.IO.File.Exists(System.IO.Path.Combine(PersistencePaths.RootDirectory, "island39-seed.json")));

        private static int requestedMode;
        public static int RequestedMode
        {
            get => requestedMode;
            set { requestedMode = value; OfflineSandbox = false; }
        }
        public static bool OfflineSandbox { get; internal set; }
        public static bool CreativeMode => !Dedicated && ((RequestedMode == 0 && OfflineSandbox) ||
            (RequestedMode == 1 && !RequiresTicketAdmission) || (RequestedMode == 2 && !RequireSecureGameTransport));
        public static string RequestedAddress { get; set; } = "192.168.0.121";
        public static ushort RequestedGamePort { get; set; } = DefaultGamePort;
        public static bool RequireSecureGameTransport { get; set; }
        public static string RequestedAdmissionTicket { get; set; }
        private const string AdmissionTicketServerEnvironmentVariable = "ISLAND39_REQUIRE_GAME_TICKET";
        private const string AdmissionApiEnvironmentVariable = "ISLAND39_API_BASE_URL";
        private const string AdmissionServerKeyEnvironmentVariable = "ISLAND39_GAME_SERVER_SHARED_SECRET";
        private const string GamePortEnvironmentVariable = "ISLAND39_SERVER_PORT";
        private const ushort DefaultGamePort = 7777;
        private const int MaxAdmissionPayloadBytes = 128;
        private const int AdmissionRequestTimeoutSeconds = 8;
        private bool ticketRefreshPending;
        private string admissionApiBase;
        private string admissionServerKey;
        private Coroutine serverHeartbeatRoutine;
        private string address, resolvedGameAddress;
        private ushort gamePort = DefaultGamePort;
        private float next;
        private readonly Dictionary<ulong,GameObject> peers=new();
        private bool registered;
        // Set only after the private API consumes a one-time ticket. Clients never
        // provide the account ID used by server-side gameplay code.
        private readonly Dictionary<ulong, string> authenticatedPlayers = new();
        private readonly Dictionary<string, ulong> authenticatedPlayerOwners = new(System.StringComparer.OrdinalIgnoreCase);
        private float retryConnectionAt;
        private const float ClientStartupTimeout = 45f;
        private const float HostStartupTimeout = 45f;
        private const float ReconnectRetryDelaySeconds = 5f;
        private float clientStartupDeadline;
        private string clientStartupFailure;

        internal static void ClearPendingSecureJoin()
        {
            RequestedAdmissionTicket = null;
            RequireSecureGameTransport = false;
        }

        internal static void CheckPendingSecureJoinCleanup()
        {
            string previousTicket = RequestedAdmissionTicket;
            bool previousTransportRequirement = RequireSecureGameTransport;
            RequestedAdmissionTicket = "test-ticket";
            RequireSecureGameTransport = true;
            try
            {
                ClearPendingSecureJoin();
                if (RequestedAdmissionTicket != null || RequireSecureGameTransport)
                    throw new System.InvalidOperationException("Не очищены временные данные сетевого допуска при выходе в меню");
            }
            finally
            {
                RequestedAdmissionTicket = previousTicket;
                RequireSecureGameTransport = previousTransportRequirement;
            }
        }

        private void FailSessionStartup(bool host, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                reason = "Не удалось запустить сетевую игру. Повторите попытку.";
            if (host) hostLoadFailure = reason;
            else clientStartupFailure = reason;
        }
        internal static bool IsClientStartupExpired(float now,float deadline) => deadline>0f && now>=deadline;
        private static float ClientStartupDeadline(float startedAt) => startedAt + ClientStartupTimeout;
        internal static bool IsHostStartupExpired(float now,float startedAt) => now-startedAt>=HostStartupTimeout;
        internal static float NextReconnectAttempt(float now) => now + ReconnectRetryDelaySeconds;
        internal static float EnsureClientStartupDeadline(float now, float currentDeadline) =>
            currentDeadline > 0f ? currentDeadline : ClientStartupDeadline(now);
        private void ResetClientSync()
        {
            respawnGranted=false;
            nextRespawnRequest=0;
            ResetBoxIdentity();
            pendingPoses.Clear();
            poseBudgets.Clear();
            meleeBudgets.Clear();
            pickupOwners.Clear();
            boxOwners.Clear();
            furnaceOwners.Clear();
            depositOwners.Clear();
            fuelOwners.Clear();
            claimOwners.Clear();
            claimPutOwners.Clear();
            placementJournals.Clear();
            claimLockJournals.Clear();
            lockJournals.Clear();
            boxDeadline = 0;
            pickupBudgets.Clear();
            stationCommandBudgets.Clear();
            initialSyncDeadlines.Clear();
            departedPeers.Clear();
            worldReady=false;baseline=null;resourceBaseline=null;dropBaseline=null;stationBaseline=null;
            nextInitialSync=0;pickupDeadline = 0;
            team = null;
            teamInvites.Clear();
            teamBudgets.Clear();
            foreach(var key in new List<ulong>(peers.Keys))RemovePeer(key);
        }
        private void TickReconnect()
        {
            if(RequestedMode!=2||clientStartupFailure!=null||ticketRefreshPending||!net||net.IsConnectedClient||net.IsListening||net.ShutdownInProgress||Time.unscaledTime<retryConnectionAt)return;
            retryConnectionAt=NextReconnectAttempt(Time.unscaledTime);
            ResetClientSync();
            net.OnClientDisconnectCallback-=PeerDisconnected;
            net.OnClientConnectedCallback-=ClientJoined;
            registered=false;
            Connect(false);
        }
        private float nextInitialSync;
        public bool InitialSyncReady=>RequestedMode==1 ? registered && net && net.IsListening && HostLoadFailure == null : RequestedMode!=2||(net&&net.IsConnectedClient&&worldReady&&resourceBaseline!=null&&dropBaseline!=null&&stationBaseline!=null);
        private byte MissingInitialState()
        {
            byte missing=0;
            if(!worldReady)missing|=1;
            if(resourceBaseline==null)missing|=2;
            if(dropBaseline==null)missing|=4;
            if(stationBaseline==null)missing|=8;
            return missing;
        }
        private void TickInitialSync()
        {
            if(net.IsServer||InitialSyncReady||Time.unscaledTime<nextInitialSync)return;
            nextInitialSync=Time.unscaledTime+2f;
            byte missing = MissingInitialState();
            using var writer=new FastBufferWriter(8,Allocator.Temp);
            writer.WriteValueSafe(missing);
            net.CustomMessagingManager.SendNamedMessage("sandbox.initialSync",NetworkManager.ServerClientId,writer,NetworkDelivery.ReliableSequenced);
        }
        private void ReceiveInitialSync(ulong sender,FastBufferReader reader)
        {
            if(!IsWorldChangeSender(sender))return;
            if (TryAcceptInitialSync(sender, reader, Time.unscaledTimeAsDouble, out byte missing))
                SendInitialState(sender, missing);
        }

        private const byte AllInitialState = 0x0F;
        // The client retries every two seconds. Count the automatic join snapshot too.
        private const double InitialSyncCooldown = 1.0;
        private readonly Dictionary<ulong, double> initialSyncDeadlines = new();

        private bool ReserveInitialSync(ulong sender, double now)
        {
            if (initialSyncDeadlines.TryGetValue(sender, out double deadline) && now < deadline)
                return false;
            initialSyncDeadlines[sender] = now + InitialSyncCooldown;
            return true;
        }

        private bool TryAcceptInitialSync(ulong sender, FastBufferReader reader, double now, out byte missing)
        {
            missing = 0;
            if (reader.Length - reader.Position != sizeof(byte)) return false;
            reader.ReadValueSafe(out byte mask);
            if (mask == 0 || (mask & ~AllInitialState) != 0 || !ReserveInitialSync(sender, now))
                return false;
            missing = mask;
            return true;
        }
        private void SendInitialState(ulong sender, byte missing)
        {
            if (!CanProcessHostMessages) return;
            if ((missing & 1) != 0 && builder)
            {
                string current = builder.NetworkBuildings();
                if (HouseBuilder.IsValidBuildingSnapshot(current)) SendWorld("sandbox.world", sender, current);
            }
            if((missing&2)!=0&&resources)SendWorld("sandbox.resources",sender,resources.NetworkResources());
            if((missing&4)!=0)SendWorld("sandbox.drops",sender,drops.NetworkDrops());
            if((missing&8)!=0&&stationInventory)SendWorld("sandbox.stations",sender,stationInventory.NetworkStations());
        }
        private float nextAtmosphere;
        private void TickAtmosphere()
        {
            if(!net.IsServer||Time.unscaledTime<nextAtmosphere)return;
            nextAtmosphere=Time.unscaledTime+2f;
            var atmosphere=GetComponent<IslandAtmosphere>();
            if(!atmosphere)return;
            using var writer=new FastBufferWriter(16,Allocator.Temp);
            writer.WriteValueSafe(atmosphere.WorldHours);
            foreach(var id in net.ConnectedClientsIds)
                if(id!=net.LocalClientId)net.CustomMessagingManager.SendNamedMessage("sandbox.clock",id,writer,NetworkDelivery.UnreliableSequenced);
        }
        private void ReceiveClock(ulong sender,FastBufferReader reader)
        {
            if(net.IsServer||sender!=NetworkManager.ServerClientId)return;
            if(reader.Length-reader.Position!=sizeof(float))return;
            reader.ReadValueSafe(out float hours);
            if(!IslandAtmosphere.IsValidNetworkClock(hours))return;
            var atmosphere=GetComponent<IslandAtmosphere>();
            if(atmosphere)atmosphere.SetNetworkClock(hours);
        }
        internal static void CheckClockSync()
        {
            if(!IslandAtmosphere.IsValidNetworkClock(0)||!IslandAtmosphere.IsValidNetworkClock(24)||
                !IslandAtmosphere.IsValidNetworkClock(1000000)||IslandAtmosphere.IsValidNetworkClock(-.01f)||
                IslandAtmosphere.IsValidNetworkClock(float.NaN)||IslandAtmosphere.IsValidNetworkClock(float.PositiveInfinity))
                throw new System.InvalidOperationException("Проверка диапазона сетовых часов");
            if(Mathf.Abs(IslandAtmosphere.CorrectClock(12,13,.1f,1.5f)-12.15f)>.0001f||
                Mathf.Abs(IslandAtmosphere.CorrectClock(12,11,.1f,1.5f)-11.85f)>.0001f||
                IslandAtmosphere.CorrectClock(12,13,0,1.5f)!=12||
                IslandAtmosphere.CorrectClock(12,float.NaN,.1f,1.5f)!=12)
                throw new System.InvalidOperationException("Проверка плавной коррекции сетовых часов");
        }
        private readonly Dictionary<ulong,Vector3> peerPositions=new();
        private readonly Dictionary<ulong,Quaternion> peerRotations=new();
        private readonly Dictionary<ulong,float> peerHealth=new();
        private readonly Dictionary<ulong,int> peerEquipment=new();
        private readonly Dictionary<ulong,GearKind?[]> peerGear=new();
        private readonly Dictionary<ulong,double> peerRespawnRequests=new();
        // Team (P2.21 / R37): a host-authoritative roster of cooperative players
        // keyed by client id strings. The host is the initial leader; guests
        // receive the roster and render teammates as group markers. Invitations
        // live in a host-side ledger keyed by the invitee id.
        private TeamRoster team;
        private readonly Dictionary<string, TeamInvite> teamInvites = new();
        private readonly Dictionary<ulong, MessageBudget> teamBudgets = new();
        private bool respawnGranted;
        private float nextRespawnRequest;
        internal bool HasPeerNear(Vector3 position, float radius)
        {
            if (!IsFinite(position) || float.IsNaN(radius) || float.IsInfinity(radius) || radius < 0) return true;
            float radiusSquared = radius * radius;
            foreach (var peer in peerPositions.Values)
            {
                if (!IsFinite(peer)) return true;
                if ((peer - position).sqrMagnitude < radiusSquared) return true;
            }
            return false;
        }
        private static bool IsFinite(Vector3 value) =>
            !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
            !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
            !float.IsNaN(value.z) && !float.IsInfinity(value.z);
        private readonly Dictionary<ulong,ulong> nextCombatReceipt=new();
        private ulong lastCombatReceipt;
        private readonly Dictionary<ulong, ulong> doorDestroySequences = new();
        private readonly Dictionary<ulong, string> doorDestroyKeys = new();
        private readonly Dictionary<ulong, MessageBudget> doorDestroyBudgets = new();
        private readonly HashSet<string> demolishedDoorKeys = new();
        private ulong nextDoorDestroySequence;
        private ulong pendingDoorDestroySequence;
        private string pendingDoorDestroyKey;
        private float nextDoorDestroyRetry;
        private float LocalHealth=>GetComponent<SurvivalVitals>() is SurvivalVitals v?Mathf.Clamp(v.Health,0,100):100;
        private int LocalGear(EquipSlot slot) =>
            GetComponent<PlayerInventory>() is PlayerInventory inv ? EncodeGear(inv.GetEquipped(slot)) : -1;
        private void SmoothPeers()
        {
            float blend=1-Mathf.Exp(-15f*Time.unscaledDeltaTime);
            foreach(var pair in peers)
            {
                if(!pair.Value||!peerPositions.TryGetValue(pair.Key,out var position)||!peerRotations.TryGetValue(pair.Key,out var rotation))continue;
                var t=pair.Value.transform;
                t.position=(t.position-position).sqrMagnitude>100f?position:Vector3.Lerp(t.position,position,blend);
                t.rotation=Quaternion.Slerp(t.rotation,rotation,blend);
            }
        }
        private void RemovePeer(ulong id)
        {
            if (authenticatedPlayers.TryGetValue(id, out string playerId))
            {
                authenticatedPlayers.Remove(id);
                if (authenticatedPlayerOwners.TryGetValue(playerId, out ulong owner) && owner == id)
                    authenticatedPlayerOwners.Remove(playerId);
            }
            if(peers.TryGetValue(id,out var avatar)&&avatar)Destroy(avatar);
            pendingPoses.Remove(id);
            poseBudgets.Remove(id);
            meleeBudgets.Remove(id);
            raidBudgets.Remove(id);
            ForgetIdentity(id);
            pickupOwners.Remove(id);
            boxOwners.Remove(id);
            furnaceOwners.Remove(id);
            depositOwners.Remove(id);
            fuelOwners.Remove(id);
            claimOwners.Remove(id);
            claimPutOwners.Remove(id);
            placementJournals.Remove(id);
            claimLockJournals.Remove(id);
            lockJournals.Remove(id);
            doorDestroySequences.Remove(id);
            doorDestroyKeys.Remove(id);
            doorDestroyBudgets.Remove(id);
            pickupBudgets.Remove(id);
            stationCommandBudgets.Remove(id);
            initialSyncDeadlines.Remove(id);
            peerRespawnRequests.Remove(id);
            teamBudgets.Remove(id);
            teamInvites.Remove(id.ToString());
            if (team != null && team.IsMember(id.ToString()))
            {
                // A member leaving just drops out; the host leaving disbands.
                PlayerTeam.Leave(team, id.ToString());
            }
            peers.Remove(id);peerPositions.Remove(id);peerRotations.Remove(id);peerHealth.Remove(id);peerEquipment.Remove(id);peerGear.Remove(id);nextMelee.Remove(id);meleeBudgets.Remove(id);nextCombatReceipt.Remove(id);
        }
        internal bool TryBeginNetworkRespawn()
        {
            if(RequestedMode!=2)return true;
            if(!net||!net.IsConnectedClient||!InitialSyncReady)return false;
            if(respawnGranted){respawnGranted=false;return true;}
            if(Time.unscaledTime>=nextRespawnRequest)
            {
                nextRespawnRequest=Time.unscaledTime+1f;
                using var writer=new FastBufferWriter(sizeof(byte),Allocator.Temp);
                writer.WriteValueSafe((byte)0);
                net.CustomMessagingManager.SendNamedMessage("sandbox.respawn1",NetworkManager.ServerClientId,writer,NetworkDelivery.ReliableSequenced);
            }
            return false;
        }
        internal void CompleteNetworkRespawn()
        {
            if(RequestedMode!=2||!net||!net.IsConnectedClient)return;
            using var writer=new FastBufferWriter(sizeof(byte),Allocator.Temp);
            writer.WriteValueSafe((byte)2);
            net.CustomMessagingManager.SendNamedMessage("sandbox.respawn1",NetworkManager.ServerClientId,writer,NetworkDelivery.ReliableSequenced);
        }
        private void ReceiveRespawn(ulong sender,FastBufferReader reader)
        {
            if(reader.Length-reader.Position!=sizeof(byte))return;
            reader.ReadValueSafe(out byte operation);
            if(net.IsServer)
            {
                if(!net.ConnectedClients.ContainsKey(sender))return;
                if(operation==0)
                {
                    double now=Time.unscaledTimeAsDouble;
                    if(peerRespawnRequests.TryGetValue(sender,out double nextRequest)&&now<nextRequest)return;
                    peerRespawnRequests[sender]=now+1d;
                    bool alive=peerHealth.TryGetValue(sender,out float health);
                    if(!CanApprovePeerRespawn(true,alive,health))return;
                    using var grant=new FastBufferWriter(sizeof(byte),Allocator.Temp);
                    grant.WriteValueSafe((byte)1);
                    net.CustomMessagingManager.SendNamedMessage("sandbox.respawn1",sender,grant,NetworkDelivery.ReliableSequenced);
                }
                else if(operation==2&&peerHealth.TryGetValue(sender,out float accepted)&&accepted==0f)
                    peerHealth[sender]=100f;
                return;
            }
            if(operation==1&&sender==NetworkManager.ServerClientId&&net.IsConnectedClient)
                respawnGranted=true;
        }
        private static bool CanApprovePeerRespawn(bool connected,bool hasHealth,float health)=>
            connected&&hasHealth&&FiniteVital(health)&&health==0f;
#if UNITY_EDITOR
        internal static void CheckPeerRespawnApproval()
        {
            if(!CanApprovePeerRespawn(true,true,0)||CanApprovePeerRespawn(false,true,0)||
                CanApprovePeerRespawn(true,false,0)||CanApprovePeerRespawn(true,true,1)||
                CanApprovePeerRespawn(true,true,float.NaN))
                throw new System.InvalidOperationException("Возрождение peer требует принятой сервером смерти и активного подключения");
        }
#endif
        private void PeerDisconnected(ulong id)
        {
            RemovePeer(id);
            if(id==net?.LocalClientId){respawnGranted=false;nextRespawnRequest=0;}
            if(!net)return;
            if(RequestedMode==2&&(id==net.LocalClientId||!net.IsConnectedClient))
            {
                clientStartupDeadline = EnsureClientStartupDeadline(Time.unscaledTime, clientStartupDeadline);
                if (RequireSecureGameTransport) RequestedAdmissionTicket = null;
                ResetClientSync();retryConnectionAt=NextReconnectAttempt(Time.unscaledTime);
                foreach(var key in new List<ulong>(peers.Keys))RemovePeer(key);
                return;
            }
            if(!net.IsServer)return;
            using var writer=new FastBufferWriter(16,Allocator.Temp);
            writer.WriteValueSafe(id);
            foreach(var client in net.ConnectedClientsIds)
                if(client!=id&&client!=net.LocalClientId)net.CustomMessagingManager.SendNamedMessage("sandbox.leave",client,writer,NetworkDelivery.ReliableSequenced);
            PublishTeamState();
        }
        // Reliable leave and unreliable poses have no shared delivery order.
        // Keep departed IDs until the client starts a new session.
        private readonly HashSet<ulong> departedPeers = new();

        private void ReceiveLeave(ulong sender, FastBufferReader reader)
        {
            if (net.IsServer || !net.IsConnectedClient || sender != NetworkManager.ServerClientId) return;
            AcceptLeave(reader, net.LocalClientId);
        }

        private void AcceptLeave(FastBufferReader reader, ulong localId)
        {
            if (reader.Length - reader.Position != sizeof(ulong)) return;
            reader.ReadValueSafe(out ulong id);
            if (id == localId || id == NetworkManager.ServerClientId) return;
            if (departedPeers.Add(id)) RemovePeer(id);
        }
        private readonly Dictionary<ulong, MessageBudget> raidBudgets = new();
        private const int RaidBurst = 2;
        private const double RaidsPerSecond = 0.5;
        private const float MaxRaidPosition = 100000f;
        private static bool ValidRaidRequest(Vector3 position) =>
            Finite(position) && Mathf.Abs(position.x) <= MaxRaidPosition &&
            Mathf.Abs(position.y) <= MaxRaidPosition && Mathf.Abs(position.z) <= MaxRaidPosition;

        internal static bool IsValidRaidRequestForCheck(Vector3 position) => ValidRaidRequest(position);
        private readonly Dictionary<ulong,float> nextMelee=new();
        private readonly Dictionary<ulong, MessageBudget> meleeBudgets = new();
        private const int MeleeBurst = 2;
        private const double MeleesPerSecond = 2;
        // A single player's repeated melee hits are spaced by this per-player
        // cooldown so overlapping swings from one sender are serialized; another
        // player's cooldown is independent and never blocked by it.
        private const float MeleeCooldownSeconds = .5f;
        private static bool MeleeOnCooldown(float nextDeadline, float now) => now < nextDeadline;
        internal static float MeleeDamage(int kind)
        {
            if(kind==-1)return 5;
            if(kind==(int)ResourceKind.StoneAxe)return 15;
            if(kind==(int)ResourceKind.StonePickaxe)return 10;
            if(kind==(int)ResourceKind.Cleaver)return 34;
            if(kind==(int)ResourceKind.Cudgel)return 22;
            if(kind==(int)ResourceKind.Harpoon)return 42;
            if(kind==(int)ResourceKind.WoodenSpear)return 25;
            return 0;
        }
        public bool TryMelee(Ray ray,ResourceKind? item)
        {
            if(!registered||!net||!net.IsConnectedClient||(net.IsServer && !CanProcessHostMessages))return false;
            int kind=item.HasValue?(int)item.Value:-1;
            if(MeleeDamage(kind)<=0)return false;
            float best=3f;ulong target=0;bool found=false;
            foreach(var pair in peers)
            {
                if(!pair.Value)continue;
                var offset=pair.Value.transform.position-ray.origin;
                float distance=Vector3.Dot(offset,ray.direction);
                if(distance<=0||distance>=best||(offset-ray.direction*distance).sqrMagnitude>.36f)continue;
                best=distance;target=pair.Key;found=true;
            }
            if(!found)return false;
            foreach(var hit in Physics.RaycastAll(ray,best,~0,QueryTriggerInteraction.Ignore))
                if(!hit.collider.transform.IsChildOf(transform))return false;
            if(net.IsServer)ResolveMelee(net.LocalClientId,target,kind,ray.origin,ray.direction);
            else
            {
                using var writer=new FastBufferWriter(36,Allocator.Temp);
                writer.WriteValueSafe(target);writer.WriteValueSafe(kind);writer.WriteValueSafe(ray.origin);writer.WriteValueSafe(ray.direction);
                net.CustomMessagingManager.SendNamedMessage("sandbox.melee",NetworkManager.ServerClientId,writer,NetworkDelivery.ReliableSequenced);
            }
            return true;
        }
        private void ReceiveMelee(ulong sender,FastBufferReader reader)
        {
            if(!net.IsServer || !IsWorldChangeSender(sender) ||
                !SpendToken(meleeBudgets, sender, Time.unscaledTimeAsDouble, MeleeBurst, MeleesPerSecond) ||
                reader.Length-reader.Position!=sizeof(ulong)+sizeof(int)+sizeof(float)*6)return;
            reader.ReadValueSafe(out ulong target);reader.ReadValueSafe(out int kind);
            reader.ReadValueSafe(out Vector3 origin);reader.ReadValueSafe(out Vector3 direction);
            if(!Finite(origin)||!Finite(direction)||direction.sqrMagnitude<.9f||direction.sqrMagnitude>1.1f)return;
            if (target==ulong.MaxValue) { ResolveFieldStrike(sender,kind,origin,direction.normalized); return; }
            ResolveMelee(sender,target,kind,origin,direction.normalized);
        }
#if UNITY_EDITOR
        internal static void CheckMeleeValidation()
        {
            if(MeleeDamage(-1)!=5||MeleeDamage((int)ResourceKind.WoodenSpear)!=25||MeleeDamage(999)!=0||
                Finite(new Vector3(float.NaN,0,0))||!Finite(new Vector3(1,2,3))||
                Vector3.Dot(Vector3.forward,Vector3.back)>=.55f||Vector3.Dot(Vector3.forward,Vector3.forward)<.55f)
                throw new System.InvalidOperationException("Проверка направления и допустимости сетевого удара");
            var budgets = new Dictionary<ulong, MessageBudget>();
            if (!SpendToken(budgets, 1, 0, MeleeBurst, MeleesPerSecond) ||
                !SpendToken(budgets, 1, 0, MeleeBurst, MeleesPerSecond) ||
                SpendToken(budgets, 1, .49, MeleeBurst, MeleesPerSecond) ||
                !SpendToken(budgets, 1, 1, MeleeBurst, MeleesPerSecond) ||
                SpendToken(budgets, 1, 1, MeleeBurst, MeleesPerSecond) ||
                !SpendToken(budgets, 1, 1.5, MeleeBurst, MeleesPerSecond) ||
                !SpendToken(budgets, 1, 1.5, MeleeBurst, MeleesPerSecond) ||
                SpendToken(budgets, 1, 1.5, MeleeBurst, MeleesPerSecond))
                throw new System.InvalidOperationException("Неверный лимит сетевых запросов ближнего боя");
        }
#endif
        private static bool Finite(Vector3 v)=>!float.IsNaN(v.x)&&!float.IsInfinity(v.x)&&!float.IsNaN(v.y)&&!float.IsInfinity(v.y)&&!float.IsNaN(v.z)&&!float.IsInfinity(v.z);
        private void ResolveMelee(ulong sender,ulong target,int kind,Vector3? requestedOrigin=null,Vector3? requestedDirection=null)
        {
            if(!IsWorldChangeSender(sender)||sender==target||!net.ConnectedClients.ContainsKey(target))return;
            float damage=MeleeDamage(kind);if(damage<=0)return;
            if(nextMelee.TryGetValue(sender,out var deadline)&&MeleeOnCooldown(deadline,Time.unscaledTime))return;
            Vector3 from,to;
            if(sender==net.LocalClientId)from=transform.position+Vector3.up;
            else if(peerPositions.TryGetValue(sender,out var p))from=p;else return;
            if(target==net.LocalClientId)to=transform.position+Vector3.up;
            else if(peerPositions.TryGetValue(target,out var q))to=q;else return;
            if(sender!=net.LocalClientId)
            {
                if(!requestedOrigin.HasValue||!requestedDirection.HasValue||(requestedOrigin.Value-from).sqrMagnitude>2.25f)return;
                var aimed=to-requestedOrigin.Value;
                if(aimed.magnitude>3.5f||Vector3.Dot(requestedDirection.Value,aimed.normalized)<.55f)return;
            }
            var offset=to-from;
            if(offset.sqrMagnitude>12.25f)return;
            foreach(var hit in Physics.RaycastAll(from,offset.normalized,offset.magnitude,~0,QueryTriggerInteraction.Ignore))
                if(!hit.collider.transform.IsChildOf(transform))return;
            nextMelee[sender]=Time.unscaledTime+MeleeCooldownSeconds;
            if(target==net.LocalClientId)ApplyRaidDamage(damage);
            else
            {
                SendVitalsState(target,damage);
            }
        }
        private void SendVitalsState(ulong target,float damage)
        {
            if(!net.IsServer || !net.ConnectedClients.ContainsKey(target) ||
                !peerHealth.TryGetValue(target, out float targetHealth) || !FiniteVital(targetHealth))return;
            damage = ReduceDamageByArmor(damage, PeerArmorRating(target));
            if(damage <= 0f)return;
            if(!nextCombatReceipt.TryGetValue(target,out ulong sequence))sequence=0;
            if(sequence==ulong.MaxValue)return;
            float health = Mathf.Max(0, targetHealth - damage);
            if(!IsExpectedCombatHealth(targetHealth, health) || health >= targetHealth)return;
            sequence++;nextCombatReceipt[target]=sequence;
            // Poses are the only victim state the LAN host has. Never substitute
            // the host's hunger, thirst, or stamina for the guest's local values.
            peerHealth[target] = health;
            using var writer=new FastBufferWriter(sizeof(ulong)+sizeof(float),Allocator.Temp);
            writer.WriteValueSafe(sequence);writer.WriteValueSafe(health);
            net.CustomMessagingManager.SendNamedMessage("sandbox.vitals1",target,writer,NetworkDelivery.ReliableSequenced);
        }
        private void ReceiveVitalsState(ulong sender,FastBufferReader reader)
        {
            if(!IsWorldSnapshotSender(sender)||reader.Length-reader.Position!=sizeof(ulong)+sizeof(float))return;
            reader.ReadValueSafe(out ulong sequence);reader.ReadValueSafe(out float health);
            if(!FiniteVital(health))return;
            if(sequence==0||sequence<=lastCombatReceipt)return;
            var vitals=GetComponent<SurvivalVitals>();
            if(!vitals||!IsExpectedCombatHealth(vitals.Health, health)||health>=vitals.Health)return;
            var inventory=GetComponent<PlayerInventory>();
            if(!inventory||!inventory.TryApplyCombatHealth(health))return;
            lastCombatReceipt=sequence;
        }
        private static bool FiniteVital(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value)&&value>=0&&value<=100;
        private void ApplyRaidDamage(float damage)
        {
            if(float.IsNaN(damage)||float.IsInfinity(damage)||damage<=0||damage>100)return;
            var inventory = GetComponent<PlayerInventory>();
            if (inventory) damage = inventory.ReduceIncomingDamage(damage);
            if(damage <= 0f)return;
            var vitals=GetComponent<SurvivalVitals>();
            if(vitals)vitals.Damage(damage,true);
        }
        private int PeerArmorRating(ulong id) =>
            peerGear.TryGetValue(id, out var set) ? GearCatalog.ArmorRatingOf(set) : 0;
        internal static float ReduceDamageByArmor(float damage,int armorRating) =>
            float.IsNaN(damage)||float.IsInfinity(damage)||damage<=0f?0f:Mathf.Max(0f,damage-armorRating);
#if UNITY_EDITOR
        internal static bool IsNewCombatReceipt(ulong received,ulong last)=>received!=0&&received>last;
        internal static bool IsExpectedCombatHealth(float current,float authoritative)=>
            FiniteVital(current)&&FiniteVital(authoritative)&&authoritative<=current+.01f;
        internal static void CheckCombatReceiptValidation()
        {
            if(!IsNewCombatReceipt(1,0)||IsNewCombatReceipt(1,1)||IsNewCombatReceipt(0,0)||!IsNewCombatReceipt(3,1)||
                !IsExpectedCombatHealth(100,85)||!IsExpectedCombatHealth(100,65)||!IsExpectedCombatHealth(10,0)||IsExpectedCombatHealth(85,90)||
                IsExpectedCombatHealth(100,float.NaN)||!IsNewCombatHealth(100,85)||!IsNewCombatHealth(10,0)||
                IsNewCombatHealth(85,85)||IsNewCombatHealth(85,90))
                throw new System.InvalidOperationException("Проверка квитанций боевого урона");
        }
        internal static bool IsNewCombatHealth(float current,float authoritative) =>
            IsExpectedCombatHealth(current, authoritative) && authoritative < current;
#else
        internal static bool IsExpectedCombatHealth(float current,float authoritative) =>
            FiniteVital(current) && FiniteVital(authoritative) && authoritative <= current + .01f;
#endif
        private void ReceiveRaidDamage(ulong sender,FastBufferReader reader)
        {
            if(!IsWorldSnapshotSender(sender)||reader.Length-reader.Position!=sizeof(float))return;
            reader.ReadValueSafe(out float damage);
            if(net.IsServer)return;
            ApplyRaidDamage(damage);
            var vitals=GetComponent<SurvivalVitals>();
            if(vitals)vitals.GetComponent<PlayerInventory>()?.SaveForExit();
        }
        private void DamageRaidPeers(ulong origin,Vector3 position,bool heavy)
        {
            float radius=heavy?3f:2f;
            float maximum=heavy?100f:65f;
            if(origin!=net.LocalClientId)
                ApplyRaidDamage(maximum*Mathf.Clamp01(1-Vector3.Distance(transform.position+Vector3.up,position)/radius));
            foreach(var pair in peers)
            {
                if(pair.Key==origin||!pair.Value||!net.ConnectedClients.ContainsKey(pair.Key))continue;
                float damage=maximum*Mathf.Clamp01(1-Vector3.Distance(pair.Value.transform.position,position)/radius);
                if(damage<=0)continue;
                using var writer=new FastBufferWriter(16,Allocator.Temp);
                writer.WriteValueSafe(damage);
                net.CustomMessagingManager.SendNamedMessage("sandbox.raidDamage",pair.Key,writer,NetworkDelivery.ReliableSequenced);
                SendVitalsState(pair.Key, damage);
            }
        }
        public void SendRaidEffect(Vector3 position,bool heavy)
        {
            if(!registered||!net||!net.IsConnectedClient||(net.IsServer && !CanProcessHostMessages))return;
            if(net.IsServer){DamageRaidPeers(net.LocalClientId,position,heavy);BroadcastRaid(net.LocalClientId,position,heavy);}
            else WriteRaid(NetworkManager.ServerClientId,position,heavy);
        }
        private void WriteRaid(ulong target,Vector3 position,bool heavy)
        {
            using var writer=new FastBufferWriter(32,Allocator.Temp);
            writer.WriteValueSafe(position);writer.WriteValueSafe(heavy);
            net.CustomMessagingManager.SendNamedMessage("sandbox.raidFx",target,writer,NetworkDelivery.ReliableSequenced);
        }
        private void BroadcastRaid(ulong origin,Vector3 position,bool heavy)
        {
            foreach(var id in net.ConnectedClientsIds)
                if(id!=origin&&id!=net.LocalClientId)WriteRaid(id,position,heavy);
        }
        private void ReceiveRaid(ulong sender,FastBufferReader reader)
        {
            if(net.IsServer ? !IsWorldChangeSender(sender) : !IsWorldSnapshotSender(sender))return;
            if(reader.Length-reader.Position!=sizeof(float)*3+sizeof(bool))return;
            reader.ReadValueSafe(out Vector3 position);reader.ReadValueSafe(out bool heavy);
            if(!ValidRaidRequest(position))return;
            if(net.IsServer)
            {
                if(!peers.TryGetValue(sender,out var avatar)||!avatar||(avatar.transform.position-position).sqrMagnitude>3600f)return;
                if (!SpendToken(raidBudgets, sender, Time.unscaledTimeAsDouble, RaidBurst, RaidsPerSecond)) return;
                if (!builder || !builder.DetonateRaid(position, heavy, false)) return;
                DamageRaidPeers(sender,position,heavy);
                RaidEffects.Play(position,heavy);BroadcastRaid(sender,position,heavy);
            }
            else if(sender==NetworkManager.ServerClientId)RaidEffects.Play(position,heavy);
        }
        [System.Serializable] private class WorldState { public int version = 2; public List<PieceState> pieces=new(); }
        [System.Serializable] private class PieceState { public int kind,rotation,tier,health; public float decayFraction; public Vector3 position; public bool open; public PlayerInventory.LockData lockData; }
        [System.Serializable] private class WorldDelta
        {
            public List<PieceState> upserts = new();
            public List<string> removals = new();
            public int Count => upserts.Count + removals.Count;
        }
        private string baseline;
        private PlayerInventory stationInventory;
        private string stationBaseline;
        private float nextStations;
        private void PublishStations()
        {
            var snapshot = stationInventory.NetworkStations();
            if (snapshot == null) return;
            stationBaseline = snapshot;
            foreach(var id in net.ConnectedClientsIds)
                if(id!=net.LocalClientId)SendWorld("sandbox.stations",id,stationBaseline);
        }
        private void ReceiveStations(ulong sender,FastBufferReader reader)
        {
            if (!IsWorldSnapshotSender(sender)) return;
            try
            {
                if (!TryReadWorldMessage(reader, out string json)) return;
                AcceptStationSnapshot(json);
            }
            catch (System.Exception e) { Debug.LogWarning("Ошибка приёма станций LAN. " + e.Message); }
        }

        private void AcceptStationSnapshot(string json)
        {
            if (!stationInventory) stationInventory = GetComponent<PlayerInventory>();
            if (!stationInventory || !stationInventory.ApplyNetworkStations(json)) return;
            // Compare future changes against the normalized state after restoration.
            stationBaseline = stationInventory.NetworkStations();
        }
        private void ReceiveStationDelta(ulong sender,FastBufferReader reader)
        {
            if(!IsWorldChangeSender(sender)||!stationInventory||!stationInventory.SaveReady)return;
            if (!TryReadWorldMessage(reader, out string json)) return;
            try { if (stationInventory.ApplyStationChanges(json)) PublishStations(); }
            catch(System.Exception e){Debug.LogWarning("LAN stations: "+e.Message);}
        }
        private void TickStations()
        {
            if(Time.unscaledTime<nextStations)return;
            nextStations=Time.unscaledTime+1f;
            if(!stationInventory)stationInventory=GetComponent<PlayerInventory>();
            if(!stationInventory||!stationInventory.SaveReady)return;
            var current=stationInventory.NetworkStations();
            if(current==null)return;
            if(net.IsServer){if(current!=stationBaseline)PublishStations();return;}
            SendStationChanges(current);
        }

        private void SendStationChanges(string current)
        {
            if(stationBaseline==null||current==stationBaseline)return;
            var delta=stationInventory.StationChanges(stationBaseline,current);
            if (SendWorld("sandbox.stationDelta", NetworkManager.ServerClientId, delta))
                stationBaseline = current;
        }
        private DropPersistence drops;
        private string dropBaseline;
        private float nextDrops;
        private readonly Dictionary<ulong, ulong> pickupOwners = new();
        private string pickupEndpoint;
        private float pickupDeadline;

        private readonly Dictionary<ulong, ulong> boxOwners = new();
        private readonly Dictionary<ulong, ulong> furnaceOwners = new();
        private readonly Dictionary<ulong, ulong> depositOwners = new();
        private readonly Dictionary<ulong, ulong> fuelOwners = new();
        private readonly Dictionary<ulong, ulong> claimOwners = new();
        private readonly Dictionary<ulong, ulong> claimPutOwners = new();
        // Container and station commands share one host-side budget per connected client.
        private const int StationCommandBurst = 16;
        private const double StationCommandsPerSecond = 4;
        private readonly Dictionary<ulong, MessageBudget> stationCommandBudgets = new();

        // A player may hold at most one in-flight transaction per endpoint, keyed
        // by the transaction's owner id. Retrying the same transaction is accepted;
        // a different owner is a second, simultaneous transaction on the same
        // endpoint and is rejected, so overlapping actions from one player cannot
        // duplicate or lose items. Two players act independently because the
        // binding is keyed by sender.
        private static bool EndpointOwnerMatches(Dictionary<ulong, ulong> owners, ulong sender, ulong owner) =>
            !owners.TryGetValue(sender, out var bound) || bound == owner;

        private string DepositEndpoint => "box-put-client:" + pickupEndpoint;
        private float boxDeadline;
        private string BoxEndpoint => "box-client:" + pickupEndpoint;

        private string FurnaceEndpoint(bool deposit) =>
            (deposit ? "furnace-put-client:" : "furnace-client:") + VerifiedBoxOwner + "/" + pickupEndpoint;

        private string TransferEndpoint(ContainerRoute route, bool deposit)
        {
            if (route == ContainerRoute.Claim)
                return (deposit ? "claim-put-client:" : "claim-client:") + VerifiedBoxOwner + "/" + pickupEndpoint;
            if (route == ContainerRoute.Furnace) return FurnaceEndpoint(deposit);
            return deposit ? DepositEndpoint : BoxEndpoint;
        }

        private bool SupportsTransfer(ContainerRoute route) =>
            route == ContainerRoute.Box || (VerifiedBoxOwner != null &&
                (route == ContainerRoute.Claim ? stationInventory.HostSupportsClaimTransfer : stationInventory.HostSupportsFurnaceTransfer));

        internal bool RequestBox(string id, ResourceKind kind, int amount, ContainerRoute route = ContainerRoute.Box)
        {
            if (RequestedMode != 2 || !InitialSyncReady || !stationInventory ||
                !SupportsTransfer(route) ||
                !stationInventory.BeginBox(TransferEndpoint(route, false), id, kind, amount)) return false;
            SendBox();
            return true;
        }

        internal bool RequestDeposit(string id, int from, int room, ContainerRoute route = ContainerRoute.Box)
        {
            if (RequestedMode != 2 || !InitialSyncReady || !stationInventory ||
                !stationInventory.HostSupportsDeposits || !SupportsTransfer(route) ||
                !stationInventory.BeginDeposit(TransferEndpoint(route, true), id, from, room)) return false;
            SendBox();
            return true;
        }

        private readonly Dictionary<ulong, ulong> lockJournals = new();
        private string LockEndpoint => "box-lock-client:" + VerifiedBoxOwner + "/" + pickupEndpoint;

        private enum StationCommand { BoxLock, ClaimPlace, ClaimLock }
        private readonly Dictionary<ulong, ulong> claimLockJournals = new();
        private string ClaimLockEndpoint => "claim-lock-client:" + VerifiedBoxOwner + "/" + pickupEndpoint;

        internal bool RequestBoxLock(GameObject root, bool upgrade = false, bool claim = false)
        {
            if (RequestedMode != 2 || !InitialSyncReady || !stationInventory || VerifiedBoxOwner == null) return false;
            if (claim ? !stationInventory.BeginClaimLock(ClaimLockEndpoint, root, VerifiedBoxOwner, upgrade)
                : !stationInventory.HostSupportsBoxLock || !stationInventory.BeginBoxLock(LockEndpoint, root, VerifiedBoxOwner, upgrade))
                return false;
            SendBox();
            return true;
        }

        private readonly Dictionary<ulong, ulong> placementJournals = new();
        private string PlacementEndpoint => "claim-place-client:" + VerifiedBoxOwner + "/" + pickupEndpoint;

        internal bool RequestClaimPlacement(Vector3 point, float yaw, int slot)
        {
            if (RequestedMode != 2 || !InitialSyncReady || !stationInventory || VerifiedBoxOwner == null ||
                !stationInventory.BeginPlacement(PlacementEndpoint, point, yaw, slot)) return false;
            SendBox();
            return true;
        }

        private void ReceiveStationRequest(ulong sender, FastBufferReader reader, StationCommand command)
        {
            bool placement = command == StationCommand.ClaimPlace;
            bool claim = command == StationCommand.ClaimLock;
            var journals = placement ? placementJournals : claim ? claimLockJournals : lockJournals;
            if (!IsWorldChangeSender(sender) || !stationInventory || !verifiedOwners.TryGetValue(sender, out var identity) ||
                !SpendToken(stationCommandBudgets, sender, Time.unscaledTimeAsDouble, StationCommandBurst, StationCommandsPerSecond) ||
                !TryReadPickup(reader, PickupMessage.Request, out var packet) ||
                !EndpointOwnerMatches(journals, sender, packet.owner)) return;
            Vector3? position = peerPositions.TryGetValue(sender, out var peer) ? peer : null;
            var result = placement
                ? stationInventory.GrantPlacement(packet.owner, packet.sequence, packet.id, packet.kind, packet.amount, position, identity)
                : stationInventory.GrantBoxLock(packet.owner, packet.sequence, packet.id,
                packet.kind, packet.amount, position, identity, claim);
            if (result == null) return;
            journals[sender] = packet.owner;
            using var writer = new FastBufferWriter(44, Allocator.Temp);
            WritePickup(writer, result, result.Count);
            writer.WriteValueSafe(result.Durability);
            net.CustomMessagingManager.SendNamedMessage(placement ? "sandbox.claimPlaced1" : claim ? "sandbox.claimLockResult1" : "sandbox.boxLockResult1", sender, writer, NetworkDelivery.ReliableSequenced);
        }

        private void ReceiveStationResult(ulong sender, FastBufferReader reader, StationCommand command)
        {
            bool placement = command == StationCommand.ClaimPlace;
            bool claim = command == StationCommand.ClaimLock;
            if (!IsWorldSnapshotSender(sender) || !stationInventory || VerifiedBoxOwner == null ||
                !TryReadPickup(reader, PickupMessage.Grant, out var packet)) return;
            stationInventory.ReceiveBox(placement ? PlacementEndpoint : claim ? ClaimLockEndpoint : LockEndpoint, packet.owner, packet.sequence, packet.id,
                packet.kind, packet.amount, packet.durability, lockOperation: !placement, placement: placement);
        }

        private void SendStationCommand(string endpoint, string message)
        {
            var pending = stationInventory.PickupToSend(endpoint);
            if (pending == null || !pending.Pending) return;
            using var writer = new FastBufferWriter(40, Allocator.Temp);
            WritePickup(writer, pending, pending.Capacity);
            net.CustomMessagingManager.SendNamedMessage(message, NetworkManager.ServerClientId,
                writer, NetworkDelivery.ReliableSequenced);
        }

        private void SendBox()
        {
            boxDeadline = Time.unscaledTime + 3f;
            SendBoxRequest(BoxEndpoint, false);
            if (stationInventory.HostSupportsDeposits) SendBoxRequest(DepositEndpoint, true);
            if (SupportsTransfer(ContainerRoute.Claim))
            {
                SendBoxRequest(TransferEndpoint(ContainerRoute.Claim, false), false, ContainerRoute.Claim);
                SendBoxRequest(TransferEndpoint(ContainerRoute.Claim, true), true, ContainerRoute.Claim);
            }
            if (SupportsTransfer(ContainerRoute.Furnace))
            {
                SendBoxRequest(FurnaceEndpoint(false), false, ContainerRoute.Furnace);
                SendBoxRequest(FurnaceEndpoint(true), true, ContainerRoute.Furnace);
            }
            if (VerifiedBoxOwner == null) return;
            var claimRequest = stationInventory.PickupToSend(ClaimLockEndpoint);
            if (stationInventory.HostSupportsClaimLock && claimRequest != null &&
                (PlayerInventory.IsUpgradeCommand(claimRequest.Capacity) ? stationInventory.HostSupportsClaimUpgrade :
                    claimRequest.Capacity == PlayerInventory.BoxLockCost || stationInventory.HostSupportsClaimToggle))
                SendStationCommand(ClaimLockEndpoint, "sandbox.claimLock1");
            if (stationInventory.HostSupportsClaimPlacement)
                SendStationCommand(PlacementEndpoint, "sandbox.claimPlace1");
            if (!stationInventory.HostSupportsBoxLock) return;
            var request = stationInventory.PickupToSend(LockEndpoint);
            if (request == null || !request.Pending) return;
            if (PlayerInventory.IsUpgradeCommand(request.Capacity) ? !stationInventory.HostSupportsBoxUpgrade :
                request.Capacity != PlayerInventory.BoxLockCost && !stationInventory.HostSupportsBoxToggle) return;
            using var writer = new FastBufferWriter(40, Allocator.Temp);
            WritePickup(writer, request, request.Capacity);
            net.CustomMessagingManager.SendNamedMessage("sandbox.boxLock1", NetworkManager.ServerClientId,
                writer, NetworkDelivery.ReliableSequenced);
        }

        private void SendBoxRequest(string endpoint, bool deposit, ContainerRoute route = ContainerRoute.Box)
        {
            var request = stationInventory.PickupToSend(endpoint);
            if (request == null || !request.Pending) return;
            using var writer = new FastBufferWriter(deposit ? 44 : 40, Allocator.Temp);
            WritePickup(writer, request, request.Capacity);
            if (deposit) writer.WriteValueSafe(request.ReservedWear);
            net.CustomMessagingManager.SendNamedMessage(
                route == ContainerRoute.Claim ? (deposit ? "sandbox.claimPut1" : "sandbox.claimTake1") :
                route == ContainerRoute.Furnace ? (deposit ? "sandbox.furnacePut1" : "sandbox.furnaceTake1") :
                deposit ? "sandbox.boxPut1" : "sandbox.boxTake1", NetworkManager.ServerClientId,
                writer, NetworkDelivery.ReliableSequenced);
        }

        private void ReceiveBoxRequest(ulong sender, FastBufferReader reader, bool deposit, ContainerRoute route = ContainerRoute.Box)
        {
            var owners = route == ContainerRoute.Claim ? (deposit ? claimPutOwners : claimOwners) :
                route == ContainerRoute.Furnace ? (deposit ? fuelOwners : furnaceOwners) : (deposit ? depositOwners : boxOwners);
            if (!IsWorldChangeSender(sender) || !stationInventory ||
                !SpendToken(stationCommandBudgets, sender, Time.unscaledTimeAsDouble, StationCommandBurst, StationCommandsPerSecond) ||
                !TryReadPickup(reader, deposit ? PickupMessage.Grant : PickupMessage.Request, out var packet) ||
                !EndpointOwnerMatches(owners, sender, packet.owner)) return;
            Vector3? position = peerPositions.TryGetValue(sender, out var peer) ? peer : null;
            verifiedOwners.TryGetValue(sender, out var identity);
            var result = stationInventory.GrantBox(packet.owner, packet.sequence, packet.id,
                packet.kind, packet.amount, position, deposit ? packet.durability : (int?)null, identity, route);
            if (result == null) return;
            owners[sender] = packet.owner;
            using var writer = new FastBufferWriter(44, Allocator.Temp);
            WritePickup(writer, result, result.Count);
            writer.WriteValueSafe(result.Durability);
            net.CustomMessagingManager.SendNamedMessage(
                route == ContainerRoute.Claim ? (deposit ? "sandbox.claimRefund1" : "sandbox.claimGrant1") :
                route == ContainerRoute.Furnace ? (deposit ? "sandbox.furnaceRefund1" : "sandbox.furnaceGrant1") :
                deposit ? "sandbox.boxRefund1" : "sandbox.boxGrant1", sender, writer, NetworkDelivery.ReliableSequenced);
        }

        private void ReceiveBoxGrant(ulong sender, FastBufferReader reader, bool deposit, ContainerRoute route = ContainerRoute.Box)
        {
            if (!IsWorldSnapshotSender(sender) || !stationInventory ||
                !TryReadPickup(reader, PickupMessage.Grant, out var packet)) return;
            if (!SupportsTransfer(route)) return;
            stationInventory.ReceiveBox(TransferEndpoint(route, deposit), packet.owner, packet.sequence, packet.id,
                packet.kind, packet.amount, packet.durability, deposit);
        }

        public bool RequestPickup(DroppedItem item, PlayerInventory inventory)
        {
            if (RequestedMode != 2 || !InitialSyncReady || !item || item.Expired || !inventory || !inventory.SaveReady)
                return false;
            int capacity = Mathf.Min(1000, item.Count, inventory.FreeFor(item.Kind));
            if (!inventory.BeginPickup(pickupEndpoint, item, capacity)) return false;
            SendPickup(inventory);
            return true;
        }

        // Fixed-size messages avoid allocating based on an incoming string length.
        private static void WritePickup(FastBufferWriter writer, PickupTransaction transaction, int amount)
        {
            writer.WriteValueSafe(transaction.Owner);
            writer.WriteValueSafe(transaction.Sequence);
            writer.WriteValueSafe(System.Convert.ToUInt64(transaction.Id.Substring(0, 16), 16));
            writer.WriteValueSafe(System.Convert.ToUInt64(transaction.Id.Substring(16), 16));
            writer.WriteValueSafe((int)transaction.Kind);
            writer.WriteValueSafe(amount);
        }

        private enum PickupMessage { Request, Grant, Settlement }
        private struct PickupPacket
        {
            public ulong owner, sequence;
            public string id;
            public ResourceKind kind;
            public int amount, durability;
        }

        private static bool TryReadPickup(FastBufferReader reader, PickupMessage message, out PickupPacket packet)
        {
            packet = default;
            int size = message == PickupMessage.Settlement ? 20 : message == PickupMessage.Request ? 40 : 44;
            if (reader.Length - reader.Position != size) return false;
            reader.ReadValueSafe(out packet.owner);
            reader.ReadValueSafe(out packet.sequence);
            if (packet.owner == 0 || packet.sequence == 0 || packet.sequence == ulong.MaxValue) return false;
            if (message == PickupMessage.Settlement)
            {
                reader.ReadValueSafe(out packet.amount);
                return packet.amount >= 0 && packet.amount <= 1000;
            }
            reader.ReadValueSafe(out ulong high);
            reader.ReadValueSafe(out ulong low);
            reader.ReadValueSafe(out int value);
            reader.ReadValueSafe(out packet.amount);
            if (packet.amount < 0 || packet.amount > 1000 ||
                !System.Enum.IsDefined(typeof(ResourceKind), value)) return false;
            if (message == PickupMessage.Grant)
            {
                reader.ReadValueSafe(out packet.durability);
                if (packet.amount == 0 && packet.durability != 0) return false;
            }
            else if (packet.amount == 0) return false;
            packet.kind = (ResourceKind)value;
            packet.id = $"{high:x16}{low:x16}";
            return true;
        }

        // A successful pickup uses two messages. Dropped requests retry through the existing journal.
        private const int PickupBurst = 8;
        private const double PickupMessagesPerSecond = 8;
        private readonly Dictionary<ulong, MessageBudget> pickupBudgets = new();

        private bool TryAcceptPickup(ulong sender, FastBufferReader reader, PickupMessage message,
            double now, out PickupPacket packet)
        {
            packet = default;
            return SpendToken(pickupBudgets, sender, now, PickupBurst, PickupMessagesPerSecond) &&
                TryReadPickup(reader, message, out packet) &&
                EndpointOwnerMatches(pickupOwners, sender, packet.owner);
        }

        private void SendPickup(PlayerInventory inventory)
        {
            var pickup = inventory.PickupToSend(pickupEndpoint);
            if (pickup == null) return;
            pickupDeadline = Time.unscaledTime + 3f;
            if (!pickup.Pending)
            {
                SendSettlement(NetworkManager.ServerClientId, pickup, "sandbox.pickupSettle3");
                return;
            }
            using var writer = new FastBufferWriter(40, Allocator.Temp);
            WritePickup(writer, pickup, pickup.Capacity);
            net.CustomMessagingManager.SendNamedMessage("sandbox.pickup3", NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
        }

        private void ReceivePickup(ulong sender, FastBufferReader reader)
        {
            if (!IsWorldChangeSender(sender) || !drops || !drops.Ready ||
                !TryAcceptPickup(sender, reader, PickupMessage.Request, Time.unscaledTimeAsDouble, out var packet)) return;
            Vector3? position = peerPositions.TryGetValue(sender, out var peer) ? peer : null;
            var result = drops.CommitGrant(packet.owner, packet.sequence, packet.id, packet.kind, packet.amount, position);
            // A failed save can leave the grant in memory and the stack already reduced.
            var recorded = result ?? drops.GetResult(packet.owner);
            if (recorded != null && !recorded.Settled &&
                recorded.Matches(packet.sequence, packet.id, packet.kind, packet.amount))
                pickupOwners[sender] = packet.owner;
            if (result == null) return;
            if (result.Count > 0) PublishDrops();
            using var writer = new FastBufferWriter(44, Allocator.Temp);
            WritePickup(writer, result, result.Count);
            writer.WriteValueSafe(result.Durability);
            net.CustomMessagingManager.SendNamedMessage("sandbox.pickupGrant3", sender, writer, NetworkDelivery.ReliableSequenced);
        }

        private void ReceivePickupGrant(ulong sender, FastBufferReader reader)
        {
            if (!IsWorldSnapshotSender(sender) || !TryReadPickup(reader, PickupMessage.Grant, out var packet)) return;
            var inventory = GetComponent<PlayerInventory>();
            if (!inventory || !inventory.SaveReady) return;
            var pickup = inventory.FindPickup(pickupEndpoint);
            if (pickup == null || pickup.Owner != packet.owner ||
                !inventory.CommitPickup(pickup, packet.sequence, packet.id, packet.kind, packet.amount, packet.durability)) return;
            SendPickup(inventory);
        }

        private void SendSettlement(ulong target, PickupTransaction pickup, string message)
        {
            using var writer = new FastBufferWriter(20, Allocator.Temp);
            writer.WriteValueSafe(pickup.Owner);
            writer.WriteValueSafe(pickup.Sequence);
            writer.WriteValueSafe(pickup.Overflow);
            net.CustomMessagingManager.SendNamedMessage(message, target, writer, NetworkDelivery.ReliableSequenced);
        }

        private void ReceivePickupReturn(ulong sender, FastBufferReader reader)
        {
            if (!IsWorldChangeSender(sender) || !drops || !drops.Ready ||
                !TryAcceptPickup(sender, reader, PickupMessage.Settlement, Time.unscaledTimeAsDouble, out var packet)) return;
            var result = drops.CommitReturn(packet.owner, packet.sequence, packet.amount);
            if (result == null) return;
            pickupOwners[sender] = packet.owner;
            if (packet.amount > 0) PublishDrops();
            SendSettlement(sender, result, "sandbox.pickupAck3");
        }

        private void ReceivePickupAck(ulong sender, FastBufferReader reader)
        {
            if (!IsWorldSnapshotSender(sender) || !TryReadPickup(reader, PickupMessage.Settlement, out var packet)) return;
            var inventory = GetComponent<PlayerInventory>();
            if (!inventory || !inventory.SaveReady) return;
            inventory.CommitPickupAck(pickupEndpoint, packet.owner, packet.sequence, packet.amount);
        }
        private void PublishDrops()
        {
            dropBaseline=drops.NetworkDrops();
            if(dropBaseline==null)return;
            foreach(var id in net.ConnectedClientsIds)if(id!=net.LocalClientId)SendWorld("sandbox.drops",id,dropBaseline);
        }
        private void ReceiveDrops(ulong sender,FastBufferReader reader)
        {
            if (!IsWorldSnapshotSender(sender)) return;
            if (!TryReadWorldMessage(reader, out string json)) return;
            if(!drops)drops=GetComponent<DropPersistence>();
            if(!drops||!drops.Ready)return;
            try
            {
                if (drops.ApplyNetworkDrops(json))
                    // Reconcile may normalize identifiers, retire stale local drops,
                    // or preserve an in-flight creation. Compare future deltas against
                    // the state that now exists locally, not the wire representation.
                    dropBaseline = drops.NetworkDrops();
            }
            catch(System.Exception e){Debug.LogWarning("LAN drops: "+e.Message);}
        }
        private void ReceiveDropDelta(ulong sender,FastBufferReader reader)
        {
            if(!IsWorldChangeSender(sender)||!drops||!drops.Ready)return;
            if (!TryReadWorldMessage(reader, out string json)) return;
            try
            {
                var collected=drops.ApplyDropDelta(json);
                if(collected==null)return;
                var snapshot=drops.NetworkDrops();
                if(snapshot==null)return;
                bool changed=dropBaseline==null || drops.BuildDelta(dropBaseline,snapshot)!=null;
                dropBaseline=snapshot;
                foreach(var id in net.ConnectedClientsIds)
                {
                    if(id==net.LocalClientId)continue;
                    if(id==sender)SendWorld("sandbox.drops",id,DropPersistence.WithCollectedIds(snapshot,collected));
                    else if(changed)SendWorld("sandbox.drops",id,snapshot);
                }
            }
            catch(System.Exception e){Debug.LogWarning("LAN drops: "+e.Message);}
        }
        private void TickDrops()
        {
            if(Time.unscaledTime<nextDrops)return;
            nextDrops=Time.unscaledTime+.5f;
            if(!drops)drops=GetComponent<DropPersistence>();
            if(!drops||!drops.Ready)return;
            if(net.IsServer)
            {
                var current=drops.NetworkDrops();
                if(dropBaseline==null||drops.BuildDelta(dropBaseline,current)!=null)PublishDrops();
                return;
            }
            if(dropBaseline==null)return;
            var delta=drops.PendingDelta();
            if(delta!=null)SendWorld("sandbox.dropDelta",NetworkManager.ServerClientId,delta);
        }
        private ResourcePersistence resources;
        private string resourceBaseline;
        private float nextResources;
        private void ReceiveResources(ulong sender,FastBufferReader reader)
        {
            if (!IsWorldSnapshotSender(sender)) return;
            if (!TryReadWorldMessage(reader, out string json)) return;
            AcceptResourceSnapshot(json);
        }
        private void AcceptResourceSnapshot(string json)
        {
            if (!resources) resources = GetComponent<ResourcePersistence>();
            try
            {
                if (resources && resources.ApplyNetworkResources(json, false))
                    resourceBaseline = resources.NetworkResources();
            }
            catch(System.Exception e){Debug.LogWarning("LAN resources: "+e.Message);}
        }
        private void ReceiveResourceChanges(ulong sender,FastBufferReader reader)
        {
            if(!IsWorldChangeSender(sender))return;
            if (!TryReadWorldMessage(reader, out string json)) return;
            if (!resources || !peerPositions.TryGetValue(sender, out var peerPosition)) return;
            try
            {
                if (!resources.ApplyNetworkResourceChanges(json, peerPosition)) return;
                // Sending the accepted authoritative snapshot back to the owner acts as
                // an application receipt. Transport dispatch alone is not a commit.
                var accepted = resources.NetworkResources();
                if (accepted != null)
                {
                    resourceBaseline = accepted;
                    SendWorld("sandbox.resources", sender, accepted);
                    foreach (var id in net.ConnectedClientsIds)
                        if (id != net.LocalClientId && id != sender)
                            SendWorld("sandbox.resources", id, accepted);
                }
            }
            catch(System.Exception e){Debug.LogWarning("LAN resources: "+e.Message);}
        }
        private void PublishResources()
        {
            resourceBaseline=resources.NetworkResources();
            if(resourceBaseline==null)return;
            foreach(var id in net.ConnectedClientsIds)
                if(id!=net.LocalClientId)SendWorld("sandbox.resources",id,resourceBaseline);
        }
        internal void NotifyResourceStateChanged()
        {
            if(!net||!net.IsServer||!resources||!resources.Ready||!CanProcessHostMessages)return;
            var current=resources.NetworkResources();
            if(current!=null&&current!=resourceBaseline)PublishResources();
        }
        private void TickResources()
        {
            if(Time.unscaledTime<nextResources)return;
            nextResources=Time.unscaledTime+.5f;
            if(!resources)resources=GetComponent<ResourcePersistence>();
            if(!resources||!resources.Ready)return;
            var current=resources.NetworkResources();
            if(current==null)return;
            if(net.IsServer){if(current!=resourceBaseline)PublishResources();return;}
            SendResourceChanges(current);
        }
        private void SendResourceChanges(string current)
        {
            if (resourceBaseline == null || current == resourceBaseline) return;
            SendWorld("sandbox.resourceChanges", NetworkManager.ServerClientId, current);
        }
        private float nextWorld;
        private HouseBuilder builder;
        private bool worldReady;
        private static string Key(PieceState p) => BuildingKey(p.kind, p.rotation, p.position);
        internal static string BuildingKey(int kind, int rotation, Vector3 position) =>
            System.FormattableString.Invariant($"{kind}:{rotation}:{position.x:F2}:{position.y:F2}:{position.z:F2}");
        private static bool TryIndexBuildings(string json, out Dictionary<string, PieceState> index,
            bool enforceSnapshotLimits = false)
        {
            index = null;
            if (enforceSnapshotLimits ? !FitsWorldMessage(json) : string.IsNullOrEmpty(json)) return false;
            var state = new WorldState { version = 0, pieces = null };
            JsonUtility.FromJsonOverwrite(json, state);
            if (state.version != 2 || state.pieces == null ||
                (enforceSnapshotLimits && state.pieces.Count > HouseBuilder.MaxNetworkBuildings)) return false;

            // Distinct positions can share a key after rounding to centimetres.
            var result = new Dictionary<string, PieceState>(state.pieces.Count);
            foreach (var piece in state.pieces)
                if (piece == null || !result.TryAdd(Key(piece), piece)) return false;
            index = result;
            return true;
        }
        private const int MaxBuildingChanges = 200;
        private const int MaxWorldBytes = 120000;
        internal static bool FitsWorldMessage(string json) =>
            !string.IsNullOrEmpty(json) && json.Length <= MaxWorldBytes &&
            System.Text.Encoding.UTF8.GetByteCount(json) <= MaxWorldBytes;

        private bool IsWorldSnapshotSender(ulong sender) =>
            !net.IsServer && net.IsConnectedClient && sender == NetworkManager.ServerClientId;

        private bool IsWorldChangeSender(ulong sender) =>
            net.IsServer && sender != net.LocalClientId && net.ConnectedClients.ContainsKey(sender) &&
            (!RequiresTicketAdmission || authenticatedPlayers.ContainsKey(sender));

        private static bool RequiresTicketAdmission => Dedicated ||
            string.Equals(System.Environment.GetEnvironmentVariable(AdmissionTicketServerEnvironmentVariable), "1", System.StringComparison.Ordinal);

        internal bool TryGetAuthenticatedPlayerId(ulong clientId, out string playerId) =>
            authenticatedPlayers.TryGetValue(clientId, out playerId);

        private bool TryBindAuthenticatedPlayer(ulong clientId, string playerId)
        {
            if (!System.Guid.TryParse(playerId, out var parsed) || parsed == System.Guid.Empty) return false;
            string canonicalId = parsed.ToString("D");
            if (authenticatedPlayerOwners.TryGetValue(canonicalId, out ulong owner) && owner != clientId)
                return false;
            if (authenticatedPlayers.TryGetValue(clientId, out string previous) &&
                !string.Equals(previous, canonicalId, System.StringComparison.OrdinalIgnoreCase))
                return false;
            authenticatedPlayers[clientId] = canonicalId;
            authenticatedPlayerOwners[canonicalId] = clientId;
            return true;
        }

#if UNITY_EDITOR
        internal static void CheckAuthenticatedPlayerBinding()
        {
            var root = new GameObject("Проверка привязки игрового аккаунта");
            var network = root.AddComponent<SandboxNetwork>();
            try
            {
                string first = System.Guid.NewGuid().ToString("D");
                string second = System.Guid.NewGuid().ToString("D");
                if (!network.TryBindAuthenticatedPlayer(10, first) ||
                    !network.TryGetAuthenticatedPlayerId(10, out string bound) || bound != first ||
                    network.TryBindAuthenticatedPlayer(11, first) ||
                    network.TryBindAuthenticatedPlayer(10, second) ||
                    network.TryBindAuthenticatedPlayer(10, "not-an-account-id"))
                    throw new System.InvalidOperationException("Проверка уникальной server-side привязки аккаунта");
                network.RemovePeer(10);
                if (network.TryGetAuthenticatedPlayerId(10, out _) ||
                    !network.TryBindAuthenticatedPlayer(11, first))
                    throw new System.InvalidOperationException("Отключение должно освобождать привязку аккаунта");
            }
            finally { DestroyImmediate(root); }
        }
#endif

        private static bool TryReadWorldMessage(FastBufferReader reader, out string json)
        {
            json = null;
            int start = reader.Position;
            int remaining = reader.Length - start;
            if (remaining < sizeof(uint) || remaining > sizeof(uint) + MaxWorldBytes * sizeof(char))
                return false;

            // NGO 2.14 writes one uint character count followed by UTF-16 code units.
            reader.ReadValueSafe(out uint count);
            if (count == 0 || count > MaxWorldBytes ||
                remaining - sizeof(uint) != (int)count * sizeof(char)) return false;

            reader.Seek(start);
            reader.ReadValueSafe(out string value);
            if (!FitsWorldMessage(value)) return false;
            json = value;
            return true;
        }

#if UNITY_EDITOR
        private System.Action<string, ulong, string> captureWorldMessage;
#endif
        // Success means local dispatch only. The host may still reject the change.
        private bool SendWorld(string name, ulong target, string json)
        {
            if (!FitsWorldMessage(json)) return false;
            using var writer = new FastBufferWriter(json.Length * 2 + 32, Allocator.Temp);
            writer.WriteValueSafe(json);
#if UNITY_EDITOR
            if (captureWorldMessage != null)
            {
                captureWorldMessage(name, target, json);
                return true;
            }
#endif
            if (!net || !net.IsListening || net.CustomMessagingManager == null) return false;
            net.CustomMessagingManager.SendNamedMessage(name, target, writer, NetworkDelivery.ReliableFragmentedSequenced);
            return true;
        }
        private void PublishWorld()
        {
            PublishWorld(builder.NetworkBuildings());
        }
        private void PublishWorld(string current)
        {
            if (!TryPrepareWorld(current)) return;
            foreach (var id in net.ConnectedClientsIds)
                if (id != net.LocalClientId) SendWorld("sandbox.world", id, current);
        }

        private bool TryPrepareWorld(string current)
        {
            if (!HouseBuilder.IsValidBuildingSnapshot(current)) return false;
            baseline = current;
            worldReady = true;
            return true;
        }
        private void ReceiveWorld(ulong sender,FastBufferReader reader)
        {
            if (!IsWorldSnapshotSender(sender)) return;
            if(!builder)builder=GetComponent<HouseBuilder>();
            try
            {
                if (!TryReadWorldMessage(reader, out string json)) return;
                AcceptBuildingSnapshot(json);
            }
            catch (System.Exception e) { Debug.LogWarning("LAN: ошибка снимка построек " + e.Message); }
        }

        private void AcceptBuildingSnapshot(string json)
        {
            if (!builder || !builder.ApplyNetworkBuildings(json)) return;
            baseline = builder.NetworkBuildings();
            worldReady = baseline != null;
        }

        private void ReceiveDelta(ulong sender, FastBufferReader reader)
        {
            if (!IsWorldChangeSender(sender) || !builder || !worldReady) return;
            try
            {
                if (!TryReadWorldMessage(reader, out string json)) return;
                AcceptBuildingDelta(json, PublishWorld);
            }
            catch (System.Exception e) { Debug.LogWarning("LAN: ошибка изменений построек " + e.Message); }
        }

        internal bool RequestDoorDemolition(string key)
        {
            if (RequestedMode != 2 || !InitialSyncReady || !net || net.IsServer ||
                string.IsNullOrEmpty(key) || key.Length > 128 || pendingDoorDestroySequence != 0)
                return false;
            nextDoorDestroySequence++;
            if (nextDoorDestroySequence == 0) nextDoorDestroySequence++;
            pendingDoorDestroySequence = nextDoorDestroySequence;
            pendingDoorDestroyKey = key;
            nextDoorDestroyRetry = 0;
            TickDoorDemolition();
            return true;
        }

        private void TickDoorDemolition()
        {
            if (pendingDoorDestroySequence == 0 || !registered || !net || net.IsServer ||
                !net.IsConnectedClient || Time.unscaledTime < nextDoorDestroyRetry) return;
            nextDoorDestroyRetry = Time.unscaledTime + 1f;
            using var writer = new FastBufferWriter(320, Allocator.Temp);
            writer.WriteValueSafe(pendingDoorDestroySequence);
            writer.WriteValueSafe(pendingDoorDestroyKey);
            net.CustomMessagingManager.SendNamedMessage("sandbox.doorDestroy1", NetworkManager.ServerClientId,
                writer, NetworkDelivery.ReliableSequenced);
        }

        private void ReceiveDoorDemolition(ulong sender, FastBufferReader reader)
        {
            if (!IsWorldChangeSender(sender) || !builder || !worldReady ||
                !verifiedOwners.TryGetValue(sender, out var identity) ||
                !peerPositions.TryGetValue(sender, out var actorPosition) ||
                !SpendToken(doorDestroyBudgets, sender, Time.unscaledTimeAsDouble, 3, 1)) return;
            ulong sequence;
            string key;
            try
            {
                int remaining = reader.Length - reader.Position;
                if (remaining < sizeof(ulong) + sizeof(uint) || remaining > sizeof(ulong) + sizeof(uint) + 128 * sizeof(char)) return;
                reader.ReadValueSafe(out sequence);
                reader.ReadValueSafe(out key);
                if (reader.Position != reader.Length || sequence == 0 || string.IsNullOrEmpty(key) || key.Length > 128) return;
            }
            catch { return; }

            if (doorDestroySequences.TryGetValue(sender, out ulong previous))
            {
                if (sequence == previous && doorDestroyKeys.TryGetValue(sender, out var previousKey) && previousKey == key)
                {
                    SendDoorDemolitionResult(sender, sequence, builder.NetworkBuildings());
                    return;
                }
                if (sequence <= previous)
                {
                    SendDoorDemolitionResult(sender, sequence, builder.NetworkBuildings());
                    return;
                }
            }

            doorDestroySequences[sender] = sequence;
            doorDestroyKeys[sender] = key;
            bool demolished = builder.TryDemolishDoor(key, identity, actorPosition, out var snapshot);
            if (!demolished)
                snapshot = builder.NetworkBuildings();
            else demolishedDoorKeys.Add(key);
            SendDoorDemolitionResult(sender, sequence, snapshot);
            if (snapshot != null && snapshot != baseline) PublishWorld(snapshot);
        }

        internal void RecordHostDoorPlacement(Vector3 position, int rotation)
        {
            if (RequestedMode == 1)
                demolishedDoorKeys.Remove(BuildingKey(3, rotation, position));
        }

        internal void RecordHostDoorDemolition(Vector3 position, int rotation)
        {
            if (RequestedMode == 1)
                demolishedDoorKeys.Add(BuildingKey(3, rotation, position));
        }

        private void SendDoorDemolitionResult(ulong target, ulong sequence, string snapshot)
        {
            if (!FitsWorldMessage(snapshot)) return;
            using var writer = new FastBufferWriter(snapshot.Length * 2 + 32, Allocator.Temp);
            writer.WriteValueSafe(sequence);
            writer.WriteValueSafe(snapshot);
            net.CustomMessagingManager.SendNamedMessage("sandbox.doorDestroyResult1", target, writer,
                NetworkDelivery.ReliableFragmentedSequenced);
        }

        private void ReceiveDoorDemolitionResult(ulong sender, FastBufferReader reader)
        {
            if (net.IsServer || sender != NetworkManager.ServerClientId || pendingDoorDestroySequence == 0) return;
            try
            {
                if (reader.Length - reader.Position < sizeof(ulong) + sizeof(uint)) return;
                reader.ReadValueSafe(out ulong sequence);
                reader.ReadValueSafe(out string snapshot);
                if (reader.Position != reader.Length || sequence != pendingDoorDestroySequence ||
                    !builder || !HouseBuilder.IsValidBuildingSnapshot(snapshot) ||
                    !builder.ApplyNetworkBuildings(snapshot)) return;
                baseline = builder.NetworkBuildings();
                worldReady = baseline != null;
                pendingDoorDestroySequence = 0;
                pendingDoorDestroyKey = null;
                nextDoorDestroyRetry = 0;
            }
            catch (System.Exception e) { Debug.LogWarning("LAN: ошибка результата разрушения двери " + e.Message); }
        }

        private void AcceptBuildingDelta(string json, System.Action publish)
        {
            if (!FitsWorldMessage(json)) return;
            var delta = new WorldDelta { upserts = null, removals = null };
            JsonUtility.FromJsonOverwrite(json, delta);
            if (delta.upserts == null || delta.removals == null ||
                delta.Count == 0 || delta.Count > MaxBuildingChanges) return;
            if (!TryIndexBuildings(builder.NetworkBuildings(), out var state)) return;
            var changed = new HashSet<string>();
            foreach (var key in delta.removals)
            {
                if (string.IsNullOrEmpty(key) || !changed.Add(key)) return;
                // Door state belongs to the host profile. Until destruction has its
                // own authorized transaction, a guest snapshot must not erase it.
                if (!CanRemoveBuilding(state, key)) return;
                state.Remove(key);
            }
            foreach (var piece in delta.upserts)
            {
                if (piece == null || !float.IsFinite(piece.position.sqrMagnitude) ||
                    !float.IsFinite(piece.decayFraction)) return;
                string key = Key(piece);
                if (!changed.Add(key)) return;
                if (piece.kind == 3 && demolishedDoorKeys.Contains(key))
                {
                    // Rejected: caller must handle resynchronization.
                    return;
                }
                if (state.TryGetValue(key, out var current))
                    PreserveHostDoorState(current, piece);
                state[key] = piece;
            }
            if (state.Count > HouseBuilder.MaxNetworkBuildings) return;
            var merged = new WorldState { pieces = new List<PieceState>(state.Values) };
            if (builder.ApplyNetworkBuildings(JsonUtility.ToJson(merged))) publish();
        }

        private static void PreserveHostDoorState(PieceState current, PieceState incoming)
        {
            // Door locks are profile-owned host state. A guest's building snapshot may
            // contain an older copy, so accept structural changes while retaining the
            // host's current lock and door position for the same door key.
            const int doorKind = 3;
            if (current == null || incoming == null || current.kind != doorKind || incoming.kind != doorKind) return;
            incoming.lockData = current.lockData == null ? null : new PlayerInventory.LockData
            {
                owner = current.lockData.owner,
                tier = current.lockData.tier,
                locked = current.lockData.locked
            };
            incoming.open = current.open;
        }

        private static bool CanRemoveBuilding(Dictionary<string, PieceState> state, string key)
        {
            return state != null && !string.IsNullOrEmpty(key) &&
                (!state.TryGetValue(key, out var existing) || existing == null || existing.kind != 3);
        }
        private void TickWorld()
        {
            if(Time.unscaledTime<nextWorld)return;
            nextWorld=Time.unscaledTime+.25f;
            if(!builder)builder=GetComponent<HouseBuilder>();
            if(!builder)return;
            string current=builder.NetworkBuildings();if(current==null)return;
            if (net.IsServer)
            {
                if (!worldReady || current != baseline) PublishWorld(current);
                return;
            }
            SendBuildingChanges(current);
        }
        private void SendBuildingChanges(string current)
        {
            if (!worldReady || baseline == null || current == baseline) return;
            if (!TryIndexBuildings(current, out var now, enforceSnapshotLimits: true) ||
                !TryIndexBuildings(baseline, out var old)) return;
            var delta = new WorldDelta();
            foreach (var pair in now)
            {
                if (old.TryGetValue(pair.Key, out var previous) &&
                    JsonUtility.ToJson(previous) == JsonUtility.ToJson(pair.Value)) continue;
                if (delta.Count >= MaxBuildingChanges) return;
                delta.upserts.Add(pair.Value);
            }
            foreach (var key in old.Keys)
            {
                if (now.ContainsKey(key)) continue;
                if (delta.Count >= MaxBuildingChanges) return;
                delta.removals.Add(key);
            }
            // Cache an equivalent ordering so the next tick can skip both indexes.
            if (delta.Count == 0)
            {
                baseline = current;
                return;
            }
            if (SendWorld("sandbox.delta", NetworkManager.ServerClientId, JsonUtility.ToJson(delta)))
                baseline = current;
        }
        private void ClientJoined(ulong id)
        {
            if (net.IsServer && id != net.LocalClientId && RequiresTicketAdmission &&
                !authenticatedPlayers.ContainsKey(id))
            {
                Debug.LogError("Island 39: отклонено подключение без привязанной учётной записи.");
                net.DisconnectClient(id);
                return;
            }
            if(!net.IsServer && id==net.LocalClientId)
            {
                RequestedAdmissionTicket = null;
                if (RequireSecureGameTransport && net.NetworkConfig != null)
                    net.NetworkConfig.ConnectionData = System.Array.Empty<byte>();
            }
            if (net.IsServer && id != net.LocalClientId && CanProcessHostMessages &&
                ReserveInitialSync(id, Time.unscaledTimeAsDouble))
                SendInitialState(id, AllInitialState);
            if (net.IsServer && id != net.LocalClientId) PublishTeamState();
        }
        private bool mapOpen;
        private Vector2 hudStatusScroll;
        internal bool GameplayMapOpen => net && RequestedMode != 0 && mapOpen && (!stationInventory || !stationInventory.IsOpen);
        internal bool HandleGameplayMapTouch(Vector2 point)
        {
            if (GameplayMapOpen && InitialSyncReady && stationInventory && stationInventory.TapMap(point)) return true;
            if (!net || RequestedMode == 0 || !InitialSyncReady || (stationInventory && stationInventory.IsOpen) ||
                !GameplayHudLayout.Current.MapHit(new Vector2(point.x, Screen.height - point.y)))
                return false;
            mapOpen = !mapOpen;
            return true;
        }

        private Texture2D mapTexture;
        private Terrain terrain;
        private readonly Vector3[] mapHomes = new Vector3[32];
        private const int MapCells = 10;
        private const float MapRevealRadius = 1.5f;
        private readonly bool[] mapVisible = new bool[MapCells * MapCells];
        private readonly List<int> pendingMapReveal = new List<int>(12);
        private PlayerInventory mapProfile;
        private float nextMapReveal;
        private int MapCell(Vector3 position)
        {
            if (!terrain) return -1;
            var local = position - terrain.transform.position;
            var size = terrain.terrainData.size;
            if (size.x <= 0f || size.z <= 0f || local.x < 0f || local.z < 0f || local.x >= size.x || local.z >= size.z) return -1;
            int x = Mathf.Clamp(Mathf.FloorToInt(local.x / size.x * MapCells), 0, MapCells - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt((1f - local.z / size.z) * MapCells), 0, MapCells - 1);
            return y * MapCells + x;
        }
        private void RevealMap()
        {
            if (Time.unscaledTime < nextMapReveal) return;
            nextMapReveal = Time.unscaledTime + 2f;
            if (!terrain) terrain = Terrain.activeTerrain;
            if (!terrain) return;
            var inventory = GetComponent<PlayerInventory>();
            if (!inventory || !inventory.ProfileReadyForMap) return;
            if (inventory != mapProfile)
            {
                mapProfile = inventory;
                var saved = inventory.CopyExploredMap();
                for (int i = 0; i < mapVisible.Length; i++) mapVisible[i] = saved != null && saved[i];
            }
            int center = MapCell(transform.position);
            if (center < 0) return;
            int cx = center % MapCells, cy = center / MapCells;
            for (int y = Mathf.Max(0, cy - 2); y <= Mathf.Min(MapCells - 1, cy + 2); y++)
            for (int x = Mathf.Max(0, cx - 2); x <= Mathf.Min(MapCells - 1, cx + 2); x++)
            {
                float dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy > MapRevealRadius * MapRevealRadius) continue;
                int index = y * MapCells + x;
                if (mapVisible[index]) continue;
                pendingMapReveal.Add(index);
            }
            if (pendingMapReveal.Count == 0) return;
            if (inventory.ExploreMapCells(pendingMapReveal))
                foreach (int index in pendingMapReveal) mapVisible[index] = true;
            pendingMapReveal.Clear();
        }
        private string Square(Vector3 p)
        {
            if(!terrain)return "—";
            var v=p-terrain.transform.position;var s=terrain.terrainData.size;
            return GameplayMapLayout.Square(Mathf.Clamp(Mathf.FloorToInt(v.x/s.x*10),0,9),
                Mathf.Clamp(Mathf.FloorToInt((1-v.z/s.z)*10),0,9));
        }

        // Single source of truth for how another player is labelled on the map
        // marker and in the network status panel; the R33 check asserts these.
        internal static string PeerMapLabel(ulong id, string square) => "Игрок " + id + " • " + square;
        internal static string PeerStatusLabel(ulong id, string square, float distance, string healthText) =>
            "Игрок " + id + ": " + square + " • " + Mathf.RoundToInt(distance) + " м • " + healthText + " ОЗ";

        // Team members (group markers, R37) are labelled distinctly from other
        // players and drawn with a dedicated colour, so a teammate is instantly
        // distinguishable on the map and in the status panel.
        internal static string TeamMapLabel(ulong id, string square) => "Соратник " + id + " • " + square;
        internal static string TeamStatusLabel(ulong id, string square, float distance, string healthText) =>
            "Соратник " + id + ": " + square + " • " + Mathf.RoundToInt(distance) + " м • " + healthText + " ОЗ";
        internal bool IsTeammate(ulong clientId) =>
            team != null && team.IsMember(clientId.ToString());

        // Session team sync (R37). The host owns the roster; guests receive a
        // snapshot and render teammates as group markers. Invitations are host-
        // side, so a guest only ever sends accept/decline/leave, never a forged
        // roster. The team tiers follow PlayerTeam.MaxMembers.
        internal static TeamMode DefaultTeamMode => TeamMode.Squad;
        private const int TeamCommandBurst = 8;
        private const double TeamCommandsPerSecond = 2;
        private const int TeamStateCapacityBytes = sizeof(int) + sizeof(ulong) + sizeof(int) + 16 * sizeof(ulong);

        private void EnsureSessionTeam()
        {
            if (net != null && net.IsServer && team == null)
                team = TeamRoster.Create(net.LocalClientId.ToString(), DefaultTeamMode);
        }

        private static ulong ClientId(string member) =>
            ulong.TryParse(member, out var id) ? id : 0UL;

        private static void WriteTeam(FastBufferWriter writer, TeamRoster roster)
        {
            writer.WriteValueSafe((int)roster.Mode);
            writer.WriteValueSafe(ClientId(roster.Leader));
            writer.WriteValueSafe(roster.Count);
            foreach (var member in roster.Members) writer.WriteValueSafe(ClientId(member));
        }

        private static bool TryReadTeamState(FastBufferReader reader, out TeamRoster roster)
        {
            roster = null;
            int remaining = reader.Length - reader.Position;
            if (remaining < sizeof(int) + sizeof(ulong) + sizeof(int)) return false;
            reader.ReadValueSafe(out int mode);
            reader.ReadValueSafe(out ulong leader);
            reader.ReadValueSafe(out int count);
            if (!PlayerTeam.IsValidMode((TeamMode)mode) || count < 1 || count > 16) return false;
            if (remaining != sizeof(int) + sizeof(ulong) + sizeof(int) + count * sizeof(ulong)) return false;
            var created = TeamRoster.Create(leader.ToString(), (TeamMode)mode);
            if (created == null) return false;
            for (int i = 1; i < count; i++)
            {
                reader.ReadValueSafe(out ulong member);
                if (!created.AddMember(member.ToString())) return false;
            }
            roster = created;
            return true;
        }

        private void PublishTeamState()
        {
            if (net == null || !net.IsServer || !net.IsListening) return;
            EnsureSessionTeam();
            if (team == null) return;
            using var writer = new FastBufferWriter(TeamStateCapacityBytes, Allocator.Temp);
            WriteTeam(writer, team);
            foreach (var id in net.ConnectedClientsIds)
                if (id != net.LocalClientId)
                    net.CustomMessagingManager.SendNamedMessage("sandbox.teamState1", id, writer, NetworkDelivery.ReliableSequenced);
        }

        private void ReceiveTeamState(ulong sender, FastBufferReader reader)
        {
            if (net.IsServer || !net.IsConnectedClient || sender != NetworkManager.ServerClientId) return;
            if (TryReadTeamState(reader, out var roster)) team = roster;
        }

        // Host API: invite a connected player into the session team. Only the
        // leader (the host) may invite, and the roster cap is enforced.
        internal bool RequestTeamInvite(ulong targetClientId)
        {
            if (net == null || !net.IsServer || !net.IsListening ||
                !net.ConnectedClients.ContainsKey(targetClientId)) return false;
            if (targetClientId == net.LocalClientId) return false;
            EnsureSessionTeam();
            if (team == null || !team.IsLeader(net.LocalClientId.ToString())) return false;
            var invite = PlayerTeam.CreateInvite(team, net.LocalClientId.ToString(),
                targetClientId.ToString(), Time.unscaledTimeAsDouble);
            if (invite == null) return false;
            teamInvites[targetClientId.ToString()] = invite;
            PublishTeamState();
            return true;
        }

        private void ReceiveTeamAccept(ulong sender, FastBufferReader reader)
        {
            if (!net.IsServer || !IsWorldChangeSender(sender) ||
                !SpendToken(teamBudgets, sender, Time.unscaledTimeAsDouble, TeamCommandBurst, TeamCommandsPerSecond) ||
                reader.Length - reader.Position != sizeof(byte)) return;
            reader.ReadValueSafe(out byte _);
            EnsureSessionTeam();
            if (team == null) return;
            if (!teamInvites.TryGetValue(sender.ToString(), out var invite)) return;
            if (!PlayerTeam.Accept(team, invite, sender.ToString(), Time.unscaledTimeAsDouble)) return;
            teamInvites.Remove(sender.ToString());
            PublishTeamState();
        }

        private void ReceiveTeamDecline(ulong sender, FastBufferReader reader)
        {
            if (!net.IsServer || !IsWorldChangeSender(sender) ||
                !SpendToken(teamBudgets, sender, Time.unscaledTimeAsDouble, TeamCommandBurst, TeamCommandsPerSecond) ||
                reader.Length - reader.Position != sizeof(byte)) return;
            reader.ReadValueSafe(out byte _);
            teamInvites.Remove(sender.ToString());
        }

        private void ReceiveTeamLeave(ulong sender, FastBufferReader reader)
        {
            if (!net.IsServer || !IsWorldChangeSender(sender) ||
                !SpendToken(teamBudgets, sender, Time.unscaledTimeAsDouble, TeamCommandBurst, TeamCommandsPerSecond) ||
                reader.Length - reader.Position != sizeof(byte)) return;
            reader.ReadValueSafe(out byte _);
            EnsureSessionTeam();
            if (team == null) return;
            if (!team.IsMember(sender.ToString())) return;
            PlayerTeam.Leave(team, sender.ToString());
            PublishTeamState();
        }

        // Guest API: send a local decision to the host, which re-validates it.
        private void SendTeamCommand(string message)
        {
            if (net == null || !net.IsConnectedClient || net.IsServer) return;
            using var writer = new FastBufferWriter(sizeof(byte), Allocator.Temp);
            writer.WriteValueSafe((byte)0);
            net.CustomMessagingManager.SendNamedMessage(message, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
        }

        internal void AcceptTeamInvite() => SendTeamCommand("sandbox.teamAccept1");
        internal void DeclineTeamInvite() => SendTeamCommand("sandbox.teamDecline1");
        internal void LeaveTeam() => SendTeamCommand("sandbox.teamLeave1");

        private void BuildMap()
        {
            terrain=Terrain.activeTerrain;if(!terrain)return;
            mapTexture=ReliefMap.Bake(terrain);
        }
        private void Marker(Rect rect,Vector3 p,string label,Color color)
        {
            var v=p-terrain.transform.position;var s=terrain.terrainData.size;
            float x=rect.x+Mathf.Clamp01(v.x/s.x)*rect.width,y=rect.y+(1-Mathf.Clamp01(v.z/s.z))*rect.height;
            GameplayHud.MapMarker(rect, new Vector2(x, y), label, color);
        }
        private void DrawMap()
        {
            if (!Dedicated) RevealMap();
            if(!mapTexture)BuildMap();if(!mapTexture)return;
            if (stationInventory) stationInventory.HandleMapMouse();
            if (Event.current.type != EventType.Repaint) return;
            var layout = new GameplayMapLayout(IslandSafeArea.GuiArea);
            Rect rect = layout.Map;
            GameplayHud.DrawMapBase(layout, mapTexture, mapVisible);
            GameplayHud.Label(layout.Legend, "Вы • " + Square(transform.position) + "   Дом   Игроки",
                layout.Legend.height * .65f, IslandTheme.TextColor);
            Marker(rect,transform.position,"Вы • "+Square(transform.position),Color.yellow);
            if (stationInventory && stationInventory.TryGetDeathPosition(out var death))
                Marker(rect, death, "Последняя смерть • "+Square(death), new Color(.9f,.2f,.18f));
            if (stationInventory)
            {
                int count = stationInventory.CopyOwnedHomePositions(mapHomes);
                for (int i = 0; i < count; i++)
                    Marker(rect, mapHomes[i], "Мой дом • "+Square(mapHomes[i]), new Color(.3f,.85f,.9f));
            }
            if (stationInventory) stationInventory.DrawPersonalMapPin(rect, terrain);
            var controller = GetComponent<PlayerController>();
            if (controller && controller.HasBag && MapCell(controller.BagPosition) >= 0)
                Marker(rect, controller.BagPosition, "Спальник • " + Square(controller.BagPosition), new Color(.95f,.65f,.25f));
            foreach(var p in peers)
                if(p.Value)
                {
                    bool teammate = IsTeammate(p.Key);
                    Marker(rect, p.Value.transform.position,
                        teammate ? TeamMapLabel(p.Key, Square(p.Value.transform.position))
                                 : PeerMapLabel(p.Key, Square(p.Value.transform.position)),
                        teammate ? IslandTheme.Team : Color.green);
                }
            IslandLocations.DrawDiscoveredMarkers(rect, terrain);
        }
        private string hostLoadFailure;
        private bool CanProcessHostMessages => HostLoadFailure == null;
        private string HostLoadFailure => WorldLoadFailure ??
            (!stationInventory || !stationInventory.HostProfileReady ? "профиль и станции" : null);
        private string WorldLoadFailure =>
            drops && drops.ProfileRejected ? "профиль и станции" :
            !drops || !drops.Ready ? "предметы" :
            !builder || !builder.Ready ? "постройки" :
            !resources || !resources.Ready ? "ресурсы" : null;

        internal static Rect StartupFailurePanel(Rect safeArea)
        {
            float width = Mathf.Min(safeArea.width * .90f, safeArea.height * 1.65f);
            float height = safeArea.height * .82f;
            return new Rect(safeArea.center - new Vector2(width, height) * .5f, new Vector2(width, height));
        }

        internal static void LayoutStartupFailureActions(Rect panel, Rect safeArea,
            out Rect retry, out Rect menu)
        {
            float pad = panel.height * .04f;
            float width = (panel.width - 3f * pad) * .5f;
            float height = panel.height * .25f;
            retry = MobileControls.FitRectToArea(
                new Rect(panel.x + pad, panel.yMax - pad - height, width, height), safeArea);
            menu = MobileControls.FitRectToArea(
                new Rect(retry.xMax + pad, retry.y, width, height), safeArea);
        }

        internal static Rect StartupFailureHeader(Rect panel)
        {
            float pad = panel.height * .04f;
            return new Rect(panel.x + pad, panel.y + pad, panel.width - pad * 2f, panel.height * .20f);
        }

        internal static Rect StartupFailureNotice(Rect panel)
        {
            Rect header = StartupFailureHeader(panel);
            float pad = panel.height * .04f;
            return Rect.MinMaxRect(header.x, header.yMax + pad, header.xMax, panel.yMax - panel.height * .25f - 2f * pad);
        }

        internal static void LayoutGameplayHud(Rect safeArea, out Rect mapButton, out Rect statusPanel)
        {
            var layout = new GameplayHudLayout(safeArea);
            mapButton = layout.Tab(HudTab.Map);
            statusPanel = layout.Network;
        }

        private static Rect GameplayMapPanelRect(Rect safeArea) => new GameplayMapLayout(safeArea).Frame;

        internal static bool IsGameplayHudTouch(Vector2 touchPoint, Rect screenSafeArea,
            float screenHeight, bool mapOpen)
        {
            if (screenHeight <= 0f || screenSafeArea.width <= 0f || screenSafeArea.height <= 0f)
                return false;
            Rect guiSafeArea = MobileControls.ToGuiSafeArea(screenSafeArea, screenHeight);
            Vector2 guiPoint = new Vector2(touchPoint.x, screenHeight - touchPoint.y);
            LayoutGameplayHud(guiSafeArea, out Rect mapButton, out Rect statusPanel);
            if (new GameplayHudLayout(guiSafeArea).MapHit(guiPoint) || (!mapOpen && statusPanel.Contains(guiPoint))) return true;
            return mapOpen && GameplayMapPanelRect(guiSafeArea).Contains(guiPoint);
        }

        internal bool BlocksMobileHudTouch(Vector2 touchPoint) =>
            net && RequestedMode != 0 && IsGameplayHudTouch(touchPoint,
                IslandSafeArea.ScreenArea, Screen.height, mapOpen);

        internal static string FormatConnectionStatus(int mode, bool connected, bool listening)
        {
            if (mode == 1)
                return connected ? "Песочница: подключено" : listening
                    ? "Песочница: сервер работает" : "Песочница: нет соединения";
            if (mode == 2)
                return connected ? "Остров: подключено" : listening
                    ? "Остров: подключение" : "Остров: повторное подключение";
            return "Сетевая игра: нет соединения";
        }

#if UNITY_EDITOR
        internal static void CheckConnectionStatusLabels()
        {
            if (FormatConnectionStatus(1, true, true) != "Песочница: подключено" ||
                FormatConnectionStatus(1, false, true) != "Песочница: сервер работает" ||
                FormatConnectionStatus(1, false, false) != "Песочница: нет соединения" ||
                FormatConnectionStatus(2, true, false) != "Остров: подключено" ||
                FormatConnectionStatus(2, false, true) != "Остров: подключение" ||
                FormatConnectionStatus(2, false, false) != "Остров: повторное подключение" ||
                FormatConnectionStatus(0, false, false) != "Сетевая игра: нет соединения")
                throw new System.InvalidOperationException("Проверка русских состояний сети и разделения Island 39/LAN");
        }

        internal static void CheckReconnectScheduling()
        {
            // A dropped connection must retry on a bounded interval that fits
            // inside the client startup window, and a fresh disconnect starts a
            // full admission window while an in-progress attempt keeps its
            // original deadline (so a restarting server cannot silently extend
            // the admission window on every dropped packet).
            if (ReconnectRetryDelaySeconds <= 0f || ReconnectRetryDelaySeconds >= ClientStartupTimeout)
                throw new System.InvalidOperationException("Интервал повторного подключения LAN должен быть короче срока запуска клиента");
            if (NextReconnectAttempt(0f) != ReconnectRetryDelaySeconds ||
                NextReconnectAttempt(12.5f) != 12.5f + ReconnectRetryDelaySeconds ||
                !(NextReconnectAttempt(10f) > 10f))
                throw new System.InvalidOperationException("Ошибка планирования повторного подключения LAN");
            if (EnsureClientStartupDeadline(10f, 0f) != ClientStartupDeadline(10f) ||
                EnsureClientStartupDeadline(10f, 60f) != 60f ||
                EnsureClientStartupDeadline(20f, 0f) != ClientStartupDeadline(20f))
                throw new System.InvalidOperationException("Обрыв сети LAN должен запускать новый срок допуска, но не продлевать активную попытку");
        }

        // Poor internet means repeated drops (a flapping link), not a single
        // outage: the client reconnects on a bounded interval and every reconnect
        // must reset the whole session so a stale transaction, endpoint owner,
        // box identity, team or world snapshot can never leak into the next
        // session or be replayed. This is the deterministic core that runs
        // without a live transport; the actual flapping link still needs Play
        // Mode on the Mac and devices.
        internal static void CheckPoorInternetReconnect()
        {
            var root = new GameObject("Проверка переподключения при плохом интернете");
            var network = root.AddComponent<SandboxNetwork>();
            try
            {
                // Seed the transient state a flapping client would have built.
                network.boxOwners[7] = 9;
                network.furnaceOwners[7] = 9;
                network.depositOwners[7] = 9;
                network.fuelOwners[7] = 9;
                network.claimOwners[7] = 9;
                network.claimPutOwners[7] = 9;
                network.pickupOwners[7] = 9;
                network.placementJournals[7] = 3;
                network.claimLockJournals[7] = 2;
                network.lockJournals[7] = 4;
                network.poseBudgets[7] = new MessageBudget { updatedAt = 1d, available = 0d };
                network.meleeBudgets[7] = new MessageBudget { updatedAt = 1d, available = 0d };
                network.pickupBudgets[7] = new MessageBudget { updatedAt = 1d, available = 0d };
                network.stationCommandBudgets[7] = new MessageBudget { updatedAt = 1d, available = 0d };
                network.teamBudgets[7] = new MessageBudget { updatedAt = 1d, available = 0d };
                network.pendingPoses[7] = default;
                network.initialSyncDeadlines[7] = 123d;
                network.departedPeers.Add(7);
                network.respawnGranted = true;
                network.nextRespawnRequest = 5f;
                network.boxDeadline = 9f;
                network.pickupDeadline = 9f;
                network.nextInitialSync = 9f;
                network.worldReady = true;
                network.baseline = "{}";
                network.resourceBaseline = "{}";
                network.dropBaseline = "{}";
                network.stationBaseline = "{}";
                network.team = TeamRoster.Create("0", DefaultTeamMode);
                network.teamInvites["7"] = new TeamInvite("0", "7", DefaultTeamMode, 999d);

                network.ResetClientSync();

                bool cleared = network.boxOwners.Count == 0 && network.furnaceOwners.Count == 0 &&
                    network.depositOwners.Count == 0 && network.fuelOwners.Count == 0 &&
                    network.claimOwners.Count == 0 && network.claimPutOwners.Count == 0 &&
                    network.pickupOwners.Count == 0 && network.placementJournals.Count == 0 &&
                    network.claimLockJournals.Count == 0 && network.lockJournals.Count == 0 &&
                    network.poseBudgets.Count == 0 && network.meleeBudgets.Count == 0 &&
                    network.pickupBudgets.Count == 0 && network.stationCommandBudgets.Count == 0 &&
                    network.teamBudgets.Count == 0 && network.pendingPoses.Count == 0 &&
                    network.initialSyncDeadlines.Count == 0 && network.departedPeers.Count == 0 &&
                    !network.respawnGranted && network.nextRespawnRequest == 0f &&
                    network.boxDeadline == 0f && network.pickupDeadline == 0f &&
                    network.nextInitialSync == 0f && !network.worldReady &&
                    network.baseline == null && network.resourceBaseline == null &&
                    network.dropBaseline == null && network.stationBaseline == null &&
                    network.team == null && network.teamInvites.Count == 0;
                if (!cleared)
                    throw new System.InvalidOperationException("Переподключение при плохом интернете сохранило состояние прошлой сессии");

                // The reconnect re-requests the full world snapshot; no stale
                // component from the previous session is trusted.
                if (network.MissingInitialState() != AllInitialState)
                    throw new System.InvalidOperationException("Переподключение LAN не запросило полный снимок мира");

                // Repeated drops are safe: the reset is idempotent.
                network.ResetClientSync();
                if (network.MissingInitialState() != AllInitialState)
                    throw new System.InvalidOperationException("Повторный сброс при переподключении LAN не идемпотентен");
            }
            finally { DestroyImmediate(root); }
        }

        internal static void CheckStartupFailureActionsLayout()
        {
            foreach (var safeArea in new[]
            {
                new Rect(0f, 0f, 320f, 568f),
                new Rect(48f, 24f, 320f, 568f),
                new Rect(0f, 0f, 568f, 320f),
                new Rect(40f, 12f, 844f, 366f),
                new Rect(0f, 0f, 480f, 240f),
                new Rect(80f, 40f, 2300f, 1060f)
            })
            {
                var panel = StartupFailurePanel(safeArea);
                LayoutStartupFailureActions(panel, safeArea, out var retry, out var menu);
                Rect header = StartupFailureHeader(panel), notice = StartupFailureNotice(panel);
                Rect[] parts = { header, notice, retry, menu };
                for (int i = 0; i < parts.Length; i++)
                {
                    if (parts[i].width <= 0f || parts[i].height <= 0f ||
                        parts[i].xMin < panel.xMin || parts[i].yMin < panel.yMin ||
                        parts[i].xMax > panel.xMax || parts[i].yMax > panel.yMax)
                        throw new System.InvalidOperationException("Диалог ошибки запуска выходит за границы панели");
                    for (int j = 0; j < i; j++)
                        if (parts[i].Overlaps(parts[j]))
                            throw new System.InvalidOperationException("Перекрытие элементов диалога ошибки запуска");
                }
            }
        }

        internal static void CheckGameplayHudLayout()
        {
            foreach (var safeArea in new[]
            {
                new Rect(0f, 0f, 320f, 568f),
                new Rect(48f, 24f, 320f, 568f),
                new Rect(0f, 0f, 390f, 844f),
                new Rect(40f, 12f, 844f, 366f),
                new Rect(0f, 0f, 568f, 320f),
                new Rect(0f, 0f, 240f, 320f)
            })
            {
                LayoutGameplayHud(safeArea, out var mapButton, out var statusPanel);
                if (mapButton.Overlaps(statusPanel) || mapButton.xMin < safeArea.xMin ||
                    mapButton.yMin < safeArea.yMin || mapButton.xMax > safeArea.xMax ||
                    mapButton.yMax > safeArea.yMax || statusPanel.xMin < safeArea.xMin ||
                    statusPanel.yMin < safeArea.yMin || statusPanel.xMax > safeArea.xMax ||
                    statusPanel.yMax > safeArea.yMax || mapButton.width <= 0f ||
                    mapButton.height <= 0f || statusPanel.width <= 0f || statusPanel.height <= 0f)
                    throw new System.InvalidOperationException("Карта и сетевой статус перекрываются или выходят за Safe Area");

                float screenHeight = safeArea.yMax + safeArea.yMin;
                Rect guiSafeArea = MobileControls.ToGuiSafeArea(safeArea, screenHeight);
                Vector2 mapTouch = new Vector2(mapButton.center.x, screenHeight - mapButton.center.y);
                Vector2 statusTouch = new Vector2(statusPanel.center.x, screenHeight - statusPanel.center.y);
                Vector2 clearTouch = new Vector2(guiSafeArea.center.x,
                    screenHeight - guiSafeArea.center.y);
                if (!IsGameplayHudTouch(mapTouch, safeArea, screenHeight, false) ||
                    !IsGameplayHudTouch(statusTouch, safeArea, screenHeight, false) ||
                    IsGameplayHudTouch(clearTouch, safeArea, screenHeight, false))
                    throw new System.InvalidOperationException("Касания сетевого HUD не отделены от мобильного управления");

                Rect mapPanel = GameplayMapPanelRect(guiSafeArea);
                Vector2 mapPanelTouch = new Vector2(mapPanel.center.x, screenHeight - mapPanel.center.y);
                if (!IsGameplayHudTouch(mapPanelTouch, safeArea, screenHeight, true))
                    throw new System.InvalidOperationException("Касания открытой карты передаются управлению камерой");
            }
        }
#endif

        internal static string ReadHostFile(string path)
        {
            try { return System.IO.File.ReadAllText(path); }
            catch (System.IO.FileNotFoundException)
            {
                if (System.IO.File.Exists(path + ".bak") || System.IO.File.Exists(path + ".tmp"))
                    throw new System.IO.InvalidDataException("Отсутствует основной файл мира");
                return null;
            }
        }

        private System.Collections.IEnumerator Start()
        {
            stationInventory = GetComponent<PlayerInventory>();
            if (Dedicated && (!ServerPrepared || gameObject.scene.name != "Island 39"))
            {
                Debug.LogError("Для запуска сервера требуется подготовленный мир и проверка билетов.");
                Application.Quit(78);
                yield break;
            }
            if (RequestedMode == 2 && RequireSecureGameTransport)
            {
                if (!LocalSession.Active || !string.Equals(RequestedAddress,
                    NetworkTransportSecurity.ServerCommonName, System.StringComparison.OrdinalIgnoreCase))
                {
                    FailSessionStartup(false, "Сначала войдите в игру и выберите сервер.");
                    yield break;
                }
                // Resolve once before constructing the transport. Keep the DNS identity
                // for DTLS verification and the pickup journal, also across retries.
                var lookup = System.Net.Dns.GetHostAddressesAsync(RequestedAddress);
                float until = Time.realtimeSinceStartup + 8f;
                while (!lookup.IsCompleted && Time.realtimeSinceStartup < until) yield return null;
                if (lookup.Status == System.Threading.Tasks.TaskStatus.RanToCompletion)
                    foreach (var ip in lookup.Result)
                        if (IsPrivateLanAddress(ip.ToString()))
                        { resolvedGameAddress = ip.ToString(); break; }
                if (string.IsNullOrEmpty(resolvedGameAddress))
                {
                    FailSessionStartup(false, "Не удалось найти IPv4-адрес сервера. Проверьте сеть.");
                    yield break;
                }
            }
            yield return StartSession(RequestedMode, OpenSession);
            if (Dedicated && (!registered || !net || !net.IsListening))
            {
                Debug.LogError("Сервер не запущен. " + (hostLoadFailure ?? HostLoadFailure));
                Application.Quit(78);
            }
        }

        private System.Collections.IEnumerator StartSession(int mode, System.Action<bool> open)
        {
            if (mode == 0) yield break;
            if (mode == 1)
            {
                float startupStartedAt = Time.unscaledTime;
                // Let local loaders enter Start before checking their state.
                yield return null;
                if (!isActiveAndEnabled || RequestedMode != mode) yield break;
                drops = GetComponent<DropPersistence>();
                builder = GetComponent<HouseBuilder>();
                resources = GetComponent<ResourcePersistence>();
                // The authenticated profile may still be waiting for its initial GET.
                while ((stationInventory && stationInventory.HostProfileLoading) ||
                       (drops && drops.isActiveAndEnabled && drops.WaitingForProfile) ||
                       (builder && builder.isActiveAndEnabled && builder.Startup.Waiting) ||
                       (resources && resources.isActiveAndEnabled && resources.Startup.Waiting))
                {
                    if (IsHostStartupExpired(Time.unscaledTime, startupStartedAt))
                    {
                        hostLoadFailure = "истекло время ожидания загрузки профиля и снимков мира";
                        yield break;
                    }
                    yield return null;
                    if (!isActiveAndEnabled || RequestedMode != mode) yield break;
                }
                hostLoadFailure = HostLoadFailure;
                if (hostLoadFailure != null) yield break;
            }
            open(mode == 1);
        }

#if UNITY_EDITOR
        private void CheckPickupMessages()
        {
            void Check(PickupMessage message, int amount, bool valid, ulong owner = 7, ulong sequence = 1,
                int kind = 0, int durability = 0, int extra = 0)
            {
                using var writer = new FastBufferWriter(48, Allocator.Temp);
                writer.WriteValueSafe((byte)1);
                writer.WriteValueSafe(owner);
                writer.WriteValueSafe(sequence);
                if (message != PickupMessage.Settlement)
                {
                    writer.WriteValueSafe(1UL);
                    writer.WriteValueSafe(2UL);
                    writer.WriteValueSafe(kind);
                }
                writer.WriteValueSafe(amount);
                if (message == PickupMessage.Grant) writer.WriteValueSafe(durability);
                if (extra > 0) writer.WriteValueSafe((byte)0);
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                reader.Seek(extra < 0 ? 2 : 1);
                if (TryReadPickup(reader, message, out var packet) != valid ||
                    (valid && (reader.Position != reader.Length || packet.owner != owner ||
                    packet.sequence != sequence || packet.amount != amount || packet.durability != durability ||
                    (message != PickupMessage.Settlement && ((int)packet.kind != kind ||
                    packet.id != "00000000000000010000000000000002")))))
                    throw new System.InvalidOperationException("Ошибка разбора сообщения подбора LAN");
            }

            foreach (PickupMessage message in System.Enum.GetValues(typeof(PickupMessage)))
            {
                Check(message, 1, false, extra: -1);
                Check(message, 1, false, extra: 1);
                Check(message, 1, false, owner: 0);
                Check(message, 1, false, sequence: 0);
                Check(message, 1, false, sequence: ulong.MaxValue);
                Check(message, -1, false);
                Check(message, 0, message != PickupMessage.Request);
                Check(message, 1000, true);
                Check(message, 1001, false);
                if (message != PickupMessage.Settlement) Check(message, 1, false, kind: -1);
            }
            Check(PickupMessage.Grant, 0, false, durability: 1);
            Check(PickupMessage.Grant, 1, true, kind: (int)ResourceKind.Stone, durability: 37);

            var request = new PickupTransaction(7);
            if (!request.Begin(1, "00000000000000010000000000000002", ResourceKind.Wood, 1))
                throw new System.InvalidOperationException("Ошибка подготовки подбора LAN");
            using var buffer = new FastBufferWriter(40, Allocator.Temp);
            WritePickup(buffer, request, request.Capacity);
            void Accept(ulong sender, double now, bool expected)
            {
                using var reader = new FastBufferReader(buffer, Allocator.Temp);
                if (TryAcceptPickup(sender, reader, PickupMessage.Request, now, out _) != expected)
                    throw new System.InvalidOperationException("Ошибка ограничения подбора LAN");
            }
            for (int i = 0; i < PickupBurst; i++) Accept(1, 0, true);
            Accept(1, 0.124, false);
            Accept(2, 0, true);
            Accept(1, 0.125, true);
            pickupOwners[1] = 8;
            Accept(1, 3, false);
            RemovePeer(1);
            if (pickupBudgets.ContainsKey(1) || !pickupBudgets.ContainsKey(2))
                throw new System.InvalidOperationException("Ошибка очистки лимита подбора LAN");
            Accept(1, 3, true);
            ResetClientSync();
            if (pickupBudgets.Count != 0 || pickupOwners.Count != 0)
                throw new System.InvalidOperationException("Ошибка сброса подбора LAN");
        }

        private static void CheckWorldMessages()
        {
            void Check(string value, bool valid, uint? length = null, bool trailing = false)
            {
                using var writer = new FastBufferWriter(value.Length * sizeof(char) + 16, Allocator.Temp);
                writer.WriteValueSafe((byte)1);
                writer.WriteValueSafe(value);
                if (trailing) writer.WriteValueSafe((byte)0);
                if (length.HasValue)
                {
                    writer.Seek(1);
                    writer.WriteValueSafe(length.Value);
                }
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                reader.Seek(1);
                if (TryReadWorldMessage(reader, out string actual) != valid ||
                    actual != (valid ? value : null) || (valid && reader.Position != reader.Length))
                    throw new System.InvalidOperationException("Ошибка проверки длины сообщения мира LAN");
            }

            using var shortWriter = new FastBufferWriter(4, Allocator.Temp);
            shortWriter.WriteValueSafe(0u);
            using var shortReader = new FastBufferReader(shortWriter, Allocator.Temp);
            for (int offset = 1; offset <= 4; offset++)
            {
                shortReader.Seek(offset);
                if (TryReadWorldMessage(shortReader, out _))
                    throw new System.InvalidOperationException("Принят неполный заголовок мира LAN");
            }
            Check("", false);
            Check("{}", false, 0);
            Check("{}", false, 1);
            Check("{}", false, 3);
            Check("{}", false, uint.MaxValue);
            Check("{}", false, trailing: true);
            Check(new string('a', MaxWorldBytes + 1), false);
            Check(new string('я', MaxWorldBytes / 2 + 1), false);
            Check(new string('я', MaxWorldBytes / 2), true);
            Check(new string('a', MaxWorldBytes), true);
            Check("{}", true);
        }

        private void CheckInitialSyncRequests()
        {
            void Check(ulong sender, double now, byte mask, byte expected, int length = 1)
            {
                using var writer = new FastBufferWriter(2, Allocator.Temp);
                writer.WriteValueSafe(mask);
                if (length == 2) writer.WriteValueSafe((byte)0);
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                if (length == 0) reader.Seek(1);
                bool accepted = TryAcceptInitialSync(sender, reader, now, out byte missing);
                if (accepted != (expected != 0) || missing != expected)
                    throw new System.InvalidOperationException($"Ошибка запроса синхронизации LAN, маска {mask}, длина {length}");
            }

            Check(1, 0, 15, 0, 0);
            Check(1, 0, 15, 0, 2);
            for (int mask = 0; mask <= byte.MaxValue; mask++)
            {
                byte expected = mask >= 1 && mask <= 15 ? (byte)mask : (byte)0;
                Check(1, 0, (byte)mask, expected);
                if (initialSyncDeadlines.Count != (expected == 0 ? 0 : 1))
                    throw new System.InvalidOperationException("Ошибка учёта запросов синхронизации LAN");
                RemovePeer(1);
            }

            ReserveInitialSync(1, 0);
            Check(1, 0, 15, 0);
            Check(2, 0, 2, 2);
            Check(2, .5, 15, 0);
            Check(1, .999, 4, 0);
            Check(1, 1, 4, 4);
            Check(1, 3, 8, 8);
            RemovePeer(1);
            Check(1, 3, 1, 1);
            Check(1, 3, 15, 0);
            ResetClientSync();
            Check(1, 3, 15, 15);
            ResetClientSync();
        }

        private void CheckPoseMessages()
        {
            void Check(Vector3 position, Quaternion rotation, float health, bool expected,
                int sizeChange = 0)
            {
                using var writer = new FastBufferWriter(PoseBytes + 1, Allocator.Temp);
                var sample = new PoseSample { position = position, rotation = rotation, health = health, equipment = (int)ResourceKind.StoneAxe,
                    gearHead = -1, gearBody = -1, gearLegs = -1, gearFeet = -1, gearBackpack = -1 };
                sample.Write(writer, 73);
                if (writer.Length != PoseBytes)
                    throw new System.InvalidOperationException("Изменился формат позы LAN");
                if (sizeChange > 0) writer.WriteValueSafe((byte)0);
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                if (sizeChange < 0) reader.Seek(1);
                bool accepted = TryReadPose(reader, out var id, out var decoded);
                if (accepted != expected || (accepted && (id != 73 || decoded.position != position ||
                    decoded.health != Mathf.Clamp(health, 0, 100) || decoded.equipment != (int)ResourceKind.StoneAxe ||
                    Mathf.Abs(Quaternion.Dot(decoded.rotation, rotation.normalized) - 1f) > .00001f)))
                    throw new System.InvalidOperationException("Ошибка проверки позы LAN");
            }

            var point = new Vector3(8000, 12, -8000);
            Check(point, Quaternion.Euler(0, 85, 0), 42, true);
            Check(point, new Quaternion(0, 0, 0, .999f), 101, true);
            Check(point, Quaternion.identity, -1, true);
            Check(point, Quaternion.identity, 42, false, -1);
            Check(point, Quaternion.identity, 42, false, 1);
            Check(point, default, 42, false);
            Check(point, new Quaternion(2, 0, 0, 0), 42, false);
            Check(Vector3.right * 20001, Quaternion.identity, 42, false);
            foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
            {
                Check(new Vector3(0, invalid, 0), Quaternion.identity, 42, false);
                Check(point, new Quaternion(0, invalid, 0, 1), 42, false);
                Check(point, Quaternion.identity, invalid, false);
            }

            bool Submit(ulong sender, float health, bool host = true, double now = 0, ulong subject = 73)
            {
                using var writer = new FastBufferWriter(PoseBytes, Allocator.Temp);
                var sample = new PoseSample { position = point, rotation = Quaternion.identity, health = health, equipment = -1,
                    gearHead = -1, gearBody = -1, gearLegs = -1, gearFeet = -1, gearBackpack = -1 };
                sample.Write(writer, subject);
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                return AcceptPose(reader, host, sender, host ? 0UL : 9UL, now, out _, out _);
            }

            if (!Submit(1, 50) || !Submit(2, 60) || !Submit(1, 40) || Submit(1, float.NaN) ||
                Submit(0, 20) || !Submit(0, 30, false) || pendingPoses.Count != 2 ||
                pendingPoses[1].health != 40 || pendingPoses[2].health != 60)
                throw new System.InvalidOperationException("Нарушена очередь поз LAN");
            // Sender 1 has already spent three tokens, including the invalid sample.
            for (int i = 3; i < PoseBurst; i++)
                if (!Submit(1, 40)) throw new System.InvalidOperationException("Ранний отказ позы LAN");
            if (Submit(1, 10) || Submit(1, 11, now: .04) || pendingPoses[1].health != 40 ||
                !Submit(2, 55) || !Submit(1, 35, now: .06) || Submit(1, 25, now: .06) ||
                pendingPoses[1].health != 35 || poseBudgets.Count != 2)
                throw new System.InvalidOperationException("Нарушен лимит входящих поз LAN");
            for (int i = 0; i < PoseBurst; i++)
                if (!Submit(1, 30, now: 60) || !Submit(0, 30, false))
                    throw new System.InvalidOperationException("Не восстановлен приём поз LAN");
            if (Submit(1, 20, now: 60))
                throw new System.InvalidOperationException("Накоплен лишний запас поз LAN");
            peerPositions[1] = point;
            if (!HasPeerNear(point + Vector3.right * 14.99f, 15) ||
                HasPeerNear(point + Vector3.right * 15, 15))
                throw new System.InvalidOperationException("Позиция LAN-участника неверно учитывается при возрождении ресурса");
            RemovePeer(1);
            if (pendingPoses.Count != 1 || !pendingPoses.ContainsKey(2) || poseBudgets.ContainsKey(1))
                throw new System.InvalidOperationException("Осталась поза отключённого игрока");
            if (!Submit(1, 50, now: 60))
                throw new System.InvalidOperationException("Заблокирована поза после переподключения");
            ResetClientSync();
            if (pendingPoses.Count != 0 || poseBudgets.Count != 0)
                throw new System.InvalidOperationException("Не сброшена очередь поз LAN");

            void Leave(ulong id, int length = sizeof(ulong))
            {
                using var writer = new FastBufferWriter(sizeof(ulong) + 1, Allocator.Temp);
                if (length < sizeof(ulong)) writer.WriteValueSafe((int)id);
                else writer.WriteValueSafe(id);
                if (length > sizeof(ulong)) writer.WriteValueSafe((byte)0);
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                AcceptLeave(reader, 9);
            }

            Leave(73, sizeof(int));
            Leave(73, sizeof(ulong) + 1);
            Leave(9);
            Leave(NetworkManager.ServerClientId);
            if (departedPeers.Count != 0 || !Submit(0, 30, false))
                throw new System.InvalidOperationException("Ошибочное удаление игрока LAN");
            peerPositions[73] = point;
            peerRotations[73] = Quaternion.identity;
            peerHealth[73] = 30;
            Leave(73);
            Leave(73);
            Leave(74); // Leave may precede the very first pose.
            if (departedPeers.Count != 2 || peerPositions.ContainsKey(73) ||
                peerRotations.ContainsKey(73) || peerHealth.ContainsKey(73) ||
                Submit(0, 30, false) || Submit(0, 30, false, subject: 74) ||
                !Submit(0, 30, false, subject: 75) || !Submit(0, 30, false, subject: 0))
                throw new System.InvalidOperationException("Нарушена обработка поз после выхода из LAN");
            ResetClientSync();
            if (departedPeers.Count != 0 || !Submit(0, 30, false))
                throw new System.InvalidOperationException("Сохранён запрет поз из предыдущей сессии LAN");
        }

        private void CheckRaidMessageBudget()
        {
            var budgets = new Dictionary<ulong, MessageBudget>();
            bool Accept(ulong sender, double now) => SpendToken(budgets, sender, now, RaidBurst, RaidsPerSecond);
            if (!Accept(1, 0) || !Accept(1, .01) || Accept(1, .02) || !Accept(2, .02) ||
                !Accept(2, .03) || Accept(2, .04) || !Accept(1, 2.01) || budgets.Count != 2)
                throw new System.InvalidOperationException("Нарушен индивидуальный лимит рейдовых запросов LAN");
        }

        private void CheckStationCommandBudget()
        {
            var budgets = new Dictionary<ulong, MessageBudget>();
            bool Accept(ulong sender, double now) =>
                SpendToken(budgets, sender, now, StationCommandBurst, StationCommandsPerSecond);
            for (int i = 0; i < StationCommandBurst; i++)
                if (!Accept(1, 0)) throw new System.InvalidOperationException("Преждевременное исчерпание команд LAN");
            if (Accept(1, .249) || !Accept(2, .249) || !Accept(1, .25) || !Accept(1, .5) ||
                budgets.Count != 2)
                throw new System.InvalidOperationException("Нарушен индивидуальный лимит операций контейнеров и станций LAN");
            var network = new SandboxNetwork();
            network.stationCommandBudgets[1] = budgets[1];
            network.stationCommandBudgets[2] = budgets[2];
            network.RemovePeer(1);
            if (network.stationCommandBudgets.ContainsKey(1) || !network.stationCommandBudgets.ContainsKey(2))
                throw new System.InvalidOperationException("Не очищен лимит команд отключившегося клиента");
            network.ResetClientSync();
            if (network.stationCommandBudgets.Count != 0)
                throw new System.InvalidOperationException("Не сброшен лимит команд при переподключении");
        }

        internal static void CheckRaidRequestValidation()
        {
            if (!ValidRaidRequest(Vector3.zero) || !ValidRaidRequest(new Vector3(100000f, -100000f, 0)) ||
                ValidRaidRequest(new Vector3(100001f, 0, 0)) ||
                ValidRaidRequest(new Vector3(0, float.NaN, 0)) ||
                ValidRaidRequest(new Vector3(0, 0, float.PositiveInfinity)))
                throw new System.InvalidOperationException("Нарушена проверка координат сетевого взрыва");
        }

        internal static void CheckSessionStartup(GameObject root, bool dropsReady)
        {
            if (!dropsReady) { CheckAdmission(root, "предметы"); return; }
            CheckAdmission(root, "постройки", checkNetworkMessages: true);
            var houses = root.AddComponent<HouseBuilder>();
            try
            {
                houses.CheckBuildingLoad();
                CheckBuildingSync(root, houses);
                CheckAdmission(root, "ресурсы");
                var nodes = root.AddComponent<ResourcePersistence>();
                try
                {
                    ResourcePersistence.CheckResourceRespawn();
                    nodes.CheckResourceLoad();
                    CheckResourceSync(root, nodes);
                    CheckAdmission(root, "профиль и станции");
                    var profile = new GameObject("Проверка допуска профиля LAN");
                    profile.SetActive(false); // Avoid Awake and access to the real save.
                    try { profile.AddComponent<PlayerInventory>().CheckHostAdmission(root); }
                    finally { DestroyImmediate(profile); }
                }
                finally { DestroyImmediate(nodes); }
            }
            finally { DestroyImmediate(houses); }
        }

        private static string CompactBuildingSnapshot(out string excess)
        {
            // Compact records isolate the count limit from the byte limit.
            var records = new System.Text.StringBuilder("{\"version\":2,\"pieces\":[");
            for (int i = 0; i < HouseBuilder.MaxNetworkBuildings; i++)
                records.Append("{\"health\":1,\"position\":{\"x\":").Append(i).Append("}},");
            excess = records.ToString() + "{\"health\":1,\"position\":{\"x\":-1}}]}";
            records.Length--;
            return records.Append("]}").ToString();
        }

        private void CheckBuildingChangeLimit(bool deleting)
        {
            var state = new WorldState();
            var expected = new HashSet<string>();
            for (int i = 0; i < MaxBuildingChanges; i++)
            {
                var piece = new PieceState { position = new Vector3(i, 0, 0), health = 40 };
                state.pieces.Add(piece);
                expected.Add(Key(piece));
            }
            string boundary = JsonUtility.ToJson(state);
            var extra = new PieceState { position = Vector3.left, health = 40 };
            state.pieces.Add(extra);
            string excess = JsonUtility.ToJson(state);
            string empty = JsonUtility.ToJson(new WorldState());
            string accepted = baseline = deleting ? excess : empty;
            string reduced = deleting ? JsonUtility.ToJson(new WorldState { pieces = { extra } }) : boundary;
            int sent = 0;
            captureWorldMessage = (name, target, json) =>
            {
                var delta = JsonUtility.FromJson<WorldDelta>(json);
                if (name != "sandbox.delta" || target != NetworkManager.ServerClientId ||
                    delta.Count != MaxBuildingChanges ||
                    (deleting ? delta.upserts.Count != 0 : delta.removals.Count != 0))
                    throw new System.InvalidOperationException("Неверная дельта построек на границе лимита LAN");
                foreach (var key in delta.removals) expected.Remove(key);
                foreach (var piece in delta.upserts) expected.Remove(Key(piece));
                sent++;
            };
            SendBuildingChanges(deleting ? empty : excess);
            if (sent != 0 || baseline != accepted || !worldReady)
                throw new System.InvalidOperationException("Превышение лимита операций изменило мир клиента LAN");

            SendBuildingChanges(reduced);
            SendBuildingChanges(reduced);
            if (sent != 1 || expected.Count != 0 || baseline != reduced || !worldReady)
                throw new System.InvalidOperationException("Ошибка повтора на границе лимита построек LAN");
        }

        private void CheckBuildingOrder()
        {
            var left = new PieceState { position = Vector3.left, health = 40 };
            var right = new PieceState { position = Vector3.right, health = 30 };
            baseline = JsonUtility.ToJson(new WorldState { pieces = { left, right } });
            var reversed = new WorldState { pieces = { right, left } };
            string reordered = JsonUtility.ToJson(reversed);
            int sent = 0;
            captureWorldMessage = (name, target, json) =>
            {
                var delta = JsonUtility.FromJson<WorldDelta>(json);
                if (name != "sandbox.delta" || target != NetworkManager.ServerClientId ||
                    delta.removals.Count != 0 || delta.upserts.Count != 1 ||
                    delta.upserts[0].position != Vector3.left || delta.upserts[0].health != 39)
                    throw new System.InvalidOperationException("Лишние изменения после перестановки построек LAN");
                sent++;
            };
            SendBuildingChanges(reordered);
            SendBuildingChanges(reordered);
            if (sent != 0 || baseline != reordered || !worldReady)
                throw new System.InvalidOperationException("Ошибка обработки перестановки построек LAN");

            left.health = 39;
            string edited = JsonUtility.ToJson(reversed);
            SendBuildingChanges(edited);
            SendBuildingChanges(edited);
            if (sent != 1 || baseline != edited || !worldReady)
                throw new System.InvalidOperationException("Ошибка отправки правки после перестановки построек LAN");
        }

        private void CheckClientWorldLimits()
        {
            string boundary = CompactBuildingSnapshot(out string excess);
            // Only the first building differs from the accepted snapshot.
            int health = boundary.IndexOf("\"health\":1", System.StringComparison.Ordinal) + "\"health\":".Length;
            string initial = boundary.Remove(health, 1).Insert(health, "2");
            string prefix = boundary.Substring(0, boundary.Length - 1) + ",\"note\":\"";
            const string suffix = "\"}";
            int padding = MaxWorldBytes - prefix.Length - suffix.Length;
            string padded = prefix + new string('я', padding / 2) + new string(' ', padding % 2);
            string reduced = padded + suffix;
            string oversized = padded + "a" + suffix;
            baseline = initial;
            int sent = 0;
            captureWorldMessage = (name, target, json) =>
            {
                var delta = JsonUtility.FromJson<WorldDelta>(json);
                if (name != "sandbox.delta" || target != NetworkManager.ServerClientId ||
                    delta.removals.Count != 0 || delta.upserts.Count != 1 ||
                    delta.upserts[0].position != Vector3.zero || delta.upserts[0].health != 1)
                    throw new System.InvalidOperationException("Неверная дельта после уменьшения мира LAN");
                sent++;
            };
            SendBuildingChanges(excess);
            SendBuildingChanges(oversized);
            if (sent != 0 || baseline != initial || !worldReady)
                throw new System.InvalidOperationException("Превышение лимита изменило снимок клиента LAN");
            SendBuildingChanges(reduced);
            SendBuildingChanges(reduced);
            if (sent != 1 || baseline != reduced || !worldReady)
                throw new System.InvalidOperationException("Ошибка повтора на границе лимитов мира LAN");
        }

        private void CheckWorldLimits(string empty)
        {
            // Keep the JSON valid and shorter than the character limit on both sides of the byte boundary.
            const string prefix = "{\"version\":2,\"pieces\":[],\"note\":\"";
            const string suffix = "\"}";
            int remaining = MaxWorldBytes - prefix.Length - suffix.Length;
            string padded = prefix + new string('я', remaining / 2) + new string(' ', remaining % 2);
            string oversized = padded + "a" + suffix;
            if (TryPrepareWorld(oversized) || baseline != null || worldReady)
                throw new System.InvalidOperationException("Превышение лимита байтов открыло мир LAN");

            string boundary = padded + suffix;
            if (!TryPrepareWorld(boundary) || baseline != boundary || !worldReady)
                throw new System.InvalidOperationException("Отклонён снимок LAN на границе лимита байтов");

            string reduced = CompactBuildingSnapshot(out string excess);
            if (!FitsWorldMessage(excess) || TryPrepareWorld(excess) || TryPrepareWorld(oversized) ||
                baseline != boundary || !worldReady)
                throw new System.InvalidOperationException("Превышение лимита заменило снимок хоста LAN");
            if (!TryPrepareWorld(reduced) || baseline != reduced || !worldReady ||
                !TryPrepareWorld(empty) || baseline != empty)
                throw new System.InvalidOperationException("Не принят уменьшенный мир хоста LAN");

            baseline = null;
            worldReady = false;
        }

        private void CheckHostRemovalLimit(string empty)
        {
            string before = builder.NetworkBuildings();
            if (!TryIndexBuildings(before, out var initial, enforceSnapshotLimits: true) ||
                initial.Count != MaxBuildingChanges || !HouseBuilder.IsValidBuildingSnapshot(before))
                throw new System.InvalidOperationException("Некорректный исходный мир для проверки удалений LAN");

            var delta = new WorldDelta();
            delta.removals.AddRange(initial.Keys);
            // Even a missing key consumes one operation on the wire.
            string extra = Key(new PieceState { position = Vector3.left });
            delta.removals.Add(extra);
            string excess = JsonUtility.ToJson(delta);
            if (initial.ContainsKey(extra) || !FitsWorldMessage(excess))
                throw new System.InvalidOperationException("Не изолирован лимит числа удалений LAN");

            int publications = 0;
            string published = null;
            void RecordPublication()
            {
                publications++;
                published = builder.NetworkBuildings();
            }

            AcceptBuildingDelta(excess, RecordPublication);
            if (publications != 0 || builder.NetworkBuildings() != before)
                throw new System.InvalidOperationException("Превышение лимита удалений изменило мир LAN");

            delta.removals.RemoveAt(MaxBuildingChanges);
            delta.removals[MaxBuildingChanges - 1] = delta.removals[0];
            AcceptBuildingDelta(JsonUtility.ToJson(delta), RecordPublication);
            if (publications != 0 || builder.NetworkBuildings() != before)
                throw new System.InvalidOperationException("Повтор ключа привёл к частичному удалению LAN");

            delta.removals.Clear();
            delta.removals.AddRange(initial.Keys);
            AcceptBuildingDelta(JsonUtility.ToJson(delta), RecordPublication);
            if (publications != 1 || published != empty || builder.NetworkBuildings() != empty)
                throw new System.InvalidOperationException("Неверная публикация мира на границе лимита удалений LAN");
        }

        private enum MixedChangeError { KeyConflict, ExcessHealth, FullDecay, NegativeDecay, OpenFoundation, LockedFoundation, LateExcessHealth, LateDuplicate, NewExcessHealth }

        private void CheckHostMixedChanges(MixedChangeError error)
        {
            string before = builder.NetworkBuildings();
            if (!TryIndexBuildings(before, out var initial, enforceSnapshotLimits: true) ||
                initial.Count != MaxBuildingChanges || !HouseBuilder.IsValidBuildingSnapshot(before))
                throw new System.InvalidOperationException("Некорректный мир для смешанной дельты LAN");

            var delta = new WorldDelta();
            delta.removals.AddRange(initial.Keys);
            int last = delta.removals.Count - 1;
            string survivor = delta.removals[last];
            delta.removals.RemoveAt(last);
            var remaining = initial[survivor];
            if (remaining.tier != 1 || remaining.health != 250 || remaining.decayFraction != 0f ||
                remaining.open || !string.IsNullOrEmpty(remaining.lockData?.owner))
                throw new System.InvalidOperationException("Для проверки LAN нужен целый фундамент первого уровня");

            if (error == MixedChangeError.LateExcessHealth || error == MixedChangeError.LateDuplicate)
            {
                // Both earlier updates must survive the retry, but neither may leak on rejection.
                for (int i = 0; i < 2; i++)
                {
                    int index = delta.removals.Count - 1;
                    var earlier = initial[delta.removals[index]];
                    delta.removals.RemoveAt(index);
                    earlier.health = 248 - i;
                    earlier.decayFraction = (i + 1) * .25f;
                    delta.upserts.Add(earlier);
                }
            }

            // Keep the retry independent of the rejected reference-type payload.
            var target = error == MixedChangeError.KeyConflict ? initial[delta.removals[last - 1]] : remaining;
            var update = JsonUtility.FromJson<PieceState>(JsonUtility.ToJson(target));
            PieceState untouched = null;
            string failure;
            switch (error)
            {
                case MixedChangeError.NewExcessHealth:
                    // Reserve one unchanged foundation so the insertion still fits the operation limit.
                    untouched = initial[delta.removals[last - 1]];
                    delta.removals.RemoveAt(last - 1);
                    remaining.health = 249;
                    delta.upserts.Add(remaining);
                    update.position = Vector3.left * 3f;
                    if (initial.ContainsKey(Key(update)))
                        throw new System.InvalidOperationException("Ключ нового фундамента LAN уже занят");
                    update.health = 251;
                    failure = "Прочность 251 у нового фундамента";
                    break;
                case MixedChangeError.KeyConflict:
                    update.health = 249;
                    failure = "Конфликт удаления и обновления";
                    break;
                case MixedChangeError.LateDuplicate:
                    update.position = delta.upserts[0].position;
                    update.health = 249;
                    failure = "Повтор ключа первого обновления в последней записи";
                    break;
                case MixedChangeError.LateExcessHealth:
                case MixedChangeError.ExcessHealth:
                    update.health = 251;
                    failure = $"Прочность 251 в обновлении №{delta.upserts.Count + 1}";
                    break;
                case MixedChangeError.OpenFoundation:
                    update.open = true;
                    update.health = 249;
                    failure = "Открытый фундамент";
                    break;
                case MixedChangeError.LockedFoundation:
                    update.lockData = new PlayerInventory.LockData { owner = "test", tier = 1, locked = true };
                    update.health = 249;
                    failure = "Замок на фундаменте";
                    break;
                case MixedChangeError.FullDecay:
                case MixedChangeError.NegativeDecay:
                    update.decayFraction = error == MixedChangeError.FullDecay ? 1f : -.5f;
                    failure = $"Дробный износ {update.decayFraction}";
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(error));
            }
            delta.upserts.Add(update);
            string rejected = JsonUtility.ToJson(delta);
            if (delta.Count != MaxBuildingChanges || !FitsWorldMessage(rejected))
                throw new System.InvalidOperationException("Смешанная дельта LAN выходит за пределы проверки");

            int publications = 0;
            string published = null;
            void RecordPublication()
            {
                publications++;
                published = builder.NetworkBuildings();
            }

            AcceptBuildingDelta(rejected, RecordPublication);
            if (publications != 0 || builder.NetworkBuildings() != before)
                throw new System.InvalidOperationException($"{failure}. Мир изменился или произошла публикация LAN");

            bool checkDecay = error == MixedChangeError.FullDecay || error == MixedChangeError.NegativeDecay;
            if (error == MixedChangeError.NewExcessHealth)
            {
                update.health = 250;
            }
            else
            {
                if (checkDecay) remaining.decayFraction = .5f;
                else remaining.health = 249;
                delta.upserts[delta.upserts.Count - 1] = remaining;
            }
            AcceptBuildingDelta(JsonUtility.ToJson(delta), RecordPublication);
            if (publications != 1 || published != builder.NetworkBuildings() ||
                !TryIndexBuildings(published, out var result, enforceSnapshotLimits: true) ||
                result.Count != delta.upserts.Count + (untouched == null ? 0 : 1) ||
                !result.TryGetValue(survivor, out var actual) ||
                actual.open || !string.IsNullOrEmpty(actual.lockData?.owner) ||
                actual.decayFraction != (checkDecay ? .5f : 0f) || actual.health != (checkDecay ? 250 : 249))
                throw new System.InvalidOperationException($"{failure}. Неверный результат повтора смешанной дельты LAN");
            foreach (var removed in delta.removals)
                if (result.ContainsKey(removed))
                    throw new System.InvalidOperationException($"{failure}. При повторе LAN осталась постройка {removed}");
            if (untouched != null && (!result.TryGetValue(Key(untouched), out var retained) ||
                JsonUtility.ToJson(retained) != JsonUtility.ToJson(untouched)))
                throw new System.InvalidOperationException($"{failure}. Изменена постройка вне дельты LAN");
            foreach (var expected in delta.upserts)
                if (!result.TryGetValue(Key(expected), out var applied) ||
                    JsonUtility.ToJson(applied) != JsonUtility.ToJson(expected))
                    throw new System.InvalidOperationException($"{failure}. При повторе LAN искажена запись {Key(expected)}");
        }

        private enum BuildingRetry { Single, Accumulate, Undo, HostConflict, HostRemoval, HostClear,
                                     RetryAfterClear, CancelAfterClear, EditAfterConflict, BuildAfterConflict,
                                     RemoveAfterConflict }

        private void CheckMixedBuildingRoundTrip(BuildingRetry retry)
        {
            string before = builder.NetworkBuildings();
            var initial = JsonUtility.FromJson<WorldState>(before);
            var edited = initial.pieces[0];
            var retained = initial.pieces[1];
            var added = JsonUtility.FromJson<PieceState>(JsonUtility.ToJson(edited));
            added.position = Vector3.left * 3f;
            edited.health = 249;
            edited.decayFraction = .5f;
            var expected = new WorldState { pieces = { added, retained, edited } };
            string current = JsonUtility.ToJson(expected);
            var removed = new HashSet<string>();
            for (int i = 2; i < initial.pieces.Count; i++)
                removed.Add(Key(initial.pieces[i]));

            string previous = baseline;
            var previousCapture = captureWorldMessage;
            try
            {
                baseline = before;
                string payload = null;
                int sent = 0;
                captureWorldMessage = (name, target, json) =>
                {
                    if (name != "sandbox.delta" || target != NetworkManager.ServerClientId)
                        throw new System.InvalidOperationException("Неверный адрес смешанной дельты LAN");
                    sent++;
                    payload = json;
                };
                SendBuildingChanges(current);
                if (sent != 1 || baseline != current || builder.NetworkBuildings() != before)
                    throw new System.InvalidOperationException("Ошибка отправки смешанной дельты LAN");

                var delta = JsonUtility.FromJson<WorldDelta>(payload);
                var updates = new Dictionary<string, string>
                {
                    [Key(edited)] = JsonUtility.ToJson(edited),
                    [Key(added)] = JsonUtility.ToJson(added)
                };
                if (delta.Count != initial.pieces.Count || delta.upserts.Count != updates.Count ||
                    !removed.SetEquals(delta.removals))
                    throw new System.InvalidOperationException("Неверный состав смешанной дельты LAN");
                foreach (var piece in delta.upserts)
                {
                    string key = Key(piece);
                    if (!updates.TryGetValue(key, out var expectedJson) || expectedJson != JsonUtility.ToJson(piece))
                        throw new System.InvalidOperationException("Искажено изменение постройки LAN");
                    updates.Remove(key);
                }

                string ApplyAndCheckPublication(string message)
                {
                    int publications = 0;
                    string published = null;
                    AcceptBuildingDelta(message, () =>
                    {
                        publications++;
                        published = builder.NetworkBuildings();
                    });
                    if (publications != 1 || published != builder.NetworkBuildings() ||
                        !TryIndexBuildings(published, out var result, enforceSnapshotLimits: true) ||
                        result.Count != expected.pieces.Count || removed.Overlaps(result.Keys))
                        throw new System.InvalidOperationException("Ошибка публикации смешанной дельты LAN");
                    foreach (var piece in expected.pieces)
                        if (!result.TryGetValue(Key(piece), out var actual) ||
                            JsonUtility.ToJson(actual) != JsonUtility.ToJson(piece))
                            throw new System.InvalidOperationException($"Постройка LAN не совпала с клиентом {Key(piece)}");
                    return published;
                }

                string publishedWorld = ApplyAndCheckPublication(payload);
                // Force a semantic comparison even if the host happened to use the client order.
                if (publishedWorld == current)
                {
                    expected.pieces.Reverse();
                    string reordered = JsonUtility.ToJson(expected);
                    SendBuildingChanges(reordered);
                    if (baseline != reordered)
                        throw new System.InvalidOperationException("Не принята перестановка после обмена LAN");
                }
                SendBuildingChanges(publishedWorld);
                if (sent != 1 || baseline != publishedWorld || !worldReady)
                    throw new System.InvalidOperationException("Повторная отправка применённой дельты LAN");

                // Reuse the isolated builder as a second client with an unsent local edit.
                baseline = before;
                var local = JsonUtility.FromJson<WorldState>(before);
                local.pieces[0].health = 248;
                string divergent = JsonUtility.ToJson(local);
                if (!builder.ApplyNetworkBuildings(divergent) || builder.NetworkBuildings() != divergent)
                    throw new System.InvalidOperationException("Не подготовлено локальное расхождение LAN");

                var damaged = JsonUtility.FromJson<WorldState>(publishedWorld);
                damaged.pieces[2].health = 251;
                AcceptBuildingSnapshot(JsonUtility.ToJson(damaged));
                if (baseline != before || builder.NetworkBuildings() != divergent || !worldReady || sent != 1)
                    throw new System.InvalidOperationException("Повреждённый снимок изменил состояние клиента LAN");

                AcceptBuildingSnapshot(publishedWorld);
                string synchronized = builder.NetworkBuildings();
                if (synchronized != publishedWorld || baseline != synchronized || !worldReady || MissingInitialState() != 0)
                    throw new System.InvalidOperationException("Клиент LAN не принял исправленный мир хоста");
                SendBuildingChanges(synchronized);
                if (sent != 1)
                    throw new System.InvalidOperationException("Клиент LAN отправил снимок обратно хосту");

                // Change only the foundation untouched by the original delta.
                retained.health = 247;
                retained.decayFraction = .25f;
                if (!builder.ApplyNetworkBuildings(JsonUtility.ToJson(expected)))
                    throw new System.InvalidOperationException("Не применена следующая локальная правка LAN");
                string next = builder.NetworkBuildings();

                // Exercise SendWorld's disconnected path without dispatching to a live session.
                if (net || next == synchronized)
                    throw new System.InvalidOperationException("Не подготовлен отказ отправки построек LAN");
                var connectedCapture = captureWorldMessage;
                captureWorldMessage = null;
                void CheckFailedSend(string pending)
                {
                    if (net || captureWorldMessage != null || pending == synchronized || baseline != synchronized)
                        throw new System.InvalidOperationException("Не подготовлена несохранённая правка LAN");
                    SendBuildingChanges(pending);
                    if (baseline != synchronized || builder.NetworkBuildings() != pending ||
                        !worldReady || MissingInitialState() != 0 || sent != 1)
                        throw new System.InvalidOperationException("При отказе отправки потеряно состояние построек LAN");
                }

                CheckFailedSend(next);
                if (retry != BuildingRetry.Single)
                {
                    retained.health = 246;
                    retained.decayFraction = .75f;
                    if (!expected.pieces.Remove(added) || !removed.Add(Key(added)) ||
                        !builder.ApplyNetworkBuildings(JsonUtility.ToJson(expected)))
                        throw new System.InvalidOperationException("Не подготовлены накопленные правки LAN");
                    next = builder.NetworkBuildings();
                    CheckFailedSend(next);
                }

                var pendingUpdate = retained;
                bool removeAfterConflict = retry == BuildingRetry.RemoveAfterConflict;
                bool creationConflict = removeAfterConflict || retry == BuildingRetry.EditAfterConflict ||
                                        retry == BuildingRetry.BuildAfterConflict;
                bool retryCreation = creationConflict || retry == BuildingRetry.RetryAfterClear ||
                                     retry == BuildingRetry.CancelAfterClear;
                bool hostClears = retry == BuildingRetry.HostClear || retryCreation;
                bool hostDeletes = retry == BuildingRetry.HostRemoval || hostClears;
                bool hostChanged = retry == BuildingRetry.HostConflict || hostDeletes;
                if (retry == BuildingRetry.Undo || hostChanged)
                {
                    expected = JsonUtility.FromJson<WorldState>(synchronized);
                    if (!removed.Remove(Key(added)))
                        throw new System.InvalidOperationException("Не найдено локальное удаление LAN");

                    string restored;
                    if (hostChanged)
                    {
                        // The host changed the same foundation while the client was offline.
                        var remote = expected.pieces.Find(piece => Key(piece) == Key(retained));
                        if (remote == null)
                            throw new System.InvalidOperationException("Нет спорного фундамента у хоста LAN");
                        remote.decayFraction = .125f;
                        remote.health = 251;
                        captureWorldMessage = connectedCapture;
                        AcceptBuildingSnapshot(JsonUtility.ToJson(expected));
                        if (baseline != synchronized || builder.NetworkBuildings() != next ||
                            !worldReady || MissingInitialState() != 0 || sent != 1)
                            throw new System.InvalidOperationException("Повреждённый снимок сбросил ожидающие правки LAN");

                        if (hostDeletes)
                        {
                            // Run the removal on the host's last accepted world, then resume the offline client.
                            var deletion = new WorldDelta();
                            foreach (var piece in expected.pieces)
                            {
                                if (retry == BuildingRetry.HostRemoval && piece != remote) continue;
                                string key = Key(piece);
                                if (!removed.Add(key))
                                    throw new System.InvalidOperationException("Повторное удаление фундамента LAN");
                                deletion.removals.Add(key);
                            }
                            if (hostClears) expected.pieces.Clear();
                            else expected.pieces.Remove(remote);
                            if (!builder.ApplyNetworkBuildings(synchronized) || builder.NetworkBuildings() != synchronized)
                                throw new System.InvalidOperationException("Не подготовлено удаление фундамента хостом LAN");
                            restored = ApplyAndCheckPublication(JsonUtility.ToJson(deletion));
                            if (!builder.ApplyNetworkBuildings(next) || builder.NetworkBuildings() != next ||
                                baseline != synchronized)
                                throw new System.InvalidOperationException("Потеряны правки клиента до приёма удаления LAN");
                        }
                        else
                        {
                            remote.health = 244;
                            restored = JsonUtility.ToJson(expected);
                        }
                        AcceptBuildingSnapshot(restored);
                        if (baseline != restored || builder.NetworkBuildings() != restored || sent != 1)
                            throw new System.InvalidOperationException("Конфликт построек LAN не разрешён в пользу хоста");
                        synchronized = restored;
                    }
                    else
                    {
                        // Undo both edits and the removal offline, in a different order from the host.
                        expected.pieces.Reverse();
                        restored = JsonUtility.ToJson(expected);
                        if (restored == synchronized || !builder.ApplyNetworkBuildings(restored) ||
                            builder.NetworkBuildings() != restored)
                            throw new System.InvalidOperationException("Не восстановлены постройки после отмены правок LAN");
                        captureWorldMessage = connectedCapture;
                    }

                    for (int tick = 0; tick < 2; tick++)
                    {
                        SendBuildingChanges(builder.NetworkBuildings());
                        if (sent != 1 || baseline != restored || !worldReady || MissingInitialState() != 0 ||
                            builder.NetworkBuildings() != restored)
                            throw new System.InvalidOperationException("Ошибка синхронизации после восстановления построек LAN");
                    }

                    if (hostClears)
                    {
                        pendingUpdate = JsonUtility.FromJson<PieceState>(JsonUtility.ToJson(added));
                        pendingUpdate.position = Vector3.left * 6f;
                        if (removed.Contains(Key(pendingUpdate)))
                            throw new System.InvalidOperationException("Новая постройка совпала с удалённой LAN");
                        expected.pieces.Add(pendingUpdate);
                    }
                    else
                    {
                        // Edit the restored foundation to catch a stale removal in the next delta.
                        pendingUpdate = expected.pieces.Find(piece => Key(piece) == Key(added));
                        if (pendingUpdate == null)
                            throw new System.InvalidOperationException("После восстановления отсутствует фундамент LAN");
                        pendingUpdate.health = 245;
                    }
                    if (!builder.ApplyNetworkBuildings(JsonUtility.ToJson(expected)))
                        throw new System.InvalidOperationException("Не применена правка после восстановления связи LAN");
                    next = builder.NetworkBuildings();
                    if (retryCreation)
                    {
                        captureWorldMessage = null;
                        CheckFailedSend(next);
                        string firstCreation = next;
                        if (retry == BuildingRetry.CancelAfterClear)
                        {
                            expected.pieces.Clear();
                            if (!builder.ApplyNetworkBuildings(synchronized) || builder.NetworkBuildings() != synchronized)
                                throw new System.InvalidOperationException("Не отменено локальное строительство LAN");
                            captureWorldMessage = connectedCapture;
                            for (int tick = 0; tick < 2; tick++)
                            {
                                SendBuildingChanges(builder.NetworkBuildings());
                                if (sent != 1 || baseline != synchronized || !worldReady || MissingInitialState() != 0)
                                    throw new System.InvalidOperationException("Отменённая постройка отправлена хосту LAN");
                            }

                            // A later build must neither recreate nor remove the cancelled foundation.
                            removed.Add(Key(pendingUpdate));
                            pendingUpdate.position = Vector3.left * 9f;
                            expected.pieces.Add(pendingUpdate);
                        }
                        else if (creationConflict)
                        {
                            // Replay a competing creation on the empty host, then resume the offline client.
                            var winner = JsonUtility.FromJson<PieceState>(JsonUtility.ToJson(pendingUpdate));
                            winner.health = 241;
                            winner.decayFraction = .625f;
                            expected.pieces[0] = winner;
                            if (winner.health == pendingUpdate.health || Key(winner) != Key(pendingUpdate) ||
                                !builder.ApplyNetworkBuildings(synchronized) || builder.NetworkBuildings() != synchronized)
                                throw new System.InvalidOperationException("Не подготовлен конфликт строительства LAN");
                            var creation = new WorldDelta { upserts = { winner } };
                            string authoritative = ApplyAndCheckPublication(JsonUtility.ToJson(creation));
                            if (!builder.ApplyNetworkBuildings(firstCreation) || builder.NetworkBuildings() != firstCreation ||
                                baseline != synchronized)
                                throw new System.InvalidOperationException("Потеряна локальная постройка до приёма снимка LAN");

                            captureWorldMessage = connectedCapture;
                            AcceptBuildingSnapshot(authoritative);
                            synchronized = authoritative;
                            for (int tick = 0; tick < 2; tick++)
                            {
                                if (baseline != synchronized || builder.NetworkBuildings() != synchronized ||
                                    !worldReady || MissingInitialState() != 0)
                                    throw new System.InvalidOperationException("Не принята постройка хоста при конфликте LAN");
                                SendBuildingChanges(builder.NetworkBuildings());
                                if (sent != 1)
                                    throw new System.InvalidOperationException("Повторно отправлена спорная постройка LAN");
                            }

                            if (removeAfterConflict)
                            {
                                pendingUpdate = winner;
                                removed.Add(Key(winner));
                                expected.pieces.Clear();
                            }
                            else if (retry == BuildingRetry.EditAfterConflict)
                            {
                                pendingUpdate = JsonUtility.FromJson<WorldState>(builder.NetworkBuildings()).pieces[0];
                                expected.pieces[0] = pendingUpdate;
                            }
                            else
                            {
                                pendingUpdate.position = Vector3.left * 9f;
                                expected.pieces.Add(pendingUpdate);
                            }
                        }
                        // A health-only edit must preserve the host's fractional decay.
                        if (retry == BuildingRetry.EditAfterConflict) pendingUpdate.health = 240;
                        else if (!removeAfterConflict)
                        {
                            pendingUpdate.health = 243;
                            pendingUpdate.decayFraction = .375f;
                        }
                        if (!builder.ApplyNetworkBuildings(JsonUtility.ToJson(expected)))
                            throw new System.InvalidOperationException("Не применены изменения новой постройки LAN");
                        next = builder.NetworkBuildings();
                        if (next == firstCreation || next == synchronized || baseline != synchronized)
                            throw new System.InvalidOperationException("Неверное состояние перед повтором строительства LAN");
                        if (removeAfterConflict)
                        {
                            captureWorldMessage = null;
                            CheckFailedSend(next);
                        }
                        else if (retry == BuildingRetry.RetryAfterClear) CheckFailedSend(next);
                    }
                }

                captureWorldMessage = connectedCapture;
                SendBuildingChanges(builder.NetworkBuildings());
                if (sent != 2 || baseline != next)
                    throw new System.InvalidOperationException("Ошибка отправки следующей правки LAN");
                var followUp = JsonUtility.FromJson<WorldDelta>(payload);
                if (removeAfterConflict)
                {
                    if (followUp.upserts.Count != 0 || followUp.removals.Count != 1 ||
                        followUp.removals[0] != Key(pendingUpdate))
                        throw new System.InvalidOperationException("Ожидалось только удаление спорного фундамента LAN");
                }
                else if (followUp.removals.Count != (retry == BuildingRetry.Accumulate ? 1 : 0) ||
                    (retry == BuildingRetry.Accumulate && followUp.removals[0] != Key(added)) ||
                    followUp.upserts.Count != 1 ||
                    JsonUtility.ToJson(followUp.upserts[0]) != JsonUtility.ToJson(pendingUpdate))
                    throw new System.InvalidOperationException("В следующую дельту LAN попали прежние изменения");
                SendBuildingChanges(next);
                if (sent != 2)
                    throw new System.InvalidOperationException("Повторная отправка следующей правки LAN");

                // Restore the host before replay so a missing update cannot pass on client state.
                if (!builder.ApplyNetworkBuildings(synchronized) || builder.NetworkBuildings() != synchronized)
                    throw new System.InvalidOperationException("Не восстановлен мир хоста перед повтором LAN");
                string confirmed = ApplyAndCheckPublication(payload);
                if (removeAfterConflict)
                {
                    // Simulate a delayed snapshot so ignoring the empty confirmation would fail.
                    AcceptBuildingSnapshot(synchronized);
                    if (confirmed != next || baseline != synchronized || builder.NetworkBuildings() != synchronized)
                        throw new System.InvalidOperationException("Не восстановлен спорный фундамент перед подтверждением LAN");
                }
                AcceptBuildingSnapshot(confirmed);
                if (baseline != confirmed || !worldReady || MissingInitialState() != 0)
                    throw new System.InvalidOperationException("Не принят снимок хоста после повтора LAN");
                SendBuildingChanges(builder.NetworkBuildings());
                if (baseline != confirmed || builder.NetworkBuildings() != confirmed || sent != 2)
                    throw new System.InvalidOperationException("Ошибка синхронизации после повтора правки LAN");
            }
            finally
            {
                baseline = previous;
                captureWorldMessage = previousCapture;
            }
        }

        private static void CheckBuildingSync(GameObject root, HouseBuilder houses)
        {
            CheckHostDoorStateMerge();
            CheckDoorDemolition(root, houses);
            int previousMode = RequestedMode;
            var client = root.AddComponent<SandboxNetwork>();
            try
            {
                RequestedMode = 2; // Keep the host save untouched.
                client.builder = houses;
                client.resourceBaseline = client.dropBaseline = client.stationBaseline = "{}";
                string empty = houses.NetworkBuildings();
                foreach (string invalid in new[] { "{}", "{\"version\":3,\"pieces\":[]}",
                    "{\"version\":2,\"pieces\":[{\"kind\":99}]}", new string('я', MaxWorldBytes / 2 + 1) })
                {
                    client.AcceptBuildingSnapshot(invalid);
                    if (client.baseline != null || client.MissingInitialState() != 1)
                        throw new System.InvalidOperationException("Потерян запрос построек LAN");
                }
                client.CheckWorldLimits(empty);
                client.AcceptBuildingSnapshot(empty);
                if (client.baseline != empty || client.MissingInitialState() != 0)
                    throw new System.InvalidOperationException("Не принят повторный снимок построек LAN");
                client.AcceptBuildingSnapshot("{}");
                if (client.baseline != empty || client.MissingInitialState() != 0)
                    throw new System.InvalidOperationException("Потерян принятый снимок построек LAN");

                // A reconnect must discard every component from the previous session.
                // The next authoritative snapshot restores only its own component.
                client.ResetClientSync();
                if (client.MissingInitialState() != 15 || client.baseline != null || client.worldReady)
                    throw new System.InvalidOperationException("Переподключение сохранило старые снимки мира LAN");
                client.AcceptBuildingSnapshot(empty);
                if (client.MissingInitialState() != 14 || client.baseline != empty || !client.worldReady)
                    throw new System.InvalidOperationException("Снимок мира не восстановил часть синхронизации после переподключения LAN");
                client.resourceBaseline = client.dropBaseline = client.stationBaseline = "{}";
                if (client.MissingInitialState() != 0)
                    throw new System.InvalidOperationException("Снимки компонентов не завершили повторную синхронизацию LAN");

                foreach (int count in new[] { 3, MaxBuildingChanges })
                foreach (BuildingRetry retry in System.Enum.GetValues(typeof(BuildingRetry)))
                {
                    houses.WithTestFoundations(count, () => client.CheckMixedBuildingRoundTrip(retry));
                    if (houses.NetworkBuildings() != empty || client.baseline != empty)
                        throw new System.InvalidOperationException("После проверки обмена постройками LAN остались данные");
                }
                houses.WithTestFoundations(MaxBuildingChanges, () => client.CheckHostRemovalLimit(empty));
                foreach (MixedChangeError error in System.Enum.GetValues(typeof(MixedChangeError)))
                {
                    houses.WithTestFoundations(MaxBuildingChanges, () => client.CheckHostMixedChanges(error));
                    if (houses.NetworkBuildings() != empty)
                        throw new System.InvalidOperationException("После проверки смешанной дельты LAN остались постройки");
                }
                int publications = 0;
                client.AcceptBuildingDelta(JsonUtility.ToJson(new WorldDelta()), () => publications++);
                if (publications != 0 || houses.NetworkBuildings() != empty)
                    throw new System.InvalidOperationException("Опубликована пустая дельта построек LAN");
                var delta = new WorldDelta { upserts = { new PieceState { tier = 0, health = 51 } } };
                client.AcceptBuildingDelta(JsonUtility.ToJson(delta), () => publications++);
                if (publications != 0 || houses.NetworkBuildings() != empty)
                    throw new System.InvalidOperationException("Опубликованы отклонённые постройки LAN");
                delta.upserts.Clear();
                delta.removals.Add(Key(new PieceState()));
                houses.WithConflictingBuildings(() =>
                {
                    string before = houses.NetworkBuildings();
                    client.PublishWorld();
                    client.AcceptBuildingDelta(JsonUtility.ToJson(delta), () => publications++);
                    if (publications != 0 || client.baseline != empty || houses.NetworkBuildings() != before)
                        throw new System.InvalidOperationException("Изменён мир хоста при конфликте ключей LAN");
                });
                client.AcceptBuildingDelta(JsonUtility.ToJson(delta), () => publications++);
                if (publications != 1)
                    throw new System.InvalidOperationException("Не опубликовано повторное удаление LAN");
            }
            finally
            {
                RequestedMode = previousMode;
                DestroyImmediate(client);
            }
        }

        private static void CheckHostDoorStateMerge()
        {
            var host = new PieceState
            {
                kind = 3, open = true,
                lockData = new PlayerInventory.LockData { owner = "host-player", tier = 2, locked = false }
            };
            var guest = new PieceState
            {
                kind = 3, health = 200, open = false,
                lockData = new PlayerInventory.LockData { owner = "stale-owner", tier = 1, locked = true }
            };
            PreserveHostDoorState(host, guest);
            if (guest.health != 200 || !guest.open || guest.lockData == null ||
                guest.lockData.owner != "host-player" || guest.lockData.tier != 2 || guest.lockData.locked)
                throw new System.InvalidOperationException("Гостевая дельта изменила замок двери хоста");
            var roundTrip = JsonUtility.FromJson<WorldState>(JsonUtility.ToJson(new WorldState
            {
                pieces = new List<PieceState> { guest }
            }));
            var restoredDoor = roundTrip?.pieces != null && roundTrip.pieces.Count == 1
                ? roundTrip.pieces[0] : null;
            if (restoredDoor == null || restoredDoor.kind != guest.kind || restoredDoor.health != guest.health ||
                !restoredDoor.open || restoredDoor.lockData == null || restoredDoor.lockData.owner != "host-player" ||
                restoredDoor.lockData.tier != 2 || restoredDoor.lockData.locked)
                throw new System.InvalidOperationException("Изменённое состояние двери потеряно при JSON-повторе");
            host.lockData = null;
            guest.lockData = new PlayerInventory.LockData { owner = "stale-owner" };
            PreserveHostDoorState(host, guest);
            if (guest.lockData != null) throw new System.InvalidOperationException("Гостевая дельта восстановила отсутствующий замок двери");
            var foundation = new PieceState { kind = 0, open = false };
            var incoming = new PieceState { kind = 0, open = true };
            PreserveHostDoorState(foundation, incoming);
            if (!incoming.open) throw new System.InvalidOperationException("Изменено несвязанное состояние постройки");

            // Stale guest removals must not erase a host-owned door or its lock.
            string doorKey = Key(host);
            var world = new WorldState { pieces = new List<PieceState> { host } };
            if (!TryIndexBuildings(JsonUtility.ToJson(world), out var indexed) || CanRemoveBuilding(indexed, doorKey))
                throw new System.InvalidOperationException("Запоздалая гостевая дельта может удалить дверь хоста");
            string foundationKey = Key(foundation);
            if (!CanRemoveBuilding(indexed, foundationKey) || CanRemoveBuilding(null, doorKey))
                throw new System.InvalidOperationException("Проверка удаления построек не сохраняет обычные записи");
        }

        private static void CheckDoorDemolition(GameObject root, HouseBuilder houses)
        {
            houses.CheckDoorDemolition(root.AddComponent<PlayerInventory>(), () =>
            {
                string before = houses.NetworkBuildings();
                if (!HouseBuilder.IsValidBuildingSnapshot(before))
                    throw new System.InvalidOperationException("Некорректная исходная дверь для LAN-проверки");
                string key = BuildingKey(3, 0, Vector3.zero);
                if (houses.CheckTryDemolishDoor(key, "guest", Vector3.zero, true, out var rejected) ||
                    rejected != before || houses.NetworkBuildings() != before ||
                    !HouseBuilder.IsValidBuildingSnapshot(houses.NetworkBuildings()))
                    throw new System.InvalidOperationException("Отказ записи не восстановил дверь и её состояние");
                if (!houses.CheckTryDemolishDoor(key, "guest", Vector3.zero, false, out var committed) ||
                    !HouseBuilder.IsValidBuildingSnapshot(committed) || committed != houses.NetworkBuildings() ||
                    committed == before || !JsonUtility.FromJson<WorldState>(committed).pieces.TrueForAll(piece => piece.kind != 3))
                    throw new System.InvalidOperationException("Не сохранён авторитетный демонтаж двери");
                if (!houses.CheckTryDemolishDoor(key, "guest", Vector3.zero, false, out var duplicate) ||
                    duplicate != committed || houses.NetworkBuildings() != committed)
                    throw new System.InvalidOperationException("Повтор запроса изменил подтверждённый мир");
            });
        }

        private static void CheckResourceSync(GameObject root, ResourcePersistence store)
        {
            var client = root.AddComponent<SandboxNetwork>();
            try
            {
                client.worldReady = true;
                client.dropBaseline = client.stationBaseline = "{}";
                store.CheckResourceSnapshots((json, accepted) =>
                {
                    string previous = client.resourceBaseline;
                    client.AcceptResourceSnapshot(json);
                    if (client.resourceBaseline != (accepted ? store.NetworkResources() : previous) ||
                        client.MissingInitialState() != (accepted ? 0 : 2))
                        throw new System.InvalidOperationException("Ошибка повторного запроса ресурсов LAN");
                    if (!accepted) return;
                    previous = client.resourceBaseline;
                    client.AcceptResourceSnapshot("{}");
                    if (client.resourceBaseline != previous || client.MissingInitialState() != 0)
                        throw new System.InvalidOperationException("Потерян принятый снимок ресурсов LAN");
                });
            }
            finally { DestroyImmediate(client); }
        }

        internal static void CheckWorldChanges(GameObject root)
        {
            var client = root.AddComponent<SandboxNetwork>();
            try
            {
                const string initial = "{\"scene\":\"unconfirmed\",\"nodes\":[]}";
                var resourceStore = root.GetComponent<ResourcePersistence>();
                string changed = resourceStore ? resourceStore.NetworkResources() : null;
                if (changed == null || changed == initial)
                    throw new System.InvalidOperationException("Не подготовлен снимок ресурсов для проверки квитанции");
                var original = new PieceState { position = Vector3.left };
                client.worldReady = true;
                client.resourceBaseline = initial;
                string accepted = client.baseline = JsonUtility.ToJson(new WorldState { pieces = { original } });
                var state = new WorldState();
                for (int i = 0; i < 200; i++)
                    state.pieces.Add(new PieceState { position = new Vector3(i, 0, 0) });
                string tooMany = JsonUtility.ToJson(state);
                state.pieces.RemoveAt(199);
                string reduced = JsonUtility.ToJson(state);

                // Without a transport the same changes must remain eligible for retry.
                client.SendResourceChanges(changed);
                client.SendBuildingChanges(reduced);
                if (client.resourceBaseline != initial || client.baseline != accepted)
                    throw new System.InvalidOperationException("Снимок обновлён без транспорта");

                int resourcesSent = 0, buildingsSent = 0;
                client.captureWorldMessage = (name, target, json) =>
                {
                    if (target != NetworkManager.ServerClientId)
                        throw new System.InvalidOperationException("Неверный получатель изменений мира");
                    if (name == "sandbox.resourceChanges" && json == changed) resourcesSent++;
                    else if (name == "sandbox.delta")
                    {
                        var delta = JsonUtility.FromJson<WorldDelta>(json);
                        if (delta.upserts.Count != 199 || delta.removals.Count != 1 || delta.removals[0] != Key(original))
                            throw new System.InvalidOperationException("Потеря изменений построек при повторе");
                        buildingsSent++;
                    }
                    else throw new System.InvalidOperationException("Неожиданное сообщение мира");
                };
                string large = new string('я', MaxWorldBytes / 2);
                client.SendResourceChanges(changed.Substring(0, changed.Length - 1) + ",\"padding\":\"" + large + "\"}");
                var nearby = new PieceState { position = original.position + Vector3.right * .001f };
                string ambiguous = JsonUtility.ToJson(new WorldState { pieces = { original, nearby } });
                client.SendBuildingChanges(ambiguous);
                if (client.baseline != accepted || buildingsSent != 0)
                    throw new System.InvalidOperationException("Отправлен конфликтующий мир LAN");
                client.baseline = ambiguous;
                client.SendBuildingChanges(reduced);
                if (client.baseline != ambiguous || buildingsSent != 0)
                    throw new System.InvalidOperationException("Заменён конфликтующий исходный снимок LAN");
                client.baseline = accepted;
                client.SendBuildingChanges(tooMany);
                var piece = new PieceState { lockData = new PlayerInventory.LockData { owner = large } };
                client.SendBuildingChanges(JsonUtility.ToJson(new WorldState { pieces = { piece } }));
                if (resourcesSent != 0 || buildingsSent != 0 || client.resourceBaseline != initial || client.baseline != accepted)
                    throw new System.InvalidOperationException("Превышение лимита изменило снимок мира");

                for (int i = 0; i < 2; i++)
                {
                    client.SendResourceChanges(changed);
                    client.SendBuildingChanges(reduced);
                }
                if (resourcesSent != 2 || buildingsSent != 1 || client.resourceBaseline != initial || client.baseline != reduced)
                    throw new System.InvalidOperationException("Изменение ресурса подтверждено одной отправкой транспорта");
                client.AcceptResourceSnapshot(changed);
                if (client.resourceBaseline != changed)
                    throw new System.InvalidOperationException("Не принято подтверждение изменения ресурса от хоста");
                client.SendResourceChanges(changed);
                if (resourcesSent != 2)
                    throw new System.InvalidOperationException("Подтверждённое изменение ресурса отправлено повторно");
                client.CheckBuildingChangeLimit(deleting: true);
                client.CheckBuildingChangeLimit(deleting: false);
                client.CheckBuildingOrder();
                client.CheckClientWorldLimits();
            }
            finally { DestroyImmediate(client); }
        }

        internal static void CheckStationSync(GameObject root, PlayerInventory inventory)
        {
            CheckCombatReceiptValidation();
            CheckPeerRespawnApproval();
            var client = root.AddComponent<SandboxNetwork>();
            try
            {
                client.stationInventory = inventory;
                client.worldReady = true;
                client.resourceBaseline = client.dropBaseline = "{}";
                const string empty = "{\"stations\":[]}";
                void Reject(string json)
                {
                    client.AcceptStationSnapshot(json);
                    if (client.stationBaseline != null || client.MissingInitialState() != 8)
                        throw new System.InvalidOperationException("Пропущен повторный запрос станций");
                }

                Reject(null);
                Reject("{}");
                Reject("{");
                Reject("{\"stations\":[{\"kind\":-1}]}");
                var records = new string[501];
                for (int i = 0; i < records.Length; i++)
                    records[i] = "{\"kind\":" + (int)ResourceKind.ResearchTable + ",\"position\":{\"x\":" + i + "}}";
                Reject("{\"stations\":[" + records[0] + "," + records[0] + "]}");
                Reject("{\"stations\":[" + string.Join(",", records) + "]}");
                Reject("{\"stations\":[],\"padding\":\"" + new string('я', MaxWorldBytes / 2) + "\"}");
                client.AcceptStationSnapshot(empty);
                if (client.stationBaseline == null || client.stationBaseline != inventory.NetworkStations() ||
                    client.MissingInitialState() != 0)
                    throw new System.InvalidOperationException("Не принят повторный снимок станций");
                if (inventory.HostSupportsClaimLock || inventory.HostSupportsClaimPlacement || inventory.HostSupportsClaimTransfer || inventory.HostSupportsFurnaceTransfer || inventory.HostSupportsDeposits || inventory.HostSupportsIdentity || inventory.HostSupportsBoxLock || inventory.HostSupportsBoxToggle)
                    throw new System.InvalidOperationException("Старый хост принял резерв");
                string accepted = client.stationBaseline;
                client.AcceptStationSnapshot("{\"stations\":[],\"boxIdentity1\":true,\"boxLock1\":true}");
                if (!inventory.HostSupportsBoxLock || inventory.HostSupportsBoxToggle)
                    throw new System.InvalidOperationException("Старому хосту доступно переключение замка");
                client.AcceptStationSnapshot("{\"stations\":[],\"boxIdentity1\":true,\"boxLock1\":true,\"boxToggle1\":true}");
                if (!inventory.HostSupportsBoxToggle || inventory.HostSupportsBoxUpgrade)
                    throw new System.InvalidOperationException("Старому хосту доступно улучшение замка");
                client.AcceptStationSnapshot("{\"stations\":[],\"boxIdentity1\":true,\"boxPut1\":true,\"claimTransfer1\":true}");
                if (!inventory.HostSupportsClaimTransfer || inventory.HostSupportsClaimPlacement || inventory.HostSupportsClaimLock)
                    throw new System.InvalidOperationException("Старому хосту доступна установка сердца");
                client.AcceptStationSnapshot("{\"stations\":[],\"boxIdentity1\":true,\"boxPut1\":true,\"claimTransfer1\":true,\"claimLock1\":true}");
                if (!inventory.HostSupportsClaimLock || inventory.HostSupportsClaimToggle)
                    throw new System.InvalidOperationException("Старому хосту доступно переключение замка сердца");
                client.AcceptStationSnapshot("{\"stations\":[],\"boxIdentity1\":true,\"boxPut1\":true,\"claimTransfer1\":true,\"claimLock1\":true,\"claimToggle1\":true}");
                if (!inventory.HostSupportsClaimToggle || inventory.HostSupportsClaimUpgrade)
                    throw new System.InvalidOperationException("Старому хосту доступно улучшение замка сердца");
                client.AcceptStationSnapshot(accepted);
                if (!inventory.HostSupportsClaimUpgrade || !inventory.HostSupportsClaimToggle || !inventory.HostSupportsClaimLock || !inventory.HostSupportsClaimPlacement || !inventory.HostSupportsClaimTransfer || !inventory.HostSupportsFurnaceTransfer || !inventory.HostSupportsDeposits || !inventory.HostSupportsIdentity || !inventory.HostSupportsBoxLock || !inventory.HostSupportsBoxToggle || !inventory.HostSupportsBoxUpgrade)
                    throw new System.InvalidOperationException("Не распознана поддержка внесения");
                client.AcceptStationSnapshot("{}");
                if (client.stationBaseline != accepted || client.MissingInitialState() != 0)
                    throw new System.InvalidOperationException("Потерян принятый снимок станций");

                int sent = 0;
                string payload = null;
                client.captureWorldMessage = (name, target, json) =>
                {
                    if (name != "sandbox.stationDelta" || target != NetworkManager.ServerClientId)
                        throw new System.InvalidOperationException("Неверный адрес дельты станций");
                    sent++;
                    payload = json;
                };
                string large = "{\"stations\":[" + records[0].Substring(0, records[0].Length - 1) + ",\"access\":{\"owner\":\"" +
                    new string('я', MaxWorldBytes / 2) + "\"}}]}";
                if (inventory.StationChanges(accepted, large) != null)
                    throw new System.InvalidOperationException("Принят слишком большой снимок станций");
                inventory.CheckStationMerge();
                inventory.CheckStationSave();
                inventory.CheckClaimUpkeepSave();
                inventory.CheckFurnaceSave();
                inventory.CheckCombatVitalsSave();
                inventory.CheckSurvivalTickSave();
                inventory.CheckStorageSave();
                inventory.CheckBoxTransfer();
                string duplicate = "{\"stations\":[" + records[0] + "," + records[0] + "]}";
                client.SendStationChanges(duplicate);
                client.SendStationChanges(large);
                string Batch(int count) => "{\"stations\":[" + string.Join(",", records, 0, count) + "]}";
                if (inventory.StationChanges(accepted, Batch(100)) == null ||
                    inventory.StationChanges(accepted, Batch(101)) != null)
                    throw new System.InvalidOperationException("Неверный предел числа изменений станций");
                client.SendStationChanges(Batch(101));
                if (sent != 0 || client.stationBaseline != accepted)
                    throw new System.InvalidOperationException("Отказ отправки изменил снимок станций");

                string reduced = "{\"stations\":[" + records[0] + "]}";
                client.SendStationChanges(reduced);
                client.SendStationChanges(reduced);
                if (sent != 1 || payload != inventory.StationChanges(accepted, reduced) ||
                    client.stationBaseline != reduced)
                    throw new System.InvalidOperationException("Ошибка повтора дельты станций");
                client.CheckBoxIdentity();
            }
            finally { DestroyImmediate(client); }
        }

        internal static void CheckAdmission(GameObject root, string failure,
            PlayerInventory inventory = null, System.Action finishLoad = null, System.Action invalidate = null,
            bool checkNetworkMessages = false)
        {
            if(IsClientStartupExpired(10f,0f)||IsClientStartupExpired(9.99f,10f)||
                !IsClientStartupExpired(10f,10f)||!IsClientStartupExpired(11f,10f))
                throw new System.InvalidOperationException("Ошибка срока подключения клиента LAN");
            float firstAttemptDeadline = ClientStartupDeadline(10f);
            float retryAttemptDeadline = ClientStartupDeadline(20f);
            if (firstAttemptDeadline != 55f || retryAttemptDeadline != 65f ||
                IsClientStartupExpired(20f, retryAttemptDeadline))
                throw new System.InvalidOperationException("Повторное подключение LAN унаследовало срок предыдущей попытки");
            if (IsHostStartupExpired(54.99f, 10f) || !IsHostStartupExpired(55f, 10f) ||
                !IsHostStartupExpired(56f, 10f))
                throw new System.InvalidOperationException("Ошибка срока запуска LAN-хоста");
            bool ready = failure == null;
            int previous = RequestedMode;
            var network = root.AddComponent<SandboxNetwork>();
            try
            {
                network.FailSessionStartup(true, "Ошибка сервера");
                if (network.hostLoadFailure != "Ошибка сервера" || network.clientStartupFailure != null)
                    throw new System.InvalidOperationException("Ошибка отображения отказа запуска сервера");
                network.hostLoadFailure = null;
                network.FailSessionStartup(false, "Ошибка подключения");
                if (network.clientStartupFailure != "Ошибка подключения" || network.hostLoadFailure != null)
                    throw new System.InvalidOperationException("Ошибка отображения отказа подключения");
                network.clientStartupFailure = null;
                network.FailSessionStartup(false, " ");
                if (network.clientStartupFailure != "Не удалось запустить сетевую игру. Повторите попытку.")
                    throw new System.InvalidOperationException("Пустая ошибка запуска оставила интерфейс без причины");
                network.clientStartupFailure = null;
                if (checkNetworkMessages)
                {
                    network.CheckPickupMessages();
                    CheckWorldMessages();
                    network.CheckInitialSyncRequests();
                    network.CheckPoseMessages();
                    network.CheckRaidMessageBudget();
                    network.CheckStationCommandBudget();
                }
                RequestedMode = 1;
                int calls = 0;
                bool hosting = false;
                void Record(bool host) { calls++; hosting = host; }
                network.stationInventory = inventory;
                var startup = network.StartSession(1, Record);
                if (!startup.MoveNext() || calls != 0 || network.InitialSyncReady)
                    throw new System.InvalidOperationException("Преждевременный запуск LAN");
                if (finishLoad != null)
                {
                    if (!startup.MoveNext() || calls != 0 || network.InitialSyncReady)
                        throw new System.InvalidOperationException("Хост не дождался профиля");
                    network.SendInitialState(1, 15);
                    finishLoad();
                }
                if (startup.MoveNext() || calls != (ready ? 1 : 0) || hosting != ready ||
                    network.hostLoadFailure != failure)
                    throw new System.InvalidOperationException("Ошибка допуска хоста LAN");
                if (network.CanProcessHostMessages != ready)
                    throw new System.InvalidOperationException("Ошибка допуска сообщений LAN");
                if (invalidate != null)
                {
                    invalidate();
                    if (network.CanProcessHostMessages)
                        throw new System.InvalidOperationException("Конфликт не заблокировал сообщения LAN");
                }
                if (!ready || invalidate != null)
                {
                    network.SendInitialState(1, 15);
                    if (network.net || network.registered || network.InitialSyncReady)
                        throw new System.InvalidOperationException("Доступ к незагруженному миру");
                }
                calls = 0;
                RequestedMode = 0;
                if (network.StartSession(0, Record).MoveNext() || calls != 0)
                    throw new System.InvalidOperationException("Запуск LAN в одиночной игре");
                RequestedMode = 2;
                if (network.StartSession(2, Record).MoveNext() || calls != 1 || hosting)
                    throw new System.InvalidOperationException("Заблокирован запуск клиента LAN");
            }
            finally
            {
                RequestedMode = previous;
                DestroyImmediate(network);
            }
        }
#endif
        private void OpenSession(bool host)
        {
            address=RequestedAddress;
            pickupEndpoint = address + "/" + gameObject.scene.name;
            if(NetworkManager.Singleton)
            {
                FailSessionStartup(host, "Сетевой компонент уже запущен. Перезапустите остров и проверьте его компоненты.");
                Debug.LogError("LAN: " + (host ? hostLoadFailure : clientStartupFailure));
                return;
            }
            bool validPort = host
                ? TryResolveGamePort(System.Environment.GetEnvironmentVariable(GamePortEnvironmentVariable),
                    System.Environment.GetCommandLineArgs(), out gamePort)
                : TryResolveGamePort(RequestedGamePort.ToString(System.Globalization.CultureInfo.InvariantCulture), null, out gamePort);
            if (!validPort)
            {
                FailSessionStartup(host, "Неверно задан игровой порт. Используйте значение от 1 до 65535.");
                Debug.LogError("Island 39: " + (host ? hostLoadFailure : clientStartupFailure));
                return;
            }
            var root=new GameObject("Sandbox LAN");
            var transport=root.AddComponent<UnityTransport>();
            net=root.AddComponent<NetworkManager>();
            net.NetworkConfig=new NetworkConfig { NetworkTransport=transport, EnableSceneManagement=false };
            if (host && RequiresTicketAdmission)
            {
                bool configurationReady = TryLoadAdmissionServerConfiguration(out string configurationError);
                string securityError = null;
                bool transportReady = configurationReady && NetworkTransportSecurity.TryConfigureServer(transport, out securityError);
                if (!configurationReady || !transportReady)
                {
                    FailSessionStartup(true, configurationError ?? "не удалось настроить защищённый игровой транспорт");
                    Debug.LogError("Island 39: серверный допуск не включён: " + hostLoadFailure);
                    return;
                }
                net.NetworkConfig.ConnectionApproval = true;
                net.NetworkConfig.ClientConnectionBufferTimeout = AdmissionRequestTimeoutSeconds + 4;
                net.ConnectionApprovalCallback = ApproveGameConnection;
            }
            retryConnectionAt=NextReconnectAttempt(Time.unscaledTime);
            Connect(host);
        }

        [System.Serializable]
        private sealed class GameServerHeartbeatRequest
        {
            public int player_count;
            public string server_mode;
            public int game_port;
        }

        private const float ServerHeartbeatIntervalSeconds = 5f;

        internal static bool TrySerializeGameServerHeartbeat(int playerCount, int port, out byte[] payload)
        {
            payload = null;
            if (playerCount < 0 || playerCount > 64 || port < 1 || port > ushort.MaxValue) return false;
            payload = Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                new GameServerHeartbeatRequest { player_count = playerCount, server_mode = "dedicated", game_port = port }));
            return true;
        }

        internal static bool ShouldReportDedicatedHeartbeat(bool isServer, bool isListening, bool isHost) =>
            isServer && isListening && !isHost;

        // Dedicated servers have no connected local client. They still need to
        // advance authoritative world systems once their network lifecycle is
        // registered; LAN hosts and clients retain their existing eligibility.
        internal static bool CanRunSandboxTick(bool isServer, bool isConnectedClient) =>
            isServer || isConnectedClient;

        // A listening host is also a player. A dedicated StartServer process is
        // not, even if NGO includes its local server ID in ConnectedClientsIds.
        internal static int CountGameplayPlayers(System.Collections.Generic.IEnumerable<ulong> clientIds,
            bool isHost, ulong localClientId)
        {
            if (clientIds == null) return 0;
            int count = 0;
            foreach (ulong clientId in clientIds)
                if (isHost || clientId != localClientId) count++;
            return count;
        }

        internal static void CheckGameServerHeartbeatSerialization()
        {
            if (!CanRunSandboxTick(true, false) || !CanRunSandboxTick(true, true) ||
                !CanRunSandboxTick(false, true) || CanRunSandboxTick(false, false))
                throw new System.InvalidOperationException("Проверка игрового цикла Dedicated Server, LAN-хоста и клиента");

            if (CountGameplayPlayers(null, false, 0) != 0 ||
                CountGameplayPlayers(new ulong[0], false, 0) != 0 ||
                CountGameplayPlayers(new[] { 0UL }, false, 0) != 0 ||
                CountGameplayPlayers(new[] { 0UL, 7UL, 8UL }, false, 0) != 2 ||
                CountGameplayPlayers(new[] { 0UL, 7UL }, true, 0) != 2)
                throw new System.InvalidOperationException("Проверка количества игроков Dedicated Server и LAN-хоста");

            if (!ShouldReportDedicatedHeartbeat(true, true, false) ||
                ShouldReportDedicatedHeartbeat(true, true, true) ||
                ShouldReportDedicatedHeartbeat(true, false, false) ||
                ShouldReportDedicatedHeartbeat(false, true, false))
                throw new System.InvalidOperationException("Только Dedicated Server может публиковать статус острова");

            foreach (int count in new[] { 0, 1, 64 })
            {
                if (!TrySerializeGameServerHeartbeat(count, 7788, out byte[] payload))
                    throw new System.InvalidOperationException("Проверка диапазона heartbeat игрового сервера");
                var parsed = JsonUtility.FromJson<GameServerHeartbeatRequest>(Encoding.UTF8.GetString(payload));
                if (parsed == null || parsed.player_count != count || parsed.server_mode != "dedicated" ||
                    parsed.game_port != 7788)
                    throw new System.InvalidOperationException("Проверка JSON heartbeat игрового сервера");
            }
            if (TrySerializeGameServerHeartbeat(-1, 7777, out _) ||
                TrySerializeGameServerHeartbeat(65, 7777, out _) ||
                TrySerializeGameServerHeartbeat(0, 0, out _) ||
                TrySerializeGameServerHeartbeat(0, 65536, out _))
                throw new System.InvalidOperationException("Проверка границ heartbeat игрового сервера");
        }

        private void TickServerHeartbeat()
        {
            if (serverHeartbeatRoutine != null || !net ||
                !ShouldReportDedicatedHeartbeat(net.IsServer, net.IsListening, net.IsHost) ||
                string.IsNullOrEmpty(admissionApiBase) || string.IsNullOrEmpty(admissionServerKey)) return;
            serverHeartbeatRoutine = StartCoroutine(SendServerHeartbeats());
        }

        private System.Collections.IEnumerator SendServerHeartbeats()
        {
            string endpoint = admissionApiBase + "/internal/v2/game-server/island-39/heartbeat";
            float nextHeartbeatAt = Time.realtimeSinceStartup;
            while (net && ShouldReportDedicatedHeartbeat(net.IsServer, net.IsListening, net.IsHost) &&
                !string.IsNullOrEmpty(admissionServerKey))
            {
                int playerCount = CountGameplayPlayers(net.ConnectedClientsIds, net.IsHost, net.LocalClientId);
                if (!TrySerializeGameServerHeartbeat(playerCount, gamePort, out byte[] payload))
                {
                    Debug.LogWarning("Island 39: heartbeat пропущен — число игроков или UDP-порт вне диапазона API.");
                }
                else
                {
                    using (var request = new UnityWebRequest(endpoint, "PUT"))
                    {
                        LocalSession.TrustApiRequest(request);
                        request.uploadHandler = new UploadHandlerRaw(payload);
                        request.downloadHandler = new DownloadHandlerBuffer();
                        request.timeout = AdmissionRequestTimeoutSeconds;
                        request.SetRequestHeader("Content-Type", "application/json");
                        request.SetRequestHeader("X-Game-Server-Key", admissionServerKey);
                        yield return request.SendWebRequest();

                        if (request.result != UnityWebRequest.Result.Success)
                        {
                            // Never include request headers, response bodies, or server secrets in diagnostics.
                            Debug.LogWarning("Island 39: heartbeat не принят API (HTTP " +
                                request.responseCode + ", " + request.result + "). Каталог покажет остров офлайн, " +
                                "если heartbeat не восстановится.");
                        }
                    }
                }

                nextHeartbeatAt += ServerHeartbeatIntervalSeconds;
                float delay = nextHeartbeatAt - Time.realtimeSinceStartup;
                if (delay < 0f)
                {
                    nextHeartbeatAt = Time.realtimeSinceStartup;
                    delay = 0f;
                }
                yield return new WaitForSecondsRealtime(delay);
            }
            serverHeartbeatRoutine = null;
        }

        internal static bool TryResolveGamePort(string configured, string[] arguments, out ushort port)
        {
            port = DefaultGamePort;
            string value = configured;
            string argumentValue = null;
            if (arguments != null)
            {
                for (int i = 0; i < arguments.Length; i++)
                {
                    if (!string.Equals(arguments[i], "-island39ServerPort", System.StringComparison.Ordinal))
                        continue;
                    if (i + 1 >= arguments.Length || argumentValue != null) return false;
                    argumentValue = arguments[++i];
                }
            }

            if (argumentValue != null)
            {
                if (!string.IsNullOrEmpty(value) && value != argumentValue) return false;
                value = argumentValue;
            }

            if (string.IsNullOrEmpty(value)) return true;
            if (value.Length > 5) return false;
            int parsed = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char digit = value[i];
                if (digit < '0' || digit > '9') return false;
                parsed = parsed * 10 + digit - '0';
            }
            if (parsed < 1 || parsed > ushort.MaxValue) return false;
            port = (ushort)parsed;
            return true;
        }

#if UNITY_EDITOR
        internal static void CheckGamePortConfiguration()
        {
            if (!TryResolveGamePort(null, null, out var defaultPort) || defaultPort != 7777 ||
                !TryResolveGamePort("12345", null, out var configuredPort) || configuredPort != 12345 ||
                !TryResolveGamePort(null, new[] { "-batchmode", "-island39ServerPort", "65535" }, out var argumentPort) || argumentPort != 65535 ||
                TryResolveGamePort("7000", new[] { "-island39ServerPort", "7001" }, out _) ||
                TryResolveGamePort(null, new[] { "-island39ServerPort" }, out _) ||
                TryResolveGamePort("0", null, out _) || TryResolveGamePort("65536", null, out _) ||
                TryResolveGamePort("7x77", null, out _) || TryResolveGamePort("777777", null, out _))
                throw new System.InvalidOperationException("Проверка настройки игрового UDP-порта");
        }
#endif

        private static bool IsPrivateLanAddress(string value)
        {
            if (!System.Net.IPAddress.TryParse(value, out var address) ||
                address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) return false;
            byte[] b = address.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) ||
                (b[0] == 192 && b[1] == 168);
        }

        private void Connect(bool host)
        {
            var transport=net.GetComponent<UnityTransport>();
            string listen = Dedicated ? System.Environment.GetEnvironmentVariable("ISLAND39_BIND_IPV4") : "0.0.0.0";
            if (Dedicated && !IsPrivateLanAddress(listen))
            {
                FailSessionStartup(true, "Укажите локальный IPv4-адрес Mac в ISLAND39_BIND_IPV4.");
                return;
            }
            transport.SetConnectionData(Dedicated ? listen : (resolvedGameAddress ?? address),gamePort,listen);
            if (!host && RequireSecureGameTransport)
            {
                net.NetworkConfig.ConnectionApproval = true;
                if (!NetworkTransportSecurity.TryConfigureClient(transport, out string securityError))
                {
                    Debug.LogWarning(securityError);
                    clientStartupFailure = "Не удалось настроить защищённое подключение. Проверьте сертификат игры и повторите попытку.";
                    return;
                }
                if (!IsValidAdmissionTicket(RequestedAdmissionTicket))
                {
                    if (!ticketRefreshPending) StartCoroutine(RefreshAdmissionTicket());
                    return;
                }
                net.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(RequestedAdmissionTicket);
            }
            // Every retry gets a complete admission and initial-sync window.
            if(!host)
                clientStartupDeadline=ClientStartupDeadline(Time.unscaledTime);
            if (Dedicated && (!host || !net.NetworkConfig.ConnectionApproval || !transport.UseEncryption))
            {
                FailSessionStartup(true, "Обязательная защита сервера не включена.");
                return;
            }
            bool started = Dedicated ? net.StartServer() : host ? net.StartHost() : net.StartClient();
            if (!started)
            {
                FailSessionStartup(host, host
                    ? "не удалось запустить игровой сервер; проверьте порт и компоненты сцены"
                    : "не удалось начать подключение к игровому серверу; проверьте сеть и повторите попытку");
                Debug.LogError("LAN: " + (host ? hostLoadFailure : clientStartupFailure));
                return;
            }
            if(started)
            {
                void Register(string name, System.Action<ulong, FastBufferReader> receive)
                {
                    net.CustomMessagingManager.RegisterNamedMessageHandler(name, (sender, reader) =>
                    {
                        if (!host || (CanProcessHostMessages &&
                            (!RequiresTicketAdmission || IsWorldChangeSender(sender)))) receive(sender, reader);
                    });
                }
                Register("sandbox.pose",Receive);
                Register("sandbox.world",ReceiveWorld);
                Register("sandbox.delta",ReceiveDelta);
                Register("sandbox.doorDestroy1",ReceiveDoorDemolition);
                Register("sandbox.doorDestroyResult1",ReceiveDoorDemolitionResult);
                Register("sandbox.resources",ReceiveResources);
                Register("sandbox.resourceChanges",ReceiveResourceChanges);
                Register("sandbox.drops",ReceiveDrops);
                Register("sandbox.dropDelta",ReceiveDropDelta);
                Register("sandbox.stations",ReceiveStations);
                Register("sandbox.stationDelta",ReceiveStationDelta);
                Register("sandbox.raidFx",ReceiveRaid);
                Register("sandbox.raidDamage",ReceiveRaidDamage);
                Register("sandbox.vitals1",ReceiveVitalsState);
                Register("sandbox.respawn1",ReceiveRespawn);
                Register("sandbox.leave",ReceiveLeave);
                net.OnClientDisconnectCallback+=PeerDisconnected;
                Register("sandbox.melee",ReceiveMelee);
                Register("island.field1",ReceiveField);
                Register("sandbox.clock",ReceiveClock);
                Register("sandbox.initialSync",ReceiveInitialSync);
                Register("sandbox.teamState1",ReceiveTeamState);
                Register("sandbox.teamAccept1",ReceiveTeamAccept);
                Register("sandbox.teamDecline1",ReceiveTeamDecline);
                Register("sandbox.teamLeave1",ReceiveTeamLeave);
                Register("sandbox.boxHello1", ReceiveHello);
                Register("sandbox.boxChallenge1", ReceiveChallenge);
                Register("sandbox.boxProof1", ReceiveProof);
                Register("sandbox.boxVerified1", ReceiveVerified);
                Register("sandbox.boxTake1", (sender, reader) => ReceiveBoxRequest(sender, reader, false));
                Register("sandbox.furnaceTake1", (sender, reader) => ReceiveBoxRequest(sender, reader, false, ContainerRoute.Furnace));
                Register("sandbox.claimTake1", (sender, reader) => ReceiveBoxRequest(sender, reader, false, ContainerRoute.Claim));
                Register("sandbox.boxGrant1", (sender, reader) => ReceiveBoxGrant(sender, reader, false));
                Register("sandbox.furnaceGrant1", (sender, reader) => ReceiveBoxGrant(sender, reader, false, ContainerRoute.Furnace));
                Register("sandbox.claimGrant1", (sender, reader) => ReceiveBoxGrant(sender, reader, false, ContainerRoute.Claim));
                Register("sandbox.boxLock1", (sender, reader) => ReceiveStationRequest(sender, reader, StationCommand.BoxLock));
                Register("sandbox.claimLock1", (sender, reader) => ReceiveStationRequest(sender, reader, StationCommand.ClaimLock));
                Register("sandbox.claimPlace1", (sender, reader) => ReceiveStationRequest(sender, reader, StationCommand.ClaimPlace));
                Register("sandbox.boxLockResult1", (sender, reader) => ReceiveStationResult(sender, reader, StationCommand.BoxLock));
                Register("sandbox.claimLockResult1", (sender, reader) => ReceiveStationResult(sender, reader, StationCommand.ClaimLock));
                Register("sandbox.claimPlaced1", (sender, reader) => ReceiveStationResult(sender, reader, StationCommand.ClaimPlace));
                Register("sandbox.boxPut1", (sender, reader) => ReceiveBoxRequest(sender, reader, true));
                Register("sandbox.furnacePut1", (sender, reader) => ReceiveBoxRequest(sender, reader, true, ContainerRoute.Furnace));
                Register("sandbox.claimPut1", (sender, reader) => ReceiveBoxRequest(sender, reader, true, ContainerRoute.Claim));
                Register("sandbox.boxRefund1", (sender, reader) => ReceiveBoxGrant(sender, reader, true));
                Register("sandbox.furnaceRefund1", (sender, reader) => ReceiveBoxGrant(sender, reader, true, ContainerRoute.Furnace));
                Register("sandbox.claimRefund1", (sender, reader) => ReceiveBoxGrant(sender, reader, true, ContainerRoute.Claim));
                Register("sandbox.pickup3",ReceivePickup);
                Register("sandbox.pickupGrant3",ReceivePickupGrant);
                Register("sandbox.pickupSettle3",ReceivePickupReturn);
                Register("sandbox.pickupAck3",ReceivePickupAck);
                net.OnClientConnectedCallback+=ClientJoined;
                registered=true;
                if (Dedicated) Debug.Log("Island 39: запущен локальный сервер, UDP " + gamePort + ", допуск по билету.");
            }
        }

        [System.Serializable]
        private sealed class AdmissionTicketResponse { public string ticket, world_id; public int expires_in; }

        private System.Collections.IEnumerator RefreshAdmissionTicket()
        {
            ticketRefreshPending = true;
            if (!LocalSession.Active || !TryNormalizeAdmissionApi(LocalSession.Url, out string apiBase))
            {
                ticketRefreshPending = false;
                LocalSession.Clear();
                clientStartupFailure = "Сессия недоступна. Вернитесь в меню и войдите снова.";
                yield break;
            }

            using (var request = new UnityWebRequest(apiBase + "/v2/game-ticket", "POST"))
            {
                LocalSession.PreventRedirects(request);
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{}"));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = AdmissionRequestTimeoutSeconds;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", "Bearer " + LocalSession.Token);
                yield return request.SendWebRequest();

                AdmissionTicketResponse result = null;
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try { result = JsonUtility.FromJson<AdmissionTicketResponse>(request.downloadHandler.text); }
                    catch (System.Exception exception)
                    {
                        Debug.LogWarning("Не удалось прочитать ответ допуска при повторном подключении: " + exception.GetType().Name);
                    }
                }
                bool valid = request.result == UnityWebRequest.Result.Success && result != null &&
                    result.world_id == "Island 39" && result.expires_in > 0 && result.expires_in <= 45 &&
                    IsValidAdmissionTicket(result.ticket);
                ticketRefreshPending = false;
                if (!valid)
                {
                    if (request.responseCode == 401) LocalSession.Clear();
                    clientStartupFailure = request.responseCode == 401
                        ? "Сессия истекла. Вернитесь в меню и войдите снова."
                        : "Не удалось получить новый допуск. Проверьте сеть и повторите подключение.";
                    yield break;
                }

                RequestedAdmissionTicket = result.ticket;
            }
            Connect(false);
        }

        internal static bool IsValidAdmissionTicket(string ticket)
        {
            if (string.IsNullOrEmpty(ticket) || ticket.Length < 40 || ticket.Length > 128) return false;
            for (int i = 0; i < ticket.Length; i++)
            {
                char value = ticket[i];
                if (!((value >= 'a' && value <= 'z') || (value >= 'A' && value <= 'Z') ||
                      (value >= '0' && value <= '9') || value == '_' || value == '-')) return false;
            }
            return true;
        }

        private bool TryLoadAdmissionServerConfiguration(out string error)
        {
            error = null;
            string configuredUrl = System.Environment.GetEnvironmentVariable(AdmissionApiEnvironmentVariable);
            string secret = System.Environment.GetEnvironmentVariable(AdmissionServerKeyEnvironmentVariable);
            if (!TryNormalizeAdmissionApi(configuredUrl, out admissionApiBase) ||
                (Dedicated && !string.Equals(admissionApiBase, "https://" + NetworkTransportSecurity.ServerCommonName + ":8010",
                    System.StringComparison.OrdinalIgnoreCase)) ||
                string.IsNullOrEmpty(secret) || secret.Length < 32)
            {
                error = "не заданы безопасный HTTPS API URL и ключ игрового сервера (минимум 32 символа)";
                return false;
            }
            if (Dedicated && System.Environment.GetEnvironmentVariable("ISLAND39_LOCAL_HTTPS") == "1")
                admissionApiBase = LocalSession.MacServerOrigin;
            admissionServerKey = secret;
            return true;
        }

        private static bool TryNormalizeAdmissionApi(string value, out string normalized)
        {
            normalized = null;
            if (!System.Uri.TryCreate(value?.Trim(), System.UriKind.Absolute, out var uri) ||
                !string.Equals(uri.Scheme, System.Uri.UriSchemeHttps, System.StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo) ||
                !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment)) return false;
            normalized = uri.GetLeftPart(System.UriPartial.Path).TrimEnd('/');
            return !string.IsNullOrEmpty(normalized);
        }

#if UNITY_EDITOR
        internal static void CheckAdmissionTicketValidation()
        {
            string validTicket = new string('a', 43);
            if (!IsValidAdmissionTicket(validTicket) ||
                IsValidAdmissionTicket(new string('a', 39)) ||
                IsValidAdmissionTicket(new string('a', 129)) ||
                IsValidAdmissionTicket(new string('a', 40) + ".") ||
                IsValidAdmissionTicket(new string('я', 40)) ||
                !TryNormalizeAdmissionApi("https://api.example.test/base/", out string normalized) ||
                normalized != "https://api.example.test/base" ||
                TryNormalizeAdmissionApi("http://api.example.test", out _) ||
                TryNormalizeAdmissionApi("https://user:pass@api.example.test", out _) ||
                TryNormalizeAdmissionApi("https://api.example.test?token=x", out _) ||
                TryNormalizeAdmissionApi("https://api.example.test/#fragment", out _))
                throw new System.InvalidOperationException("Проверка безопасного допуска к игровому серверу");
        }
#endif

        [System.Serializable]
        private sealed class TicketConsumeRequest { public string ticket; }

        [System.Serializable]
        private sealed class TicketConsumeResponse { public string player_id, world_id; }

        private void ApproveGameConnection(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            response.Pending = true;
            if (!net || !net.IsListening || !registered || !CanProcessHostMessages ||
                authenticatedPlayers.Count >= 64 || request.Payload == null || request.Payload.Length <= 0 || request.Payload.Length > MaxAdmissionPayloadBytes)
            {
                FinishGameApproval(response, false, "Не удалось подтвердить допуск к острову.");
                return;
            }

            var payload = new byte[request.Payload.Length];
            for (int i = 0; i < payload.Length; i++)
                payload[i] = request.Payload[i];
            string ticket = Encoding.UTF8.GetString(payload);
            System.Array.Clear(payload, 0, payload.Length);
            if (!IsValidAdmissionTicket(ticket))
            {
                FinishGameApproval(response, false, "Допуск к острову недействителен или истёк.");
                return;
            }
            StartCoroutine(ConsumeGameTicket(request.ClientNetworkId, ticket, response));
        }

        private System.Collections.IEnumerator ConsumeGameTicket(ulong clientId, string ticket,
            NetworkManager.ConnectionApprovalResponse response)
        {
            var body = new TicketConsumeRequest { ticket = ticket };
            string json = JsonUtility.ToJson(body);
            using (var request = new UnityWebRequest(admissionApiBase + "/internal/v2/game-ticket/consume", "POST"))
            {
                LocalSession.TrustApiRequest(request);
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = AdmissionRequestTimeoutSeconds;
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("X-Game-Server-Key", admissionServerKey);
                yield return request.SendWebRequest();

                TicketConsumeResponse result = null;
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try { result = JsonUtility.FromJson<TicketConsumeResponse>(request.downloadHandler.text); }
                    catch (System.Exception exception)
                    {
                        Debug.LogWarning("Не удалось прочитать ответ проверки игрового допуска: " + exception.GetType().Name);
                    }
                }
                bool approved = request.result == UnityWebRequest.Result.Success && result != null &&
                    System.Guid.TryParse(result.player_id, out _) && result.world_id == "Island 39";
                if (approved && (!net || !net.IsListening || !registered || !CanProcessHostMessages ||
                    authenticatedPlayers.Count >= 64 || !TryBindAuthenticatedPlayer(clientId, result.player_id)))
                    approved = false;
                if (!approved && request.result == UnityWebRequest.Result.ConnectionError)
                    Debug.LogWarning("API проверки игрового допуска недоступен: " + request.error);
                FinishGameApproval(response, approved, approved ? null :
                    request.responseCode == 401 ? "Сессия или допуск истекли. Войдите снова." :
                    "Сервер не подтвердил допуск к острову. Повторите вход.");
            }
        }

        private static void FinishGameApproval(NetworkManager.ConnectionApprovalResponse response,
            bool approved, string reason)
        {
            if (response == null) return;
            response.Approved = approved;
            // Gameplay avatars are represented by the authenticated pose stream and
            // local visuals created in Receive. NGO player objects require a prefab
            // and would make admission depend on scene/player-host configuration.
            response.CreatePlayerObject = ShouldCreateNgoPlayerObject();
            response.Reason = approved ? string.Empty : reason;
            response.Pending = false;
        }

        internal static bool ShouldCreateNgoPlayerObject() => false;

#if UNITY_EDITOR
        internal static void CheckGameApprovalPlayerObjectPolicy()
        {
            if (ShouldCreateNgoPlayerObject())
                throw new System.InvalidOperationException("Допуск не должен создавать NGO PlayerObject: аватары строятся из авторизованных поз");
        }
#endif
        // sandbox.pose carries identity, transform, health, the selected quickbar
        // item and the equipped gear set (five slots), so peers show the same worn
        // gear and the host can apply armor to incoming melee/raid damage.
        private const int PoseBytes = sizeof(ulong) + 8 * sizeof(float) + sizeof(int) + GearCatalog.SlotCount * sizeof(int);
        private const float PoseInterval = .1f;
        private struct PoseSample
        {
            public Vector3 position;
            public Quaternion rotation;
            public float health;
            public int equipment;
            public int gearHead;
            public int gearBody;
            public int gearLegs;
            public int gearFeet;
            public int gearBackpack;

            public bool Validate()
            {
                float norm = Quaternion.Dot(rotation, rotation);
                if (!(norm >= .99f && norm <= 1.01f) ||
                    !(position.sqrMagnitude <= 20000f * 20000f) ||
                    float.IsNaN(health) || float.IsInfinity(health) || !ValidEquipment(equipment) ||
                    !ValidGearInSlot(gearHead, 0) || !ValidGearInSlot(gearBody, 1) ||
                    !ValidGearInSlot(gearLegs, 2) || !ValidGearInSlot(gearFeet, 3) ||
                    !ValidGearInSlot(gearBackpack, 4)) return false;
                rotation = rotation.normalized;
                health = Mathf.Clamp(health, 0, 100);
                return true;
            }

            public void Write(FastBufferWriter writer, ulong id)
            {
                writer.WriteValueSafe(id);
                writer.WriteValueSafe(position);
                writer.WriteValueSafe(rotation);
                writer.WriteValueSafe(health);
                writer.WriteValueSafe(equipment);
                writer.WriteValueSafe(gearHead);
                writer.WriteValueSafe(gearBody);
                writer.WriteValueSafe(gearLegs);
                writer.WriteValueSafe(gearFeet);
                writer.WriteValueSafe(gearBackpack);
            }

            public GearKind?[] GearSet() => new GearKind?[]
            {
                DecodeGear(gearHead, EquipSlot.Head),
                DecodeGear(gearBody, EquipSlot.Body),
                DecodeGear(gearLegs, EquipSlot.Legs),
                DecodeGear(gearFeet, EquipSlot.Feet),
                DecodeGear(gearBackpack, EquipSlot.Backpack)
            };
        }

        private readonly Dictionary<ulong, PoseSample> pendingPoses = new();

        private static bool TryReadPose(FastBufferReader reader, out ulong id, out PoseSample pose)
        {
            id = 0;
            pose = default;
            if (reader.Length - reader.Position != PoseBytes) return false;
            reader.ReadValueSafe(out id);
            reader.ReadValueSafe(out pose.position);
            reader.ReadValueSafe(out pose.rotation);
            reader.ReadValueSafe(out pose.health);
            reader.ReadValueSafe(out pose.equipment);
            reader.ReadValueSafe(out pose.gearHead);
            reader.ReadValueSafe(out pose.gearBody);
            reader.ReadValueSafe(out pose.gearLegs);
            reader.ReadValueSafe(out pose.gearFeet);
            reader.ReadValueSafe(out pose.gearBackpack);
            return pose.Validate();
        }

        private static bool ValidEquipment(int value) => value == -1 ||
            (value >= (int)ResourceKind.Wood && value <= (int)ResourceKind.Harpoon);

        // The equipped gear set (five slots matching GearCatalog.SlotCount). A
        // slot carries -1 (empty) or a GearKind that belongs to that slot; the
        // shared Encode/Decode keep the runtime and the R34 check in lockstep.
        private static bool ValidGearInSlot(int value, int slot) =>
            slot >= 0 && slot < GearCatalog.SlotCount && (value == -1 ||
                (value >= 0 && System.Enum.IsDefined(typeof(GearKind), value) &&
                 GearCatalog.FitsSlot((GearKind)value, (EquipSlot)slot)));

        internal static GearKind? DecodeGear(int value, EquipSlot slot) =>
            value != -1 && ValidGearInSlot(value, (int)slot) ? (GearKind)value : (GearKind?)null;

        internal static int EncodeGear(GearKind? kind) => kind.HasValue ? (int)kind.Value : -1;

        // Build the remote avatar once per peer: a named GameObject carrying the
        // procedural humanoid body (R31) and the carried-item view. Shared by the
        // runtime and the R33 appearance check so they cannot drift apart.
        internal static GameObject CreatePeerAvatar(ulong id, Vector3 position, Quaternion rotation)
        {
            var avatar = new GameObject("Игрок " + id);
            avatar.transform.SetPositionAndRotation(position + Vector3.up, rotation);
            var body = avatar.AddComponent<CharacterBody>();
            body.Build();
            avatar.AddComponent<PeerItemView>();
            return avatar;
        }

        // The pose carries the selected quickbar item as an int; empty and invalid
        // values mean no carried item.
        internal static ResourceKind? EquipmentToKind(int equipment) =>
            equipment >= 0 && ValidEquipment(equipment) ? (ResourceKind)equipment : (ResourceKind?)null;

        private void Receive(ulong sender, FastBufferReader reader)
        {
            if (net.IsServer ? !net.ConnectedClients.ContainsKey(sender) :
                !net.IsConnectedClient || sender != NetworkManager.ServerClientId) return;
            if (!AcceptPose(reader, net.IsServer, sender, net.LocalClientId, Time.unscaledTimeAsDouble, out var id, out var pose)) return;
            var position = pose.position;
            var rotation = pose.rotation;
            if(!peers.TryGetValue(id,out var avatar))
            {
                avatar = CreatePeerAvatar(id, position, rotation);
                peers[id] = avatar;
            }
            peerPositions[id]=position+Vector3.up;peerRotations[id]=rotation;
            peerHealth[id] = MergePeerHealth(peerHealth.TryGetValue(id, out float acceptedHealth), acceptedHealth, pose.health);
            peerEquipment[id] = pose.equipment;
            var gearSet = pose.GearSet();
            peerGear[id] = gearSet;
            var body = avatar.GetComponent<CharacterBody>();
            if (body) body.SetGear(gearSet);
            var itemView = avatar.GetComponent<PeerItemView>();
            if (itemView) itemView.SetItem(EquipmentToKind(pose.equipment));
        }

        // Client poses may report damage, but they must never restore health after
        // the host has accepted combat damage. Restoration belongs to an explicit
        // server-approved respawn path, not to an unreliable pose packet.
        private static float MergePeerHealth(bool hasAcceptedHealth, float acceptedHealth, float reportedHealth) =>
            hasAcceptedHealth ? Mathf.Min(acceptedHealth, reportedHealth) : reportedHealth;

#if UNITY_EDITOR
        internal static void CheckPeerHealthMerge()
        {
            if (MergePeerHealth(false, 0, 100) != 100 ||
                MergePeerHealth(true, 85, 100) != 85 ||
                MergePeerHealth(true, 85, 70) != 70 ||
                MergePeerHealth(true, 0, 100) != 0)
                throw new System.InvalidOperationException("Позы клиента не должны восстанавливать здоровье, принятое хостом");
            if (!ValidEquipment(-1) || !ValidEquipment((int)ResourceKind.StoneAxe) ||
                !ValidEquipment((int)ResourceKind.CookedBerries) || ValidEquipment(-2) ||
                !ValidEquipment((int)ResourceKind.Harpoon) || ValidEquipment((int)ResourceKind.Harpoon + 1))
                throw new System.InvalidOperationException("Сетевой снимок экипировки содержит недопустимый предмет");
        }

        // Appearance and display of other players: one named avatar per peer with
        // the humanoid body and the carried-item view, placed at the pose, plus the
        // shared map/status labels. This is the deterministic core of R33 that runs
        // without a live transport; the actual second device still needs Play Mode.
        internal static void CheckPeerAppearance()
        {
            var position = new Vector3(120f, 0f, 80f);
            var rotation = Quaternion.Euler(0f, 90f, 0f);
            var avatar = CreatePeerAvatar(3, position, rotation);
            try
            {
                if (avatar.name != "Игрок 3")
                    throw new System.InvalidOperationException("Аватар игрока имеет неверное имя: " + avatar.name);
                if (!avatar.GetComponent<CharacterBody>() || !avatar.GetComponent<PeerItemView>())
                    throw new System.InvalidOperationException("Аватар игрока не содержит тело и переносимый предмет");
                if ((avatar.transform.position - (position + Vector3.up)).sqrMagnitude > .0001f ||
                    Quaternion.Angle(avatar.transform.rotation, rotation) > .0001f)
                    throw new System.InvalidOperationException("Аватар игрока не помещён в сетевую позу");
                if (avatar.transform.childCount != 7)
                    throw new System.InvalidOperationException("Тело аватара игрока не построено: " + avatar.transform.childCount + " частей");

                // The selected quickbar item maps through EquipmentToKind; empty
                // (-1) and invalid values mean no carried item.
                if (EquipmentToKind(-1) != null || EquipmentToKind(-2) != null ||
                    EquipmentToKind((int)ResourceKind.StoneAxe) != ResourceKind.StoneAxe ||
                    EquipmentToKind((int)ResourceKind.WoodenSpear) != ResourceKind.WoodenSpear)
                    throw new System.InvalidOperationException("Неверное сопоставление переносимого предмета игрока");

                // Display labels shared by the map marker and the status panel.
                if (PeerMapLabel(3, "А4") != "Игрок 3 • А4" ||
                    PeerMapLabel(4, "Ж7") != "Игрок 4 • Ж7")
                    throw new System.InvalidOperationException("Неверная подпись игрока на карте");
                if (PeerStatusLabel(3, "А4", 12.4f, "62") != "Игрок 3: А4 • 12 м • 62 ОЗ" ||
                    PeerStatusLabel(4, "Ж7", 3f, "30") != "Игрок 4: Ж7 • 3 м • 30 ОЗ" ||
                    PeerStatusLabel(5, "—", 0f, "—") != "Игрок 5: — • 0 м • — ОЗ")
                    throw new System.InvalidOperationException("Неверная строка статуса игрока");
            }
            finally { Object.DestroyImmediate(avatar); }
        }

        // Two or more players at once: resource respawn stays clear of every
        // present player, and one player leaving never disturbs another's
        // position, health or equipment. This is the deterministic core of the
        // "two users play together" path that runs without a live transport.
        internal static void CheckMultiplayerPresence()
        {
            var root = new GameObject("Проверка совместной игры двух игроков");
            var network = root.AddComponent<SandboxNetwork>();
            try
            {
                var first = new Vector3(100f, 0f, 100f);
                var second = new Vector3(40f, 0f, 40f);
                network.peerPositions[1] = first;
                network.peerPositions[2] = second;
                const float radius = 15f;
                if (!network.HasPeerNear(first + Vector3.right * 14.9f, radius) ||
                    !network.HasPeerNear(second + Vector3.right * 14.9f, radius) ||
                    network.HasPeerNear(new Vector3(-100f, 0f, -100f), radius))
                    throw new System.InvalidOperationException("Возрождение ресурса должно учитывать каждого из нескольких игроков");

                network.peerHealth[1] = 62f;
                network.peerHealth[2] = 30f;
                network.peerEquipment[1] = (int)ResourceKind.StoneAxe;
                network.peerEquipment[2] = (int)ResourceKind.WoodenSpear;
                network.RemovePeer(1);
                if (network.peerPositions.ContainsKey(1) || network.peerHealth.ContainsKey(1) ||
                    network.peerEquipment.ContainsKey(1) ||
                    !network.peerPositions.ContainsKey(2) || network.peerHealth[2] != 30f ||
                    network.peerEquipment[2] != (int)ResourceKind.WoodenSpear)
                    throw new System.InvalidOperationException("Выход одного игрока не должен затрагивать состояние других");
            }
            finally { DestroyImmediate(root); }
        }

        // Movement, state and equipment sync (R34): the pose carries the equipped
        // gear set, the host applies each peer's armor to incoming damage, and the
        // peer avatar renders the synchronized set. This is the deterministic core
        // that runs without a live transport; the actual two-device session still
        // needs Play Mode.
        internal static void CheckEquipmentSync()
        {
            // Encode/decode and slot validation of the synchronized gear set.
            if (EncodeGear(null) != -1 || EncodeGear(GearKind.ClothCap) != (int)GearKind.ClothCap ||
                EncodeGear(GearKind.HikingPack) != (int)GearKind.HikingPack)
                throw new System.InvalidOperationException("Неверное кодирование экипировки в сетевой позе");
            if (!ValidGearInSlot(-1, 0) || !ValidGearInSlot((int)GearKind.ClothCap, 0) ||
                !ValidGearInSlot((int)GearKind.HikingPack, 4) ||
                ValidGearInSlot((int)GearKind.ClothCap, 1) || ValidGearInSlot((int)GearKind.SmallPack, 0) ||
                ValidGearInSlot(-2, 0) || ValidGearInSlot(0, -1) || ValidGearInSlot(0, 5) ||
                ValidGearInSlot((int)GearKind.HikingPack + 1, 4))
                throw new System.InvalidOperationException("Неверная проверка слота экипировки в сетевой позе");
            if (DecodeGear(-1, EquipSlot.Head) != null ||
                DecodeGear((int)GearKind.ClothCap, EquipSlot.Head) != GearKind.ClothCap ||
                DecodeGear((int)GearKind.ClothCap, EquipSlot.Body) != null ||
                DecodeGear((int)GearKind.HikingPack, EquipSlot.Backpack) != GearKind.HikingPack)
                throw new System.InvalidOperationException("Неверное декодирование экипировки из сетевой позы");

            // Full pose round-trip: position, rotation, health, the selected item
            // and the equipped set survive encode/decode without drift.
            using (var writer = new FastBufferWriter(PoseBytes + 1, Allocator.Temp))
            {
                var sample = new PoseSample
                {
                    position = new Vector3(120f, 2f, 80f),
                    rotation = Quaternion.Euler(0f, 90f, 0f),
                    health = 80f,
                    equipment = (int)ResourceKind.WoodenSpear,
                    gearHead = (int)GearKind.ClothCap,
                    gearBody = (int)GearKind.ClothJacket,
                    gearLegs = (int)GearKind.ClothPants,
                    gearFeet = (int)GearKind.ClothBoots,
                    gearBackpack = (int)GearKind.HikingPack
                };
                sample.Write(writer, 7);
                if (writer.Length != PoseBytes)
                    throw new System.InvalidOperationException("Изменился формат позы LAN с экипировкой");
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                if (!TryReadPose(reader, out var id, out var decoded) || id != 7 ||
                    decoded.position != sample.position || decoded.health != 80f ||
                    decoded.equipment != (int)ResourceKind.WoodenSpear ||
                    Mathf.Abs(Quaternion.Dot(decoded.rotation, sample.rotation.normalized) - 1f) > .00001f)
                    throw new System.InvalidOperationException("Поза с экипировкой не прошла чтение");
                var set = decoded.GearSet();
                if (set.Length != GearCatalog.SlotCount ||
                    set[(int)EquipSlot.Head] != GearKind.ClothCap ||
                    set[(int)EquipSlot.Body] != GearKind.ClothJacket ||
                    set[(int)EquipSlot.Legs] != GearKind.ClothPants ||
                    set[(int)EquipSlot.Feet] != GearKind.ClothBoots ||
                    set[(int)EquipSlot.Backpack] != GearKind.HikingPack)
                    throw new System.InvalidOperationException("Набор экипировки не восстановился из позы");
            }

            // Armor rating of the four armor pieces (2 + 4 + 3 + 2 = 11); an empty
            // or absent set contributes nothing.
            var fullSet = new GearKind?[] { GearKind.ClothCap, GearKind.ClothJacket, GearKind.ClothPants, GearKind.ClothBoots, GearKind.HikingPack };
            if (GearCatalog.ArmorRatingOf(fullSet) != 11 ||
                GearCatalog.ArmorRatingOf(null) != 0 ||
                GearCatalog.ArmorRatingOf(new GearKind?[GearCatalog.SlotCount]) != 0)
                throw new System.InvalidOperationException("Неверный суммарный показатель брони набора");

            // Armor reduces incoming damage to zero but never below, and rejects
            // non-finite or non-positive damage.
            if (Mathf.Abs(ReduceDamageByArmor(15f, 11) - 4f) > .001f ||
                Mathf.Abs(ReduceDamageByArmor(3f, 11)) > .001f ||
                Mathf.Abs(ReduceDamageByArmor(0f, 11)) > .001f ||
                ReduceDamageByArmor(float.NaN, 11) != 0f ||
                ReduceDamageByArmor(float.PositiveInfinity, 11) != 0f ||
                ReduceDamageByArmor(-5f, 11) != 0f)
                throw new System.InvalidOperationException("Неверное снижение урона бронёй");

            // The synchronized set renders on the peer avatar and is fully removed
            // when unequipped (15 body parts + 5 gear = 20 renderers).
            var avatar = CreatePeerAvatar(9, new Vector3(10f, 0f, 10f), Quaternion.identity);
            try
            {
                var body = avatar.GetComponent<CharacterBody>();
                if (!body)
                    throw new System.InvalidOperationException("Аватар не содержит тело для экипировки");
                if (avatar.GetComponentsInChildren<Renderer>(true).Length != 15)
                    throw new System.InvalidOperationException("Тело аватара построено не полностью");
                body.SetGear(fullSet);
                if (avatar.GetComponentsInChildren<Renderer>(true).Length != 20)
                    throw new System.InvalidOperationException("Экипировка peer не отобразилась на аватаре");
                body.SetGear(null);
                if (avatar.GetComponentsInChildren<Renderer>(true).Length != 15)
                    throw new System.InvalidOperationException("Снятие экипировки peer оставило модели");
            }
            finally { Object.DestroyImmediate(avatar); }
        }

        // Resources, buildings and containers agree on a single authoritative
        // world snapshot: a LAN client tracks the four world components
        // (buildings, resources, drops, stations) with distinct initial-sync bits
        // and never acts until it holds every authoritative snapshot. Each
        // component owns exactly one bit, accepting one clears only that bit, and
        // a reconnect clears all four at once. This is the deterministic core of
        // R35 that runs without a live transport; the actual two-device
        // convergence of the world still needs Play Mode on the Mac and devices.
        internal static void CheckWorldStateConsistency()
        {
            const byte worldBit = 1, resourcesBit = 2, dropsBit = 4, stationsBit = 8;
            if (AllInitialState != 0x0F || (worldBit | resourcesBit | dropsBit | stationsBit) != AllInitialState)
                throw new System.InvalidOperationException(
                    "Согласование мира LAN должно покрывать постройки, ресурсы, предметы и станции отдельными битами");

            var root = new GameObject("Проверка согласованности мира LAN");
            var network = root.AddComponent<SandboxNetwork>();
            try
            {
                // A fresh client needs every authoritative component before acting.
                network.worldReady = false;
                network.baseline = null;
                network.resourceBaseline = null;
                network.dropBaseline = null;
                network.stationBaseline = null;
                if (network.MissingInitialState() != AllInitialState)
                    throw new System.InvalidOperationException("Новый клиент LAN должен запросить все четыре снимка мира");

                // Every combination of available/missing components maps to an
                // exact mask, so a partial world is never mistaken for a complete one.
                for (int mask = 0; mask <= AllInitialState; mask++)
                {
                    network.worldReady = (mask & worldBit) == 0;
                    network.resourceBaseline = (mask & resourcesBit) == 0 ? null : "{}";
                    network.dropBaseline = (mask & dropsBit) == 0 ? null : "{}";
                    network.stationBaseline = (mask & stationsBit) == 0 ? null : "{}";
                    if (network.MissingInitialState() != mask)
                        throw new System.InvalidOperationException("Маска согласования мира LAN не отражает недостающие компоненты");
                }

                // Accepting one component clears exactly its own bit, never another's.
                network.worldReady = true;
                network.resourceBaseline = null;
                network.dropBaseline = null;
                network.stationBaseline = null;
                if (network.MissingInitialState() != (resourcesBit | dropsBit | stationsBit))
                    throw new System.InvalidOperationException("Снимок построек LAN закрыл чужой бит согласования");
                network.resourceBaseline = "{}";
                if (network.MissingInitialState() != (dropsBit | stationsBit))
                    throw new System.InvalidOperationException("Снимок ресурсов LAN закрыл чужой бит согласования");

                // A reconnect clears every component at once; no stale snapshot survives.
                network.ResetClientSync();
                if (network.MissingInitialState() != AllInitialState || network.worldReady ||
                    network.baseline != null || network.resourceBaseline != null ||
                    network.dropBaseline != null || network.stationBaseline != null)
                    throw new System.InvalidOperationException("Переподключение LAN сохранило старый снимок мира");
            }
            finally { DestroyImmediate(root); }
        }

        // Invitations, cooperative connection and group markers (R37): the host
        // owns a tier-capped roster, guests receive it and render teammates with
        // a dedicated label and colour. The pure roster/invite lifecycle lives in
        // PlayerTeam.CheckTeamContract; this verifies the wire snapshot and the
        // marker formatting without a live transport.
        internal static void CheckTeamInvites()
        {
            PlayerTeam.CheckTeamContract();

            // Marker labels and colour are distinct from plain peer labels.
            if (TeamMapLabel(3, "А4") != "Соратник 3 • А4" ||
                TeamMapLabel(4, "Ж7") != "Соратник 4 • Ж7")
                throw new System.InvalidOperationException("Неверная подпись соратника на карте");
            if (TeamStatusLabel(3, "А4", 12.4f, "62") != "Соратник 3: А4 • 12 м • 62 ОЗ" ||
                TeamStatusLabel(4, "Ж7", 3f, "30") != "Соратник 4: Ж7 • 3 м • 30 ОЗ")
                throw new System.InvalidOperationException("Неверная строка статуса соратника");
            if (IslandTheme.Team == Color.green || IslandTheme.Team == Color.yellow)
                throw new System.InvalidOperationException("Цвет соратника должен отличаться от чужих игроков и вас");

            // The roster snapshot survives a write/read round-trip exactly.
            var roster = TeamRoster.Create("0", DefaultTeamMode);
            if (roster == null || !roster.AddMember("3") || !roster.AddMember("5"))
                throw new System.InvalidOperationException("Не удалось собрать команду для снимка");
            using (var writer = new FastBufferWriter(TeamStateCapacityBytes, Allocator.Temp))
            {
                WriteTeam(writer, roster);
                using var reader = new FastBufferReader(writer, Allocator.Temp);
                if (!TryReadTeamState(reader, out var decoded) || decoded == null ||
                    decoded.Mode != DefaultTeamMode || decoded.Leader != "0" ||
                    decoded.Count != 3 || !decoded.IsMember("0") || !decoded.IsMember("3") ||
                    !decoded.IsMember("5") || !decoded.IsValid())
                    throw new System.InvalidOperationException("Снимок команды не прошёл кодирование/декодирование");
            }

            // Reject malformed snapshots without throwing: count says two members
            // but only one is present, so the length check must reject it.
            using (var bad = new FastBufferWriter(sizeof(int) + sizeof(ulong) + sizeof(int) + sizeof(ulong), Allocator.Temp))
            {
                bad.WriteValueSafe((int)DefaultTeamMode);
                bad.WriteValueSafe(0UL);
                bad.WriteValueSafe(2);
                bad.WriteValueSafe(0UL);
                using var reader = new FastBufferReader(bad, Allocator.Temp);
                if (TryReadTeamState(reader, out _))
                    throw new System.InvalidOperationException("Снимок команды с неверной длиной принят");
            }

            // Teammate detection uses the roster, not the transport.
            var root = new GameObject("Проверка командных меток");
            var network = root.AddComponent<SandboxNetwork>();
            try
            {
                network.team = TeamRoster.Create("0", DefaultTeamMode);
                network.team.AddMember("3");
                if (!network.IsTeammate(0) || !network.IsTeammate(3) || network.IsTeammate(9) ||
                    network.IsTeammate(ulong.MaxValue))
                    throw new System.InvalidOperationException("Определение соратника не совпало с составом");
                network.team = null;
                if (network.IsTeammate(3))
                    throw new System.InvalidOperationException("Без команды соратников быть не должно");
            }
            finally { DestroyImmediate(root); }
        }

        // Simultaneous actions of several players (R38): the host serializes every
        // overlapping request so no two players duplicate or lose an item. Each
        // player holds an independent action budget, at most one in-flight
        // transaction per endpoint (retrying the same one is accepted), repeated
        // melee hits are spaced by a per-player cooldown, and combat receipts stay
        // monotonic under concurrent damage. This is the deterministic core that
        // runs without a live transport; actual simultaneous play on two or more
        // devices still needs Play Mode.
        internal static void CheckSimultaneousActions()
        {
            // One in-flight transaction per player per endpoint. An empty binding
            // accepts any owner; a matching owner is a retry of the same
            // transaction; a different owner is a second, conflicting transaction
            // on the same endpoint and is rejected. Two players are independent.
            var owners = new Dictionary<ulong, ulong>();
            if (!EndpointOwnerMatches(owners, 1, 100) || !EndpointOwnerMatches(owners, 1, 200))
                throw new System.InvalidOperationException("Первый запрос игрока на конечную точку не принят");
            owners[1] = 100;
            if (!EndpointOwnerMatches(owners, 1, 100))
                throw new System.InvalidOperationException("Повтор той же операции игрока отклонён");
            if (EndpointOwnerMatches(owners, 1, 200))
                throw new System.InvalidOperationException("Принята вторая одновременная операция игрока на той же конечной точке");
            if (!EndpointOwnerMatches(owners, 2, 300))
                throw new System.InvalidOperationException("Операция второго игрока ошибочно зависит от первого");

            // Per-player action budgets are independent: two players acting at the
            // same instant each spend their own burst, and one player's exhaustion
            // never starves another, while a third player gets a fresh budget.
            var budgets = new Dictionary<ulong, MessageBudget>();
            for (int i = 0; i < StationCommandBurst; i++)
            {
                if (!SpendToken(budgets, 1, 0, StationCommandBurst, StationCommandsPerSecond) ||
                    !SpendToken(budgets, 2, 0, StationCommandBurst, StationCommandsPerSecond))
                    throw new System.InvalidOperationException("Игроки не получают независимый лимит одновременных действий");
            }
            if (SpendToken(budgets, 1, 0, StationCommandBurst, StationCommandsPerSecond) ||
                SpendToken(budgets, 2, 0, StationCommandBurst, StationCommandsPerSecond))
                throw new System.InvalidOperationException("Превышен индивидуальный лимит одновременных действий игрока");
            if (budgets.Count != 2 || !SpendToken(budgets, 3, 0, StationCommandBurst, StationCommandsPerSecond))
                throw new System.InvalidOperationException("Третий игрок не получает собственный лимит действий");

            // Repeated melee hits from one player are spaced by the per-player
            // cooldown; a second player is never blocked by it.
            if (!MeleeOnCooldown(10f, 9.5f) || MeleeOnCooldown(10f, 10f) || MeleeOnCooldown(10f, 10.001f))
                throw new System.InvalidOperationException("Неверный интервал повторного удара игрока");
            if (MeleeCooldownSeconds <= 0f)
                throw new System.InvalidOperationException("Не задан интервал повторного удара игрока");

            // Concurrent combat receipts stay monotonic: a newer sequence wins, an
            // older receipt is ignored, and health never rises from a later hit.
            if (!IsNewCombatReceipt(3, 1) || IsNewCombatReceipt(1, 3) || IsNewCombatReceipt(2, 2) ||
                !IsExpectedCombatHealth(100, 80) || !IsExpectedCombatHealth(80, 60) || IsExpectedCombatHealth(60, 80))
                throw new System.InvalidOperationException("Одновременный боевой урон нарушает монотонность здоровья");
        }

        // Long-duration network test with several players (R40): a session that
        // runs for a long time with many players must not accumulate state or
        // permanently throttle anyone. The deterministic core asserts that action
        // budgets replenish and clamp to their burst over arbitrarily long idle
        // (never starving a player, never granting unbounded credit), that host
        // bookkeeping stays bounded by the number of connected peers across join/
        // leave churn (nothing leaks over time), that a long chain of combat
        // receipts stays monotonic and bounded, and that many pose samples
        // round-trip exactly with health clamped and transforms validated. The
        // actual soak run (several devices, hours of play, memory/CPU/network
        // observation) still needs Play Mode on the Mac and devices.
        internal static void CheckLongSessionStability()
        {
            // (a) Budgets replenish and clamp to the burst over long idle time.
            //     A hammering player is throttled, a patient player is never
            //     permanently starved, and no amount of idle grants extra credit.
            (int burst, double rate, string label)[] families =
            {
                (PoseBurst, PosesPerSecond, "поз"),
                (MeleeBurst, MeleesPerSecond, "ближнего боя"),
                (RaidBurst, RaidsPerSecond, "взрывов"),
                (PickupBurst, PickupMessagesPerSecond, "подбора"),
                (StationCommandBurst, StationCommandsPerSecond, "контейнеров и станций"),
                (TeamCommandBurst, TeamCommandsPerSecond, "команд"),
            };
            foreach (var family in families)
            {
                var budgets = new Dictionary<ulong, MessageBudget>();
                for (int i = 0; i < family.burst; i++)
                    if (!SpendToken(budgets, 1, 0, family.burst, family.rate))
                        throw new System.InvalidOperationException("Лимит " + family.label + " исчерпан преждевременно");
                if (SpendToken(budgets, 1, 0, family.burst, family.rate))
                    throw new System.InvalidOperationException("Лимит " + family.label + " пропустил сверхлимитную попытку");
                // A one-hour idle refills exactly the burst, never unbounded credit.
                for (int i = 0; i < family.burst; i++)
                    if (!SpendToken(budgets, 1, 3600d, family.burst, family.rate))
                        throw new System.InvalidOperationException("После долгого простоя лимит " + family.label + " не восстановился");
                if (SpendToken(budgets, 1, 3600d, family.burst, family.rate))
                    throw new System.InvalidOperationException("Долгий простой накопил неограниченный запас " + family.label);
                // A second player keeps an independent budget over the same window.
                if (!SpendToken(budgets, 2, 3600d, family.burst, family.rate))
                    throw new System.InvalidOperationException("Второй игрок не получил независимый лимит " + family.label);
            }

            // (b) Host bookkeeping stays bounded by connected peers across churn:
            //     many players join and leave over a long session and each leave
            //     releases every per-peer dictionary, so nothing accumulates.
            var root = new GameObject("Проверка длительной сетевой сессии");
            var network = root.AddComponent<SandboxNetwork>();
            try
            {
                const int peerCount = 16;
                for (int cycle = 0; cycle < 4; cycle++)
                {
                    for (ulong id = 1; id <= peerCount; id++)
                    {
                        network.peerPositions[id] = new Vector3((float)id, 0f, (float)id);
                        network.peerRotations[id] = Quaternion.identity;
                        network.peerHealth[id] = 100f;
                        network.peerEquipment[id] = (int)ResourceKind.StoneAxe;
                        network.peerGear[id] = new GearKind?[GearCatalog.SlotCount];
                        network.pendingPoses[id] = default;
                        network.poseBudgets[id] = new MessageBudget { updatedAt = 1d, available = 0d };
                        network.meleeBudgets[id] = new MessageBudget { updatedAt = 1d, available = 0d };
                        network.raidBudgets[id] = new MessageBudget { updatedAt = 1d, available = 0d };
                        network.pickupBudgets[id] = new MessageBudget { updatedAt = 1d, available = 0d };
                        network.stationCommandBudgets[id] = new MessageBudget { updatedAt = 1d, available = 0d };
                        network.teamBudgets[id] = new MessageBudget { updatedAt = 1d, available = 0d };
                        network.nextMelee[id] = 5f;
                        network.nextCombatReceipt[id] = 1;
                        network.pickupOwners[id] = 9;
                        network.boxOwners[id] = 9;
                        network.furnaceOwners[id] = 9;
                        network.depositOwners[id] = 9;
                        network.fuelOwners[id] = 9;
                        network.claimOwners[id] = 9;
                        network.claimPutOwners[id] = 9;
                        network.placementJournals[id] = 3;
                        network.claimLockJournals[id] = 2;
                        network.lockJournals[id] = 4;
                        network.initialSyncDeadlines[id] = 123d;
                        network.peerRespawnRequests[id] = 456d;
                        network.doorDestroySequences[id] = 1;
                        network.doorDestroyKeys[id] = "k";
                        network.doorDestroyBudgets[id] = new MessageBudget { updatedAt = 1d, available = 0d };
                    }
                    for (ulong id = 1; id <= peerCount; id++)
                        network.RemovePeer(id);
                    if (!network.AllPeerBookkeepingReleased())
                        throw new System.InvalidOperationException("Смена игроков за длительную сессию оставила состояние peer");
                }
            }
            finally { Object.DestroyImmediate(root); }

            // (c) A long chain of authoritative combat receipts stays monotonic
            //     and bounded in [0, 100]: health never rises and reaches zero
            //     without going negative.
            float health = 100f;
            ulong receipt = 0;
            while (health > 0f)
            {
                float next = Mathf.Max(0f, health - 1f);
                if (!IsNewCombatReceipt(receipt + 1, receipt) ||
                    !IsExpectedCombatHealth(health, next) || !IsNewCombatHealth(health, next))
                    throw new System.InvalidOperationException("Длинная цепочка боевого урона нарушила монотонность здоровья");
                health = next;
                receipt++;
            }
            if (health != 0f || IsExpectedCombatHealth(0f, -1f) || IsNewCombatHealth(0f, -1f))
                throw new System.InvalidOperationException("Здоровье ушло в минус после длительной цепочки урона");

            // (d) Many pose samples round-trip exactly: health clamps to [0, 100],
            //     positions stay finite, rotations normalize, and no sample drifts.
            for (int i = 0; i < 256; i++)
            {
                var sample = new PoseSample
                {
                    position = new Vector3(i % 101, (i % 17) - 8, -i),
                    rotation = Quaternion.Euler(i * 1.37f, 0f, i * 0.5f),
                    health = (i % 13) * 10f - 20f,
                    equipment = i % 2 == 0 ? (int)ResourceKind.StoneAxe : -1,
                    gearHead = i % 3 == 0 ? (int)GearKind.ClothCap : -1,
                    gearBody = -1,
                    gearLegs = -1,
                    gearFeet = -1,
                    gearBackpack = -1
                };
                using (var writer = new FastBufferWriter(PoseBytes, Allocator.Temp))
                {
                    sample.Write(writer, (ulong)(i + 1));
                    if (writer.Length != PoseBytes)
                        throw new System.InvalidOperationException("Изменился формат позы LAN при длительной проверке");
                    using var reader = new FastBufferReader(writer, Allocator.Temp);
                    if (!TryReadPose(reader, out var id, out var decoded) || id != (ulong)(i + 1) ||
                        decoded.position != sample.position ||
                        decoded.health != Mathf.Clamp(sample.health, 0f, 100f) ||
                        decoded.equipment != sample.equipment ||
                        Mathf.Abs(Quaternion.Dot(decoded.rotation, sample.rotation.normalized) - 1f) > .00001f)
                        throw new System.InvalidOperationException("Поза LAN дрейфует в длинной последовательности сэмплов");
                }
            }
        }

        private bool AllPeerBookkeepingReleased() =>
            pendingPoses.Count == 0 && poseBudgets.Count == 0 && meleeBudgets.Count == 0 &&
            raidBudgets.Count == 0 && pickupBudgets.Count == 0 && stationCommandBudgets.Count == 0 &&
            teamBudgets.Count == 0 && doorDestroyBudgets.Count == 0 &&
            pickupOwners.Count == 0 && boxOwners.Count == 0 && furnaceOwners.Count == 0 &&
            depositOwners.Count == 0 && fuelOwners.Count == 0 && claimOwners.Count == 0 &&
            claimPutOwners.Count == 0 && placementJournals.Count == 0 &&
            claimLockJournals.Count == 0 && lockJournals.Count == 0 &&
            doorDestroySequences.Count == 0 && doorDestroyKeys.Count == 0 &&
            initialSyncDeadlines.Count == 0 && peerRespawnRequests.Count == 0 &&
            peers.Count == 0 && peerPositions.Count == 0 && peerRotations.Count == 0 &&
            peerHealth.Count == 0 && peerEquipment.Count == 0 && peerGear.Count == 0 &&
            nextMelee.Count == 0 && nextCombatReceipt.Count == 0 && teamInvites.Count == 0;
#endif

        // Allow short bursts from transport jitter above the normal 10 Hz send rate.
        private const int PoseBurst = 5;
        private const double PosesPerSecond = 20;
        private struct MessageBudget
        {
            public double updatedAt;
            public double available;
        }
        private readonly Dictionary<ulong, MessageBudget> poseBudgets = new();

        private static bool SpendToken(Dictionary<ulong, MessageBudget> budgets, ulong sender, double now, int burst, double rate)
        {
            if (!budgets.TryGetValue(sender, out var budget))
                budget = new MessageBudget { updatedAt = now, available = burst };
            if (now > budget.updatedAt)
            {
                budget.available = System.Math.Min(burst,
                    budget.available + (now - budget.updatedAt) * rate);
                budget.updatedAt = now;
            }
            if (budget.available < 1) return false;
            budget.available--;
            budgets[sender] = budget;
            return true;
        }

        private bool AcceptPose(FastBufferReader reader, bool host, ulong sender, ulong localId, double now,
            out ulong id, out PoseSample pose)
        {
            // Charge malformed packets too. Clients receive all peers through one server.
            id = default;
            pose = default;
            if (host && (sender == localId || !IsWorldChangeSender(sender) ||
                !SpendToken(poseBudgets, sender, now, PoseBurst, PosesPerSecond))) return false;
            if (!TryReadPose(reader, out id, out pose)) return false;
            if (host) id = sender;
            if (id == localId || (!host && departedPeers.Contains(id))) return false;
            if (host) pendingPoses[id] = pose;
            return true;
        }

        private void Broadcast(ulong id, PoseSample pose)
        {
            using var writer = new FastBufferWriter(PoseBytes, Allocator.Temp);
            pose.Write(writer, id);
            foreach(var client in net.ConnectedClientsIds)
                if(client!=id&&client!=net.LocalClientId)
                    net.CustomMessagingManager.SendNamedMessage("sandbox.pose",client,writer,NetworkDelivery.UnreliableSequenced);
        }
        private void Update()
        {
            if (!Dedicated) RevealMap();
            if(RequestedMode==2 && clientStartupFailure==null && clientStartupDeadline>0f)
            {
                if(InitialSyncReady)clientStartupDeadline=0f;
                else if(IsClientStartupExpired(Time.unscaledTime,clientStartupDeadline))
                    clientStartupFailure=net && net.IsConnectedClient
                        ? "Сервер подключён, но не прислал полный снимок острова. Проверьте сервер и повторите подключение."
                        : "Игровой сервер не отвечает. Проверьте его состояние и повторите подключение.";
            }
            if (registered && net && net.IsServer && !CanProcessHostMessages)
            {
                hostLoadFailure = HostLoadFailure;
                registered = false;
                net.Shutdown();
                if (Dedicated) Application.Quit(74);
                return;
            }
            if (registered) TickServerHeartbeat();
            SmoothPeers();
            TickReconnect();
            TickDoorDemolition();
            if(!registered||!net||!CanRunSandboxTick(net.IsServer,net.IsConnectedClient)||Time.unscaledTime<next)return;
            next=Time.unscaledTime+PoseInterval;
            TickWorld();
            TickResources();
            TickDrops();
            TickStations();
            TickAtmosphere();
            TickInitialSync();
            if (!net.IsServer && InitialSyncReady && stationInventory) TickBoxIdentity();
            if (!net.IsServer && InitialSyncReady && stationInventory && Time.unscaledTime >= boxDeadline)
                SendBox();
            if (!net.IsServer && InitialSyncReady && Time.unscaledTime >= pickupDeadline)
            {
                var inventory = GetComponent<PlayerInventory>();
                if (inventory) SendPickup(inventory);
            }
            var local = new PoseSample
            {
                position = transform.position, rotation = transform.rotation, health = LocalHealth,
                equipment = GetComponent<PlayerInventory>()?.Equipped is ResourceKind equipped ? (int)equipped : -1,
                gearHead = LocalGear(EquipSlot.Head),
                gearBody = LocalGear(EquipSlot.Body),
                gearLegs = LocalGear(EquipSlot.Legs),
                gearFeet = LocalGear(EquipSlot.Feet),
                gearBackpack = LocalGear(EquipSlot.Backpack)
            };
            if (net.IsServer)
            {
                // Forward only the latest valid sample per sender since the previous tick.
                foreach (var pair in pendingPoses) Broadcast(pair.Key, pair.Value);
                pendingPoses.Clear();
                if (net.IsHost && local.Validate()) Broadcast(net.LocalClientId, local);
            }
            else if (local.Validate())
            {
                using var writer = new FastBufferWriter(PoseBytes, Allocator.Temp);
                local.Write(writer, net.LocalClientId);
                net.CustomMessagingManager.SendNamedMessage("sandbox.pose",NetworkManager.ServerClientId,writer,NetworkDelivery.UnreliableSequenced);
            }
        }
        private readonly GuiWindowMotion networkMapMotion = new GuiWindowMotion();
        private readonly GuiFeedbackMotion startupFeedback = new GuiFeedbackMotion();

        private void OnGUI()
        {
            if (Dedicated || RequestedMode == 0) return;
            using var theme = IslandTheme.UseGuiSkin();
            var safe = IslandSafeArea.GuiArea;
            if(clientStartupFailure!=null)
            {
                var panel = StartupFailurePanel(safe);
                DrawConnectionFailure(panel, "Сетевая игра недоступна", clientStartupFailure);
                LayoutStartupFailureActions(panel, safe, out var retry, out var menu);
                if(SystemArtwork.Button(retry, "Повторить", "retry", true))
                {
                    clientStartupFailure=null;
                    clientStartupDeadline=0f;
                    SceneManager.LoadScene(gameObject.scene.name,LoadSceneMode.Single);
                }
                if(SystemArtwork.Button(menu, "В меню", "back"))
                {
                    RequestedMode=0;
                    ClearPendingSecureJoin();
                    SceneManager.LoadScene(0,LoadSceneMode.Single);
                }
                return;
            }
            if (hostLoadFailure != null)
            {
                var panel = StartupFailurePanel(safe);
                DrawConnectionFailure(panel, "Локальная песочница: сервер недоступен", "Проверьте данные острова — " + hostLoadFailure + ".");
                LayoutStartupFailureActions(panel, safe, out var retry, out var menu);
                if (SystemArtwork.Button(retry, "Повторить", "retry", true))
                    SceneManager.LoadScene(gameObject.scene.name, LoadSceneMode.Single);
                if (SystemArtwork.Button(menu, "В меню", "back"))
                {
                    RequestedMode = 0;
                    RequireSecureGameTransport = false;
                    RequestedAdmissionTicket = null;
                    SceneManager.LoadScene(0, LoadSceneMode.Single);
                }
                return;
            }
            if (!net || GamePause.Paused || (stationInventory && stationInventory.IsOpen))
            {
                networkMapMotion.Reset();
                return;
            }
            if (!terrain) terrain = Terrain.activeTerrain;
            float mapAlpha = networkMapMotion.Sample(mapOpen ? 1 : 0, GameplayMapPanelRect(safe), Time.unscaledTime);
            if (mapOpen)
            {
                using var fade = new IslandMotion.AlphaScope(mapAlpha);
                DrawMap();
            }
            else networkMapMotion.DrawExit(mapAlpha, shade: false);
            LayoutGameplayHud(safe, out var mapButton, out var statusPanel);
            string mapTitle = mapOpen ? "Закрыть карту" : "Карта • " + Square(transform.position);
            if (Application.isMobilePlatform || (stationInventory && stationInventory.UsesTouchHud))
                GameplayHud.Tab(mapButton, mapTitle, mapOpen, "map");
            else if (GameplayHud.Button(mapButton, mapTitle, "map", mapOpen))
                mapOpen = !mapOpen;
            if (!mapOpen)
            {
                if (!builder || !builder.UsesCompactVitals)
                {
                    if (!mapTexture) BuildMap();
                    if (mapTexture && terrain)
                    {
                        if (!Dedicated) RevealMap();
                        var local = transform.position - terrain.transform.position;
                        var size = terrain.terrainData.size;
                        var layout = new GameplayHudLayout(safe);
                        GameplayHud.MiniMap(layout.MiniMap, mapTexture, mapVisible,
                            new Vector2(Mathf.Clamp01(local.x / size.x), 1f - Mathf.Clamp01(local.z / size.z)));
                        if (stationInventory) stationInventory.DrawMiniMapPins(layout.MiniMap, terrain);
                    }
                    GameplayHud.DrawCompass(new GameplayHudLayout(safe).Compass, transform.forward);
                }
                DrawGameplayStatus(statusPanel);
            }
        }
        private void DrawConnectionFailure(Rect panel, string title, string reason)
        {
            SystemArtwork.Window(panel, StartupFailureHeader(panel), title, "error");
            Rect notice = StartupFailureNotice(panel);
            SystemArtwork.Notice(notice, reason, NoticeTone.Error, notice.height * .23f,
                startupFeedback.Sample(reason));
        }

        private void DrawGameplayStatus(Rect panel)
        {
            IslandArt.DrawStill(panel, ArtSurface.HudPanel);
            float pad = panel.height * .05f;
            float row = panel.height * .30f;
            var title = new Rect(panel.x + pad, panel.y + pad, panel.width - pad * 2f, row);
            NoticeTone connection = InitialSyncReady && (net.IsConnectedClient || net.IsServer && net.IsListening)
                ? NoticeTone.Success : RequestedMode == 1 && !net.IsConnectedClient && !net.IsListening
                    ? NoticeTone.Offline : NoticeTone.Waiting;
            SystemArtwork.Notice(title, FormatConnectionStatus(RequestedMode, net.IsConnectedClient, net.IsListening),
                connection, row * .67f);
            title.y += row;
            GameplayHud.Label(title, InitialSyncReady ? "Вы: " + Square(transform.position) : "Загрузка состояния острова…",
                row * .75f, IslandTheme.MutedText, TextAnchor.MiddleLeft);
            if (!InitialSyncReady || peers.Count == 0) return;
            // Peer details remain scrollable within the compact status area.
            var viewport = new Rect(title.x, title.yMax, title.width, panel.yMax - title.yMax - pad);
            float contentWidth = Mathf.Max(1f, viewport.width - (peers.Count * row > viewport.height ? GUI.skin.verticalScrollbar.fixedWidth + 4f : 0f));
            hudStatusScroll = GUI.BeginScrollView(viewport, hudStatusScroll,
                new Rect(0f, 0f, contentWidth, Mathf.Max(viewport.height, peers.Count * row)));
            var line = new Rect(0f, 0f, contentWidth, row);
            foreach (var peer in peers)
            {
                if (!peer.Value) continue;
                string health = peerHealth.TryGetValue(peer.Key, out var hp) ? Mathf.RoundToInt(hp).ToString() : "—";
                string label = IsTeammate(peer.Key)
                    ? TeamStatusLabel(peer.Key, Square(peer.Value.transform.position),
                        Vector3.Distance(transform.position, peer.Value.transform.position), health)
                    : PeerStatusLabel(peer.Key, Square(peer.Value.transform.position),
                        Vector3.Distance(transform.position, peer.Value.transform.position), health);
                GameplayHud.Label(line, label, row * .7f, IslandTheme.MutedText, TextAnchor.MiddleLeft);
                line.y += row;
            }
            GUI.EndScrollView();
        }
        private void OnDestroy()
        {
            if (serverHeartbeatRoutine != null) StopCoroutine(serverHeartbeatRoutine);
            serverHeartbeatRoutine = null;
            if(mapTexture)Destroy(mapTexture);
            foreach(var avatar in peers.Values)if(avatar)Destroy(avatar);
            if(net){net.OnClientDisconnectCallback-=PeerDisconnected;net.OnClientConnectedCallback-=ClientJoined;net.Shutdown();Destroy(net.gameObject);}
        }
    }
}
