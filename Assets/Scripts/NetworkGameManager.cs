using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Collections;
using Unity.Netcode; 
using UnityEngine; 
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.SocialPlatforms.Impl;
using static PlayerNetworkData;

public class NetworkGameManager : MonoBehaviour
{
    public enum gameState { GAMEINPROGRESS, MAPSELECTION }

    public gameState state;

    private int scoreToWin = 20;
    private bool gameOver;

    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private TMP_Text SpectatorText;
    [SerializeField] private GameObject StopUI;
    [SerializeField] private GameObject StartUI;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private TMP_Text leaderboardText;
    private PlayerNetworkData[] currentPlayers;
    public PlayerNetworkData localPlayer;
    private Dictionary<ulong, PlayerData> connectedPlayers = new Dictionary<ulong, PlayerData>();
    private Dictionary<ulong, PlayerData> disconnectedPlayers = new Dictionary<ulong, PlayerData>();


    private LobbyManager lobbyManager;
    private PlayerNetworkData playerNetwork;
    [SerializeField] private float enemyRespawnDelay = 3f;
    private bool isConnected;
    private bool roundStarted = false;
    public bool RoundStarted => roundStarted;

 
    private void Start()
    {
        playerNetwork = GetComponent<PlayerNetworkData>();
    }
    
    private void Awake()
    {
    
    }
    private void OnEnable()
    {
        if (NetworkManager.Singleton == null) return;

        NetworkManager.Singleton.OnClientConnectedCallback += OnPlayerConnected;
    }

    private void OnDisable()
    {
        if (NetworkManager.Singleton == null) return;
        
        NetworkManager.Singleton.OnClientConnectedCallback -= OnPlayerConnected;
    }

    private void OnPlayerConnected(ulong clientId)
    {
        Debug.Log("[player connected through networkGameManager");
        if (!NetworkManager.Singleton.IsServer) return;
    
        if (RoundStarted)
        {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client))
            {
                if (client.PlayerObject != null) {
                
                    PlayerNetworkData player = client.PlayerObject?.GetComponent<PlayerNetworkData>();

                    if (player != null) player.SetPlaying(); //Restore playing when reconnecting
                    
                }
            }
        }
       
    }

    public void Update()
    {
        if (leaderboardText == null)
            return;

        StateController();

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
 
    private void StateController()
    {
        int alivePlayers = 0;
        PlayerNetworkData winner = null;

        foreach (PlayerNetworkData player in currentPlayers)
        {
            if (player.isAlive.Value && player.playerState.Value == PlayerNetworkData.PlayerState.INGAME)
            {
                alivePlayers++;
                winner = player;
            }

            if(alivePlayers == 1)
            {
                //STATE = ROUNDOVER(WINNER)????
            }
        }
    }
    [Rpc(SendTo.Server)]
    private void ChangeGameStateRpc(gameState state)
    {

    }
    public void ShowSpectatorUI()
    {
        if (SpectatorText == null) return;

        SpectatorText.text = "";

        SpectatorText.text = localPlayer.GetSpectatorText();

  
    }


    //Lab out dated code -> 

    //public void CheckAllPlayersReady()
    //{
    //    if (!NetworkManager.Singleton.IsServer || roundStarted) return;
    //    if (NetworkManager.Singleton.ConnectedClients.Count < 2) return;

    //    foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
    //    {

    //        if (client.PlayerObject == null) return; 

    //        PlayerNetworkData player = client.PlayerObject.GetComponent<PlayerNetworkData>();

    //        if (player == null || !player.isReady.Value) return;
    //    }
    //    roundStarted = true;

    //    SpawnEnemy();

    //    foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
    //    {
    //        if (client.PlayerObject == null) continue;
    //        PlayerNetworkData player = client.PlayerObject.GetComponent<PlayerNetworkData>();

    //        if (player != null) player.SetPlaying();
    //    }

    //    UnityEngine.Debug.Log("All Players ready unc ");

    //}

    public void RegisterPlayerMidGame(ulong clientId)
    {
        Debug.Log("Registering Player...");
        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client))
        {
            PlayerNetworkData player = client.PlayerObject?.GetComponent<PlayerNetworkData>();

            if (player != null)
            {
                player.SetPlaying();

                player.playerState.Value = PlayerNetworkData.PlayerState.SPECTATOR;
            }
        }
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

    private void showUI()
    {
        StartUI.SetActive(!isConnected);
        StopUI.SetActive(isConnected);
    }
    public void StopConnection()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
            isConnected = false;
            SceneManager.LoadScene("Main Menu");
            showUI();

        }
    }
  



    //public void IsReady()
    //{
    //    localPlayer.setReadyRpc(!localPlayer.isReady.Value);
    //    showUI();
    //}



}
