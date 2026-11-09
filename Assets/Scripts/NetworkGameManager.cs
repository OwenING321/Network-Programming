using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Netcode; 
using UnityEngine; 
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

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
    private Dictionary<FixedString64Bytes, LobbyPlayerData> savedSessions = new Dictionary<FixedString64Bytes, LobbyPlayerData>();

    private LobbyManager lobbyManager;
    private PlayerNetworkData playerNetwork;
    private NetworkList<LobbyPlayerData> players;

    [SerializeField] private float enemyRespawnDelay = 3f;
    private bool isConnected;
    private bool isSubscribed = false;

    private bool roundStarted = false;
    public bool RoundStarted => roundStarted;
    private string sessionID; 
    private void Start()
    {
        isSubscribed = false;
        lobbyManager = FindFirstObjectByType<LobbyManager>();
        playerNetwork = GetComponent<PlayerNetworkData>();

        players = lobbyManager.players;

        if (NetworkManager.Singleton.IsServer)
        {
            foreach(var player in players)
            {
                RegisterPlayerSession(player.clientId, player.SessionID.ToString()); //register lobby player data
            }
        }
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
       

    }

    private void OnPlayerDisconnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;

        int i = lobbyManager.FindPlayerIndex(clientId);

        if (i == -1) return;

        LobbyPlayerData player = players[i];

        savedSessions[player.SessionID] = player;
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

    public void UpdatePlayerRecord(LobbyPlayerData player)
    {

        if (!NetworkManager.Singleton.IsServer) return;

        int i = lobbyManager.FindPlayerIndex(player.clientId); //for loop - finds the client index

        if (i == -1) return; //if couldnt find the client, return
       
        players[i] = player; //update clients data
            
    }

    public void RegisterPlayerSession(ulong clientId, string sessionId)
    {
        if (!NetworkManager.Singleton.IsServer) return;

        int i = lobbyManager.FindPlayerIndex(clientId);

        if (i == -1) return;

        LobbyPlayerData player = players[i];

        player.SessionID = sessionId;

        if (savedSessions.TryGetValue(sessionId, out LobbyPlayerData savedPlayer))
        {
            player.name = savedPlayer.name;
            player.score = savedPlayer.score;
            player.kills = savedPlayer.kills;
            player.deaths = savedPlayer.deaths;

            players[i] = player; //save changes

            UnityEngine.Debug.Log($"Found returning player: {player.name}, " +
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


    public string GetSessionID()
    {
        return sessionID;
    }

    public bool TryGetSavedSession(string sessionID, out LobbyPlayerData player)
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
         SceneManager.LoadScene("Main Menu");
        showUI();
       

    }
  



    //public void IsReady()
    //{
    //    localPlayer.setReadyRpc(!localPlayer.isReady.Value);
    //    showUI();
    //}

}
