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
using UnityEngine.SocialPlatforms;
using UnityEngine.SocialPlatforms.Impl;
using static NetworkGameManager;
using static PlayerNetworkData;

public class NetworkGameManager : NetworkBehaviour
{
    public enum gameState { GAMEINPROGRESS, ROUNDOVER, MATCHOVER, UPGRADETIME, MAPSELECTION }

    public gameState state;

    private int scoreToWin = 20;
    private bool gameOver;


    [SerializeField] private GameObject RoundOverPanel;
    [SerializeField] private TMP_Text RoundOverText;
    [SerializeField] private TMP_Text SpectatorText;
    [SerializeField] private GameObject Chat;
    [SerializeField] private GameObject Leaderboard;
    [SerializeField] private TMP_Text TimeText;
 
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private TMP_Text leaderboardText;
    private PlayerNetworkData[] currentPlayers;
    public PlayerNetworkData localPlayer;
    private Dictionary<ulong, PlayerData> connectedPlayers = new Dictionary<ulong, PlayerData>();
    private Dictionary<ulong, PlayerData> disconnectedPlayers = new Dictionary<ulong, PlayerData>();
    public NetworkVariable<float> timeRemaining = new NetworkVariable<float>(60f);
    private float timer;
    private LobbyManager lobbyManager;
    private PlayerNetworkData playerNetwork;
    [SerializeField] private float enemyRespawnDelay = 3f;
    private bool isConnected;
    private bool roundStarted = false;
    public bool RoundStarted => roundStarted;
    private List<PlayerNetworkData> rankedPlayers;

        [SerializeField] public GameObject Tier1Panel;
    [SerializeField] public GameObject Tier2Panel;
    [SerializeField] public GameObject Tier3Panel;
  

    private void Start()
    {
        playerNetwork = GetComponent<PlayerNetworkData>();
        timer = 0;
        SetGameDisplay();
    }

    private void TurnOffUpgradePanels()
    {

        Tier1Panel.SetActive(false);
        Tier2Panel.SetActive(false);
        Tier3Panel.SetActive(false);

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

    public override void OnNetworkSpawn()
    {
        timeRemaining.OnValueChanged += OnTimerValueChanged;
    }

    public override void OnNetworkDespawn()
    {
        timeRemaining.OnValueChanged -= OnTimerValueChanged;
    }

    private void OnTimerValueChanged(float previousValue, float newValue)
    {
        UpdateGameDisplay();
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
    private void SetGameDisplay()
    {
        timer = 0;
        timeRemaining.Value = 10f;
        if (TimeText == null) return;
        RoundOverPanel.SetActive(false);
        Chat.SetActive(true);
        Leaderboard.SetActive(true);
        TurnOffUpgradePanels();
        string timeStatus = $"Round over in: {timeRemaining.Value}";

        TimeText.text = timeStatus;
    }
    public void Update()
    {
        if (leaderboardText == null)
            return;

        if (state == gameState.GAMEINPROGRESS)
        {
            RoundCountDown();
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient && !NetworkManager.Singleton.IsHost)
        {
            NetworkManager.Singleton.Shutdown(); //if escape was pressed and was the client
        }

        UpdateLeaderboard();
      

    }

    private void UpdateLeaderboard()
    {
        currentPlayers = FindObjectsByType<PlayerNetworkData>(FindObjectsSortMode.None); //find every player with PlayerNetworkData

        rankedPlayers = currentPlayers.OrderByDescending(player => player.CalculateScore()).ToList(); //sort players high to low based off score

        string leaderboard = "";

        for (int i = 0; i < rankedPlayers.Count; i++)
        {
            PlayerNetworkData player = rankedPlayers[i];

           int score = player.CalculateScore();
           

            leaderboard += $"{i+1}. {player.PlayerName.Value}({score}) \n"; //1. Owen (4)
        }

        leaderboardText.text = leaderboard;

    }
    private void RoundCountDown()
    {

        if (TimeText == null) return;

        timer += Time.deltaTime;

        if (timer >= 1f)
        {

            timer = 0f;
            timeRemaining.Value--;

            Debug.Log(timeRemaining.Value);

        }

        if (timeRemaining.Value <= 0)
        {
            ChangeGameStateRpc(gameState.ROUNDOVER);
        }
    }

   
    private void UpdateGameDisplay()
    {


        TimeText.text = $"Round over in: {timeRemaining.Value}";


    }

    [Rpc(SendTo.Server)]
    private void ChangeGameStateRpc(gameState gamestate)
    {
        ChangeGameState(gamestate);
    }

    private void ChangeGameState(gameState gamestate)
    {
        state = gamestate;

        switch (state)
        {
            case gameState.ROUNDOVER:

                TurnOffGamePlayUI();
                CalculatePlayerRanks();
                DisplayRoundOverUI();

            break;

            case gameState.GAMEINPROGRESS:

               
                break;

            case gameState.UPGRADETIME:

                
                //if(localPlayer.currentTier.Value == UpgradeTier.tier1)
                //{
                //    Tier1Reward();
                //}
                //if (localPlayer.currentTier.Value == UpgradeTier.tier2)
                //{
                //    Tier2Reward();
                //}
                //if (localPlayer.currentTier.Value == UpgradeTier.tier3)
                //{
                //    Tier3Reward();
                //}

                break;

            case gameState.MATCHOVER:
                TurnOffGamePlayUI();
                DisplayRoundOverUI();
                break;
        }
    }
    public void ShowSpectatorUI()
    {
        if (SpectatorText == null) return;

        SpectatorText.text = "";

        SpectatorText.text = localPlayer.GetSpectatorText();


    }

    private void DisplayRoundOverUI()
    {
       
        RoundOverPanel.SetActive(true); //Server Side (waiting for players to finish upgrades)
    }

    private void CalculatePlayerRanks()
    {

        RoundOverText.text = "";

        for (int i = 0; i < rankedPlayers.Count; i++)
        {
            PlayerNetworkData player = rankedPlayers[i];

            int score = player.CalculateScore();

            RoundOverText.text += $"{i + 1}. {player.PlayerName.Value}({score}) \n"; //1. Owen (4)


            if (player.Score.Value >= 15) //network Variable score is for overall score, local varaible score is for currentRound score
            {
                state = gameState.MATCHOVER;
                break;
            }
      
            if (i == 0) //if 1st
            {
                player.currentTier.Value = UpgradeTier.tier1; //trigger OnTierChange in playerNetworkData

            }
            else if (i == 1) //if 2nd
            {
                player.currentTier.Value = UpgradeTier.tier2;//trigger OnTierChange in playerNetworkData
            }

            else //if 3rd or worse
            {
                player.currentTier.Value = UpgradeTier.tier3; //trigger OnTierChange in playerNetworkData
            }
            
        }

        ChangeGameStateRpc(gameState.UPGRADETIME); //After delegating player tiers based off their performance, give them appropriate upgrades
    }
    //private void Tier1Reward()
    //{
    //    Debug.Log("Winner Upgrades (not good lol)");
    //}
    //private void Tier2Reward()
    //{
    //    Debug.Log("2nd place Upgrades (decent i guess)");
    //}
    //private void Tier3Reward()
    //{
    //    Debug.Log("EW (decent i guess)");
  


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
      //  StartUI.SetActive(!isConnected);
        //StopUI.SetActive(isConnected);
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

    private void TurnOffGamePlayUI()
    {
        Chat.SetActive(false);
        Leaderboard.SetActive(false);
        
    }


    //public void IsReady()
    //{
    //    localPlayer.setReadyRpc(!localPlayer.isReady.Value);
    //    showUI();
    //}



}
