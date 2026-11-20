using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor.PackageManager;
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

    public bool TryGetSavedSessions( FixedString64Bytes sessionId, out LobbyPlayerData player)
    {
        return savedSessions.TryGetValue(sessionId, out player);
    }


    // Checks if the joining player is returning or new, and transfer the player data in the lobby to the game
    public void RegisterPlayerSession(ulong clientId, FixedString64Bytes sessionId, FixedString64Bytes requestedName)
    {
        LobbyManager lobbyManager = FindFirstObjectByType<LobbyManager>();

        int i = lobbyManager.FindOrAddPlayerIndex(clientId); //find or create client

        LobbyPlayerData lobbyPlayer = lobbyManager.players[i]; //player = player we are trying to register

        if (TryGetSavedSessions(sessionId, out lobbyPlayer)) //if is a returning player, restore saves
        {
            Debug.Log($"FOUND SAVED PLAYER: {lobbyPlayer.name}");
            Debug.Log($"SCORE:{lobbyPlayer.score} ");

            lobbyPlayer.clientId = clientId;
            lobbyManager.players[i] = lobbyPlayer; //lobby players data

            Debug.Log(
    $"Joined: {lobbyPlayer.name} " +
    $"Ready:{lobbyPlayer.isReady} " +
    $"Score:{lobbyPlayer.score} " +
    $"Session:{lobbyPlayer.SessionID}");

            SetNetworkPlayer(clientId, lobbyPlayer);

            savedSessions.Remove(sessionId);
        }
        else
        {
            Debug.Log("NO SAVED PLAYER FOUND");
            lobbyPlayer.SessionID = sessionId;
            lobbyPlayer.name = GetPlayerName(requestedName, clientId);

            lobbyManager.players[i] = lobbyPlayer; //else create new

            SetNetworkPlayer(clientId, lobbyPlayer); // set the lobby player data to the network player data



        }
    }


    private void SetNetworkPlayer(ulong clientId, LobbyPlayerData lobbyPlayer)
    {
        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
        {
            PlayerNetworkData networkPlayer = client.PlayerObject?.GetComponent<PlayerNetworkData>(); //get network data

            if (networkPlayer != null)
            {
                networkPlayer.PlayerName.Value = lobbyPlayer.name;
                networkPlayer.Score.Value = lobbyPlayer.score;
                networkPlayer.isReady.Value = lobbyPlayer.isReady;

                Debug.Log( $"lobby player variables: " + "NAME: "+ $"{lobbyPlayer.name} " +  "SCORE: " + $"{lobbyPlayer.score}");
                Debug.Log($"NetworkVariables: " + "NAME: " + $"   {networkPlayer.PlayerName.Value} " + "SCORE: " +  $"{networkPlayer.Score.Value}");
            }
        }
    }

    private FixedString64Bytes GetPlayerName(FixedString64Bytes requestedName, ulong clientId)
    {
        string value = requestedName.ToString().Trim();

        if (string.IsNullOrEmpty(value))
            value = $"Player {clientId}";

        if (value.Length > 16)
            value = value.Substring(0, 16);

        return new FixedString64Bytes(value);
    }
}
