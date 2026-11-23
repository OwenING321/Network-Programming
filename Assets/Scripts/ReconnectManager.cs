using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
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
    public void RegisterPlayerSession(ulong clientId, FixedString64Bytes sessionId, FixedString64Bytes requestedName)
    {
        LobbyManager lobbyManager = FindFirstObjectByType<LobbyManager>();

        int i = lobbyManager.FindOrAddPlayerIndex(clientId); //find or create client

        LobbyPlayerData player = lobbyManager.players[i]; //player = player we are trying to register

        Debug.Log($"Registering {sessionId}");
        Debug.Log($"Dictionary Count: {savedSessions.Count}");

        if (savedSessions.TryGetValue(sessionId, out LobbyPlayerData savedPlayer)) //if is a returning player, restore saves
        {
            Debug.Log($"FOUND SAVED PLAYER: {savedPlayer.name}");

            if (savedPlayer.name == "")
                savedPlayer.name = GetPlayerName(requestedName, clientId);

            savedPlayer.clientId = clientId;
            player.name = savedPlayer.name;
            lobbyManager.players[i] = savedPlayer;

            Debug.Log($"Lobby player after restore: '{lobbyManager.players[i].name}'");
            SetNetworkPlayer(clientId, savedPlayer);
           // lobbyManager.UpdatePlayerLobbyUI();
            savedSessions.Remove(sessionId);
        }
        else
        {
            Debug.Log("NO SAVED PLAYER FOUND");
            player.SessionID = sessionId;
            player.name = GetPlayerName(requestedName, clientId);

            lobbyManager.players[i] = player; //else create new

            SetNetworkPlayer(clientId, player);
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