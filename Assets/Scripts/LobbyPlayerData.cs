using System;
using System.Xml.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor.Build;
using UnityEngine;

public enum MapVote
{
    MAP1,
    MAP2,
    MAP3,
    MAP4,
    NULL
}
    public struct LobbyPlayerData : INetworkSerializable, IEquatable<LobbyPlayerData>
    {
        public FixedString64Bytes name;
        public ulong clientId;
        public bool isReady;
        public bool hasVoted;
        public MapVote vote;
    public int currentSkinIndex;
         public int score;
          public int kills;
          public int deaths;


    public FixedString64Bytes SessionID;

    public LobbyPlayerData(string name, bool ready, ulong clientId, bool voted)
        {
            this.name = name;
            this.clientId = clientId;
            this.isReady = ready;
            this.hasVoted = voted;

        currentSkinIndex = 0;
        vote = MapVote.NULL;
        score = 0;
        kills = 0;
        deaths = 0;
        SessionID = "";
 
    }
        public void NetworkSerialize<T> (BufferSerializer<T> serializer) where T : IReaderWriter //sync variables over network
        {
             serializer.SerializeValue(ref name);
             serializer.SerializeValue(ref isReady);
             serializer.SerializeValue(ref clientId);
             serializer.SerializeValue(ref hasVoted);
             serializer.SerializeValue(ref vote);
             serializer.SerializeValue(ref score);
             serializer.SerializeValue(ref kills);
             serializer.SerializeValue(ref deaths);
             serializer.SerializeValue(ref SessionID);
             serializer.SerializeValue(ref currentSkinIndex);
    }

    public bool Equals(LobbyPlayerData other) { 

            return name.Equals(other.name) && isReady == other.isReady &&
            clientId == other.clientId && hasVoted == other.hasVoted &&
            vote == other.vote && score == other.score &&
            kills == other.kills && deaths == other.deaths &&
            SessionID == other.SessionID && currentSkinIndex == other.currentSkinIndex;
         }

    }
// REFERENCE:  https://discussions.unity.com/t/error-when-trying-to-add-a-struct-to-a-networklist/897263

