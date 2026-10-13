using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using TMPro;
using Unity.Collections;
using Unity.Netcode; 
using UnityEditor.Networking.PlayerConnection;
using UnityEditor.PackageManager;
using UnityEngine; 
using UnityEngine.InputSystem;

public class NetworkGameManager : MonoBehaviour
{
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private GameObject StopUI;
    [SerializeField] private GameObject StartUI;

    [SerializeField] private TMP_Text leaderboardText;
    private PlayerNetworkData[] currentPlayers;
    public PlayerNetworkData localPlayer;
    private Dictionary<ulong, PlayerData> connectedPlayers = new Dictionary<ulong, PlayerData>();
    private Dictionary<ulong, PlayerData> disconnectedPlayers = new Dictionary<ulong, PlayerData>();
    private Dictionary<string, PlayerData> savedSessions = new Dictionary<string, PlayerData>();
    private bool isConnected;
    private bool isSubscribed = false;
    private string sessionID; 
    private void Start()
    {
        isSubscribed = false;

    }
    
    private void Awake()
    {
        sessionID = Guid.NewGuid().ToString();
    }
    private void OnEnable()
    {
        
        NetworkManager.Singleton.OnClientConnectedCallback += OnPlayerConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnPlayerDisconnected;
    }

    private void OnDisable()
    {
        if (NetworkManager.Singleton == null) return;
        
        NetworkManager.Singleton.OnClientConnectedCallback -= OnPlayerConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback -= OnPlayerDisconnected;
    }

    private void OnPlayerConnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        
        PlayerData newPlayer = new PlayerData();
        newPlayer.PlayerName = $"Player {clientId}";
        newPlayer.score = 0;
        newPlayer.kills = 0;
        newPlayer.deaths = 0;

        connectedPlayers.TryAdd(clientId, newPlayer);
        PlayerData player = connectedPlayers[clientId];

        UnityEngine.Debug.Log($"Player {player.PlayerName} registered. " + $"Total players: {connectedPlayers.Count}");

    }

    private void OnPlayerDisconnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;

        if (connectedPlayers.TryGetValue(clientId, out PlayerData player))
        {
       
            if (!string.IsNullOrEmpty(player.SessionID))
            {
                savedSessions[player.SessionID] = player;
                UnityEngine.Debug.Log($"Saved session for {player.PlayerName}, " + $"Score: {player.score}");
            }

            connectedPlayers.Remove(clientId);
            
        }
    }


    public void Update()
    {
        if (NetworkManager.Singleton != null && !isSubscribed)
        {
            OnEnable();
            isSubscribed = true;
        }


        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient && !NetworkManager.Singleton.IsHost)
        {
            NetworkManager.Singleton.Shutdown(); //if escape was pressed and was the client
        }


        currentPlayers = FindObjectsByType<PlayerNetworkData>(FindObjectsSortMode.None); //find every player with PlayerNetworkData

        string leaderboard = "";

        foreach (PlayerNetworkData player in currentPlayers)
        { 
            leaderboard += $"{player.PlayerName.Value} : {player.Score.Value} \n";
        }

        leaderboardText.text = leaderboard;

       
    }

    public void UpdatePlayerRecord(ulong clientId, string playerName, int score)
    {

        if (!NetworkManager.Singleton.IsServer) return;

        if(!connectedPlayers.TryGetValue(clientId, out PlayerData player)){
            player = new PlayerData();
            connectedPlayers.Add(clientId, player);
        }

        player.PlayerName = playerName;
        player.score = score;
        UnityEngine.Debug.Log($"Dictionary now contains score {player.score}");
        UnityEngine.Debug.Log($"Updated player {clientId}: " + $"{player.PlayerName}, Score: {player.score}");
            
    }

    public void RegisterPlayerSession(ulong clientId, string sessionId)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        if (!connectedPlayers.TryGetValue(clientId, out PlayerData player))
        {
            player = new PlayerData();
            connectedPlayers.Add(clientId, player);
        }
        player.SessionID = sessionId;

        if (savedSessions.TryGetValue(sessionId, out PlayerData savedPlayer))
        {
            player.PlayerName = savedPlayer.PlayerName;
            player.score = savedPlayer.score;
            player.kills = savedPlayer.kills;
            player.deaths = savedPlayer.deaths;

            UnityEngine.Debug.Log($"Found returning player: {player.PlayerName}, " +
                 $"Saved Score: {player.score}");

            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
            {
                PlayerNetworkData networkData = client.PlayerObject?.GetComponent<PlayerNetworkData>();
                if (networkData != null)
                {
                    networkData.RestoreScore(savedPlayer.score);
                }
            }
        }
        else
        {
            UnityEngine.Debug.Log($"New player session registered: {sessionId}");
        }

       

    }
    public void StartHost()
    {
        NetworkManager.Singleton.StartHost();
        isConnected = true;
        showUI();
    }

    public void StartClient()
    {
        NetworkManager.Singleton.StartClient();
        isConnected = true;
        showUI();

    }

    public string GetSessionID()
    {
        return sessionID;
    }

    public bool TryGetSavedSession(string sessionID, out PlayerData player)
    {
        return savedSessions.TryGetValue(sessionID, out player);
    }
    private void showUI()
    {
        StartUI.SetActive(!isConnected);
        StopUI.SetActive(isConnected);
    }
    public void StopConnection()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.Shutdown();
        isConnected = false;
        showUI();

    }

    public void IsReady()
    {
        localPlayer.setReadyRpc(!localPlayer.isReady.Value);
        showUI();
    }
    public string GetPlayerName()
    {

        return playerNameInput.text;
    }
}
