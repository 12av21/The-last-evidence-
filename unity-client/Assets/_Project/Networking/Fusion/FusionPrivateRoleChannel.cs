#if PHOTON_FUSION_2
using System;
using Fusion;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Networking.Fusion
{
    /// <summary>
    /// Photon Fusion 2 targeted RPC channel that delivers the PrivateRolePacket ONLY
    /// to the owning PlayerRef using [RpcTarget], ensuring Detective clients never receive
    /// the Thief's identity over network packets.
    /// </summary>
    public sealed class FusionPrivateRoleChannel : NetworkBehaviour
    {
        public event Action<PrivateRolePacket> LocalRolePacketReceived;

        public void ServerSendPrivateRole(PlayerRef targetPlayer, PrivateRolePacket packet)
        {
            if (!HasStateAuthority || packet == null)
            {
                return;
            }

            string json = UnityEngine.JsonUtility.ToJson(packet);
            RPC_DeliverPrivateRole(targetPlayer, json);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_DeliverPrivateRole([RpcTarget] PlayerRef targetPlayer, string serializedPrivatePacket)
        {
            PrivateRolePacket packet = UnityEngine.JsonUtility.FromJson<PrivateRolePacket>(serializedPrivatePacket);
            if (packet != null)
            {
                LocalRolePacketReceived?.Invoke(packet);
            }
        }
    }
}
#endif
