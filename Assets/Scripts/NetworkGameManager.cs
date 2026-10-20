using System;
using System.Collections.Generic;
using System.Collections;
using System.Diagnostics;
using System.Runtime.InteropServices;
using TMPro;
using Unity.Collections;
using Unity.Netcode; 
using UnityEditor.Networking.PlayerConnection;
using UnityEditor.PackageManager;
using UnityEngine; 
using UnityEngine.InputSystem;
using JetBrains.Annotations;

public class NetworkGameManager : MonoBehaviour
{
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private GameObject StopUI;
    [SerializeField] private GameObject StartUI;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private TMP_Text leaderboardText;
    private PlayerNetworkData[] currentPlayers;
    public PlayerNetworkData localPlayer;
    private Dictionary<ulong, PlayerData> connectedPlayers = new Dictionary<ulong, PlayerData>();
    private Dictionary<ulong, PlayerData> disconnectedPlayers = new Dictionary<ulong, PlayerData>();
    private Dictionary<string, PlayerData> savedSessions = new Dictionary<string, PlayerData>();

    [SerializeField] private float enemyRespawnDelay = 3f;
    private bool isConnected;
    private bool isSubscribed = false;

    private bool roundStarted = false;
    public bool RoundStarted => roundStarted; ///????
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

        if (RoundStarted)
        {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client))
            {
                if (client.PlayerObject != null) {
                
                    PlayerNetworkData networkData = client.PlayerObject.GetComponent<PlayerNetworkData>();
                    if (networkData != null) networkData.SetPlaying(); //Restore playing when reconnecting
                    
                }
            }
        }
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
            connectedPlayers.Add(clientId, player); //if not a new player, create a new 'record' and add it to connectedPlayers dictonary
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

    public void CheckAllPlayersReady()
    {
        if (!NetworkManager.Singleton.IsServer || roundStarted) return;
        if (NetworkManager.Singleton.ConnectedClients.Count < 2) return;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {

            if (client.PlayerObject == null) return; // what does playerObject mean? if there are no players return? didnt we already check that? is this just extra safety? 

            PlayerNetworkData player = client.PlayerObject.GetComponent<PlayerNetworkData>();

            if (player == null || !player.isReady.Value) return;
        }
        roundStarted = true;

       
        SpawnEnemy();
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null) continue;
            PlayerNetworkData player = client.PlayerObject.GetComponent<PlayerNetworkData>();
            if (player != null) player.SetPlaying();
        }

        UnityEngine.Debug.Log("All Players ready unc ");

    }

    private void SpawnEnemy()
    {
        if (!NetworkManager.Singleton.IsServer) return;

        SpawnManager spawnManager = FindFirstObjectByType<SpawnManager>();

        if (spawnManager == null) return;

        Transform spawnPoint = spawnManager.GetRandomSpawnPoints();

        if (spawnPoint == null) return;
        GameObject enemy = Instantiate(enemyPrefab, spawnPoint.position, Quaternion.identity);

        enemy.GetComponent<NetworkObject>().Spawn();
    }

    public void ScheduleEnemyRespawn()
    {
       if(!NetworkManager.Singleton.IsServer) return;
        StartCoroutine(RespawnEnemyAfterDelay());
    }

    private IEnumerator RespawnEnemyAfterDelay()
    {
        yield return new WaitForSeconds(enemyRespawnDelay);

        if (!NetworkManager.Singleton.IsServer)
        {
            yield break;
        }
        SpawnEnemy();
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

    //public void IsReady()
    //{
    //    localPlayer.setReadyRpc(!localPlayer.isReady.Value);
    //    showUI();
    //}
    public string GetPlayerName()
    {

        return playerNameInput.text;
    }
}
