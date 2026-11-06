using System;
using System.Xml.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor.Build;
using UnityEngine;

public enum MapVote
{
    NONE,
    MAP1,
    MAP2
}
    public struct LobbyPlayerData : INetworkSerializable, IEquatable<LobbyPlayerData>
    {
        public FixedString64Bytes name;
        public ulong clientId;
        public bool isReady;
        public bool hasVoted;
        public MapVote vote;


    public LobbyPlayerData(string name, bool ready, ulong clientId, bool voted, MapVote vote)
        {
            this.name = name;
            this.clientId = clientId;
            this.isReady = ready;
            this.hasVoted = voted;
            this.vote = vote;
        
        }
        public void NetworkSerialize<T> (BufferSerializer<T> serializer) where T : IReaderWriter
        {
             serializer.SerializeValue(ref name);
             serializer.SerializeValue(ref isReady);
             serializer.SerializeValue(ref clientId);
             serializer.SerializeValue(ref hasVoted);
             serializer.SerializeValue(ref vote);


    }

    public bool Equals(LobbyPlayerData other) { 

            return name.Equals(other.name) && isReady == other.isReady && clientId == other.clientId && hasVoted == other.hasVoted && vote == other.vote;
         }


    }
// REFERENCE:  https://discussions.unity.com/t/error-when-trying-to-add-a-struct-to-a-networklist/897263

