using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Collections;
using System.Collections.Generic;

namespace IslandSurvival.Player
{
    public sealed class SandboxNetwork : MonoBehaviour
    {
        private NetworkManager net;
        public static int RequestedMode { get; set; }
        public static string RequestedAddress { get; set; } = "192.168.0.121";
        private string address;
        private float next;
        private readonly Dictionary<ulong,GameObject> peers=new();
        private bool registered;
        private void Start()
        {
            if(RequestedMode==0)return;
            address=RequestedAddress;
            if(NetworkManager.Singleton){Debug.LogError("LAN: NetworkManager уже существует");return;}
            var root=new GameObject("Sandbox LAN");
            var transport=root.AddComponent<UnityTransport>();
            net=root.AddComponent<NetworkManager>();
            net.NetworkConfig=new NetworkConfig { NetworkTransport=transport, EnableSceneManagement=false };
            Connect(RequestedMode==1);
        }
        private void Connect(bool host)
        {
            var transport=net.GetComponent<UnityTransport>();
            transport.SetConnectionData(address,7777,"0.0.0.0");
            if(host?net.StartHost():net.StartClient())
            {
                net.CustomMessagingManager.RegisterNamedMessageHandler("sandbox.pose",Receive);
                registered=true;
            }
        }
        private void Receive(ulong sender,FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong id);
            reader.ReadValueSafe(out Vector3 position);
            reader.ReadValueSafe(out Quaternion rotation);
            if(net.IsServer)id=sender;
            if(id==net.LocalClientId)return;
            if(!peers.TryGetValue(id,out var avatar))
            {
                avatar=GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(avatar.GetComponent<Collider>());
                avatar.name="Игрок "+id;
                peers[id]=avatar;
            }
            avatar.transform.SetPositionAndRotation(position+Vector3.up,rotation);
            if(net.IsServer)Broadcast(id,position,rotation);
        }
        private void Broadcast(ulong id,Vector3 position,Quaternion rotation)
        {
            using var writer=new FastBufferWriter(64,Allocator.Temp);
            writer.WriteValueSafe(id);writer.WriteValueSafe(position);writer.WriteValueSafe(rotation);
            foreach(var client in net.ConnectedClientsIds)
                if(client!=id&&client!=net.LocalClientId)
                    net.CustomMessagingManager.SendNamedMessage("sandbox.pose",client,writer,NetworkDelivery.UnreliableSequenced);
        }
        private void Update()
        {
            if(!registered||!net||!net.IsConnectedClient||Time.unscaledTime<next)return;
            next=Time.unscaledTime+.1f;
            if(net.IsServer)Broadcast(net.LocalClientId,transform.position,transform.rotation);
            else
            {
                using var writer=new FastBufferWriter(64,Allocator.Temp);
                writer.WriteValueSafe(net.LocalClientId);writer.WriteValueSafe(transform.position);writer.WriteValueSafe(transform.rotation);
                net.CustomMessagingManager.SendNamedMessage("sandbox.pose",NetworkManager.ServerClientId,writer,NetworkDelivery.UnreliableSequenced);
            }
        }
        private void OnGUI()
        {
            if(!net)return;
            GUILayout.BeginArea(new Rect(Screen.width*.35f,8,Screen.width*.3f,150),GUI.skin.box);
            GUILayout.Label(net.IsConnectedClient?"LAN: подключено":net.IsListening?"LAN: подключение":"LAN: нет соединения");
            GUILayout.EndArea();
        }
        private void OnDestroy()
        {
            foreach(var avatar in peers.Values)if(avatar)Destroy(avatar);
            if(net){net.Shutdown();Destroy(net.gameObject);}
        }
    }
}
