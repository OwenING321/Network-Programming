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
         public int score;
          public int kills;
          public int deaths;
       // public int[] skin; 

    public FixedString64Bytes SessionID;

    public LobbyPlayerData(string name, bool ready, ulong clientId, bool voted)
        {
            this.name = name;
            this.clientId = clientId;
            this.isReady = ready;
            this.hasVoted = voted;

        vote = MapVote.NONE;
        score = 0;
        kills = 0;
        deaths = 0;
        SessionID = "";
       // skin = new int[4] { 0, 0, 0, 0 }; // Initialize the skin array with default values



    }
        public void NetworkSerialize<T> (BufferSerializer<T> serializer) where T : IReaderWriter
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
           //  serializer.SerializeValue(ref skin);
    }

    public bool Equals(LobbyPlayerData other) { 

            return name.Equals(other.name) && isReady == other.isReady &&
            clientId == other.clientId && hasVoted == other.hasVoted &&
            vote == other.vote && score == other.score &&
            kills == other.kills && deaths == other.deaths &&
            SessionID == other.SessionID;
         }


    }
// REFERENCE:  https://discussions.unity.com/t/error-when-trying-to-add-a-struct-to-a-networklist/897263

