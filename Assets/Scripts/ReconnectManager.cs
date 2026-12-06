using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.Android;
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



    /// Called when a player disconnects.
    /// Store their LobbyPlayerData using SessionID as the key.
  
    public void SavePlayerData(LobbyPlayerData player) //when player disconnects, save their sessionID
    {
        Debug.Log(
      $"Saving {player.name} " +
      $"Score:{player.score}");
        savedSessions[player.SessionID] = player;

    }

   
    /// Called when a player reconnects.
    /// Returns true if the session exists.

    public bool TryGetSavedSessions( FixedString64Bytes sessionId, out LobbyPlayerData player)
    {
        return savedSessions.TryGetValue(sessionId, out player);
    }

    // Checks if they are a returning or new player

    // TODO:
    // When a round ends and players return to the lobby,
    // create/synchronise LobbyPlayerData records for
    // players who joined during gameplay

    public void RegisterPlayerSession(ulong clientId, FixedString64Bytes sessionId, FixedString64Bytes requestedName)
    {
        LobbyManager lobbyManager = FindFirstObjectByType<LobbyManager>(); //will return null if game is 

        Debug.Log($"Registering {sessionId}");
        Debug.Log($"Dictionary Count: {savedSessions.Count}");

        bool restored = savedSessions.TryGetValue(sessionId, out LobbyPlayerData player);

        if (restored) //if a saved session is found
        {
            if (player.name == "")
                player.name = GetPlayerName(requestedName, clientId);

            player.clientId = clientId;
        }
        else //if a saved session isnt found
        {
            player = new LobbyPlayerData(GetPlayerName(requestedName, clientId).ToString(), false, clientId, false) //no player was found, create temp data
            {
                SessionID = sessionId
            };
        }

        SetNetworkPlayer(clientId, player); //set all network variables to new player

        if (lobbyManager != null) //if in lobby, join via lobby 
        {
            int i = lobbyManager.FindOrAddPlayerIndex(clientId);
            lobbyManager.players[i] = player;
            Debug.Log($"Lobby player after restore: '{lobbyManager.players[i].name}'");
        }

        if (restored)
        {
            savedSessions.Remove(sessionId);
        }

   
        if (lobbyManager == null) //if not in lobby, join via networkGameManager
        {
            StartCoroutine(PauseBefore(clientId, sessionId, requestedName));  
        }
    }

    private IEnumerator PauseBefore(ulong clientId, FixedString64Bytes sessionId, FixedString64Bytes requestedName)
    {
        yield return new WaitForSeconds(1f);
        NetworkGameManager networkManager = FindFirstObjectByType<NetworkGameManager>();

        if (networkManager != null)
        {
            networkManager.RegisterPlayerMidGame(clientId, sessionId, requestedName);
        }
    }

    private void SetNetworkPlayer(ulong clientId, LobbyPlayerData player) //sets the lobby data to the network player data
    {
        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
        {
            PlayerNetworkData networkPlayer = client.PlayerObject?.GetComponent<PlayerNetworkData>();

            if(networkPlayer != null)
            {
                networkPlayer.PlayerName.Value = player.name;
                networkPlayer.Score.Value = player.score;
                networkPlayer.isReady.Value = player.isReady;
                networkPlayer.CurrentSkinIndex.Value = player.currentSkinIndex;
          
            }
        }

    }

    private FixedString64Bytes GetPlayerName(FixedString64Bytes name, ulong clientId)
    {
        string value = name.ToString().Trim();

        if (string.IsNullOrEmpty(value))
            value = $"Player {clientId}";

        if (value.Length > 16)
            value = value.Substring(0, 16);

        return new FixedString64Bytes(value);
    }

}