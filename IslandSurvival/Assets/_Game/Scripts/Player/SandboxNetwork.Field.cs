using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace IslandSurvival.Player
{
    public sealed partial class SandboxNetwork
    {
        // Field NPCs share the existing authenticated melee channel, damage receipts and cooldown.
        internal bool FieldTarget(Vector3 camp, out ulong targetId, out Vector3 feet)
        {
            targetId=0;
            feet=default;
            if (!IsAdmittedHost) return false;
            float best=75f*75f;
            bool found=false;
            if (net.IsHost && GetComponent<SurvivalVitals>() is SurvivalVitals v && v.Health>0)
            {
                float distance=(transform.position-camp).sqrMagnitude;
                if (distance<best)
                {
                    targetId=net.LocalClientId; feet=transform.position;
                    best=distance; found=true;
                }
            }
            foreach (var p in peerPositions)
            {
                if (!IsWorldChangeSender(p.Key) || !peerHealth.TryGetValue(p.Key,out float hp) || hp<=0) continue;
                var point=p.Value-Vector3.up;
                float distance=(point-camp).sqrMagnitude;
                if (distance>=best) continue;
                best=distance; targetId=p.Key; feet=point; found=true;
            }
            return found;
        }

        internal void FieldDamage(ulong id,float damage)
        {
            if (!IsAdmittedHost) return;
            if (id==net.LocalClientId && net.IsHost) ApplyRaidDamage(damage);
            else if (IsWorldChangeSender(id)) SendVitalsState(id,damage);
        }

        internal void BroadcastField(Vector3 camp, Transform actor, bool attacking)
        {
            if (!IsAdmittedHost) return;
            using var writer=new FastBufferWriter(29,Allocator.Temp);
            writer.WriteValueSafe(camp);
            writer.WriteValueSafe(actor ? actor.position : camp);
            writer.WriteValueSafe(actor ? actor.eulerAngles.y : 0f);
            writer.WriteValueSafe((byte)(!actor ? 0 : attacking ? 2 : 1));
            foreach (var pair in peerPositions)
                if (IsWorldChangeSender(pair.Key) && (pair.Value-camp).sqrMagnitude<=82f*82f)
                    net.CustomMessagingManager.SendNamedMessage("island.field1",pair.Key,writer,NetworkDelivery.UnreliableSequenced);
        }

        private void ReceiveField(ulong sender,FastBufferReader reader)
        {
            if (!IsWorldSnapshotSender(sender) || !InitialSyncReady || reader.Length-reader.Position!=29) return;
            reader.ReadValueSafe(out Vector3 camp);
            reader.ReadValueSafe(out Vector3 pos);
            reader.ReadValueSafe(out float yaw);
            reader.ReadValueSafe(out byte action);
            if (!Finite(camp) || !Finite(pos) || float.IsInfinity(yaw) || float.IsNaN(yaw) || (pos-camp).sqrMagnitude>40f*40f || action>2) return;
            var marker=IslandLocations.Nearest(camp,1f);
            if (marker && marker.TryGetComponent<FieldSite>(out var site)) site.Pose(pos,yaw,action);
        }

        internal bool RequestFieldStrike(Ray ray, ResourceKind? item)
        {
            if (!net || !InitialSyncReady || !net.IsConnectedClient || net.IsServer) return false;
            int kind=item.HasValue ? (int)item.Value : -1;
            if (MeleeDamage(kind)<=0) return false;
            using var writer=new FastBufferWriter(36,Allocator.Temp);
            writer.WriteValueSafe(ulong.MaxValue);
            writer.WriteValueSafe(kind);
            writer.WriteValueSafe(ray.origin);
            writer.WriteValueSafe(ray.direction);
            net.CustomMessagingManager.SendNamedMessage("sandbox.melee",NetworkManager.ServerClientId,writer,NetworkDelivery.ReliableSequenced);
            return true;
        }

        private void ResolveFieldStrike(ulong sender,int kind,Vector3 origin,Vector3 direction)
        {
            if (!IsAdmittedHost || !peerPositions.TryGetValue(sender,out var from) ||
                !peerHealth.TryGetValue(sender,out float hp) || hp<=0 ||
                !peerEquipment.TryGetValue(sender,out int held) || held!=kind ||
                (origin-from).sqrMagnitude>2.25f || (nextMelee.TryGetValue(sender,out float time) &&
                    MeleeOnCooldown(time,Time.unscaledTime))) return;
            if (FieldSite.Strike(new Ray(origin,direction),EquipmentToKind(kind)))
                nextMelee[sender]=Time.unscaledTime+MeleeCooldownSeconds;
        }
    }
}
