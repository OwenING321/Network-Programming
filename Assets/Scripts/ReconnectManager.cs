using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;

public class ReconnectManager : MonoBehaviour
{
    public static ReconnectManager Instance;

    // Players that have disconnected but may return
    private Dictionary<FixedString64Bytes, LobbyPlayerData> savedSessions = new Dictionary<FixedString64Bytes, LobbyPlayerData>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
    }

    private void OnDisable()
    {
    }


    /// Called when a player disconnects.
    /// Store their LobbyPlayerData using SessionID as the key.
  
    public void SavePlayerData(LobbyPlayerData player) //when player disconnects, save their sessionID
    {
       Debug.Log( $"SCORE:{player.score} ");
        savedSessions[player.SessionID] = player;

    }

   
    /// Called when a player reconnects.
    /// Returns true if the session exists.

    public bool TryGetSavedSessions( FixedString64Bytes sessionId, out LobbyPlayerData player)
    {
        return savedSessions.TryGetValue(sessionId, out player);
    }

    /// <summary>
    /// Check if a session exists.
    /// </summary>
    public bool HasSavedSession(FixedString64Bytes sessionId)
    {
        return savedSessions.ContainsKey(sessionId);
    }


    /// <summary>
    /// Called when a player first joins.
    /// Determines whether they are a returning or new player.
    /// </summary>
    public void RegisterPlayerSession(ulong clientId, FixedString64Bytes sessionId)
    {
        LobbyManager lobbyManager = FindFirstObjectByType<LobbyManager>();

        int i = lobbyManager.FindPlayerIndex(clientId); //find client

        if (i == -1) return;

        LobbyPlayerData player = lobbyManager.players[i]; //player = player we are trying to register

        Debug.Log($"Registering {sessionId}");
        Debug.Log($"Dictionary Count: {savedSessions.Count}");

        if (savedSessions.TryGetValue(sessionId, out LobbyPlayerData savedPlayer)) //if is a returning player, restore saves
        {
            Debug.Log($"FOUND SAVED PLAYER: {savedPlayer.name}");
            Debug.Log($"SCORE:{savedPlayer.score} ");
            savedPlayer.clientId = clientId;
           
            lobbyManager.players[i] = savedPlayer;
            savedSessions.Remove(sessionId);
        }
        else
        {
            Debug.Log("NO SAVED PLAYER FOUND");
            player.SessionID = sessionId;
            lobbyManager.players[i] = player; //else create new
        }
    }


    /// <summary>
    /// Restore an existing player's data.
    /// </summary>
    public LobbyPlayerData RestoreExistingPlayer(ulong clientId, FixedString64Bytes sessionId)
    {
        if (!savedSessions.TryGetValue(sessionId, out LobbyPlayerData player))
        {
            return default;
        }

        player.clientId = clientId;
        return player;
    }
}