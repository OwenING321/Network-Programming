using System;
using System.Xml.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;


    public struct LobbyPlayerData : INetworkSerializable, IEquatable<LobbyPlayerData>
    {
        public FixedString64Bytes name;
        public ulong clientId;
        public bool isReady;
   

        public LobbyPlayerData(string name, bool ready, ulong clientId)
        {
            this.name = name;
            this.clientId = clientId;
            this.isReady = ready;
        
        }
        public void NetworkSerialize<T> (BufferSerializer<T> serializer) where T : IReaderWriter
        {
             serializer.SerializeValue(ref name);
             serializer.SerializeValue(ref isReady);
             serializer.SerializeValue(ref clientId);
        }

         public bool Equals(LobbyPlayerData other) { 

            return name.Equals(other.name) && isReady == other.isReady && clientId == other.clientId;
         }


    }
// REFERENCE:  https://discussions.unity.com/t/error-when-trying-to-add-a-struct-to-a-networklist/897263

