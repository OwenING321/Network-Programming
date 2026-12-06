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
using UnityEngine.UI;
using static NetworkGameManager;
using static PlayerNetworkData;
using static UnityEditor.Experimental.GraphView.GraphView;
using static UnityEngine.CullingGroup;

public class NetworkGameManager : NetworkBehaviour
{
    public enum gameState { GAMEINPROGRESS, ROUNDOVER, STARTGAME, MATCHOVER }

    public enum UpgradeType {NULL, BULLETINCREASE1, BULLETINCREASE3, WEAPONUNLOCKSHOTGUN, WEAPONUNLOCKSNIPER, FIRERATEINCREASE, WEAPONUNLOCKSMG, INCREASESHOTGUNBULLET3 }
    public UpgradeType upgradeType1; //used in PlayerNetworkData to pass the current UpgradeType to the button
    public UpgradeType upgradeType2; //used in PlayerNetworkData to pass the current UpgradeType to the button

    List<UpgradeType> tier2Upgrades = new()
    {
        UpgradeType.BULLETINCREASE1,
        UpgradeType.FIRERATEINCREASE,
        UpgradeType.WEAPONUNLOCKSMG
    };
    List<UpgradeType> tier3Upgrades = new()
    {
        UpgradeType.BULLETINCREASE3,
         UpgradeType.INCREASESHOTGUNBULLET3,
        UpgradeType.WEAPONUNLOCKSHOTGUN,
        UpgradeType.WEAPONUNLOCKSNIPER
    };

    public NetworkVariable<gameState> state;

    private float scoreToWin = 5f;
    private bool gameOver;

    [SerializeField] private GameObject backToLobbyButton;
    [SerializeField] private GameObject MatchOverPanel;
    [SerializeField] private GameObject RoundOverPanel;
    [SerializeField] private TMP_Text RoundStatText;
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
    private NetworkVariable<float> timeRemaining = new NetworkVariable<float>(60f);
    private NetworkVariable<float> upgradeTimRemaining = new NetworkVariable<float>(0f);
    private float timer;
    private LobbyManager lobbyManager;
    private PlayerNetworkData playerNetwork;
    [SerializeField] private float enemyRespawnDelay = 3f;
    //private bool isConnected;
    private bool roundStarted = false;
    //private bool roundJustStarted = false;
    public bool RoundStarted => roundStarted;
    private List<PlayerNetworkData> rankedPlayers;
    private bool upgradesGenerated;
  
     public GameObject UpgradePanel;
     public GameObject WaitingForOthersPanel;
    [SerializeField] private TMP_Text tierText; //used when choosing Upgrade
    [SerializeField] private TMP_Text waitingText; //used when waiting for others to decide upgrades
     public TMP_Text button1Text;
    public TMP_Text button2Text;

    public void StartGame()
    {
        ChangeState(gameState.STARTGAME);

        playerNetwork = GetComponent<PlayerNetworkData>();
        timer = 0;
        SetGameDisplayRpc();
        upgradeType1 = UpgradeType.NULL;
        upgradeType2 = UpgradeType.NULL;
    }

    public void ToggleUpgradePanel(bool status,  int placement = 0, UpgradeTier tier = UpgradeTier.tier0)
    {
       UpgradePanel.SetActive(status);

        if(status == true)
        {
            tierText.text = $"Placement: {placement} / {rankedPlayers.Count}  \n Upgrade Tier: {tier}";  //Placement: 2/4 Upgrade Tier: tier2
        }
    }
    public void ToggleWaitingPanel(bool status)
    {
        WaitingForOthersPanel.SetActive(status);
    }


    private void OnEnable()
    {
        if (NetworkManager.Singleton != null)
        NetworkManager.Singleton.OnClientConnectedCallback += OnPlayerConnected;
    }

    private void OnDisable()
    {
        if (NetworkManager.Singleton != null)
        NetworkManager.Singleton.OnClientConnectedCallback -= OnPlayerConnected;
    }

    public override void OnNetworkSpawn()
    {
       
        timeRemaining.OnValueChanged += OnTimerValueChanged;
        upgradeTimRemaining.OnValueChanged += OnTimerValueChanged;
        state.OnValueChanged += OnStateChanged;

    }

    public override void OnNetworkDespawn()
    {

        timeRemaining.OnValueChanged -= OnTimerValueChanged;
        upgradeTimRemaining.OnValueChanged -= OnTimerValueChanged;
        state.OnValueChanged -= OnStateChanged;
    }

    private void OnTimerValueChanged(float previousValue, float newValue)
    {
        UpdateGameDisplay();
    }
  



    private void OnPlayerConnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;

        if (RoundStarted) //join as a Spectator if the Round has already started
        {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client))
            {
                if (client.PlayerObject != null) {

                    PlayerNetworkData player = client.PlayerObject?.GetComponent<PlayerNetworkData>();

                    if (player != null) player.playerState.Value = PlayerNetworkData.PlayerState.SPECTATOR; 

                }
            }
        }

    }

    [Rpc(SendTo.Everyone)]
    private void SetGameDisplayRpc() //Set game UI to how it should look like in game
    {

        if (IsServer)
        {
            timeRemaining.Value = 10f;
            upgradeTimRemaining.Value = 10f;
            if (RoundOverPanel != null)
                RoundOverPanel.SetActive(true); //Show Results even outside of gameplay on server side
        }
        
        if(RoundOverPanel != null)
        RoundOverPanel.SetActive(false);

        if(Chat != null)
        Chat.SetActive(true);

        if(Leaderboard != null)
        Leaderboard.SetActive(true);

        if(UpgradePanel != null)
        ToggleUpgradePanel(false);

        if (WaitingForOthersPanel != null)
         ToggleWaitingPanel(false);

        if(backToLobbyButton != null)
        backToLobbyButton.SetActive(false);
        upgradesGenerated = false;
       
        //hasChosenUpgrade = false;

        if (TimeText == null) return;
        string timeStatus = $"Round over in: {timeRemaining.Value}";

        TimeText.text = timeStatus;
    }

    public void Update()
    {
        if (leaderboardText == null)
            return;

        if (Keyboard.current.lKey.wasPressedThisFrame)
        {
            Debug.Log("Current upgrade state " + upgradesGenerated);
        }
    

        if (IsServer && state.Value == gameState.GAMEINPROGRESS) //only server deals with Coutdown for game
        {
            RoundCountDown();
        }
        if (IsServer && state.Value == gameState.ROUNDOVER) //only server deals with Coutdown for weapon upgrades
        {
            UpgradeCountDown();
        }
  

        if (IsServer && state.Value == gameState.ROUNDOVER && CheckEveryoneUpgraded())
        {
            ChangeState(gameState.STARTGAME);
            return;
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

           float score = player.CalculateScore();
           

            leaderboard += $"{i+1}. {player.PlayerName.Value}({score}) \n"; //1. Owen (4)
        }

        leaderboardText.text = leaderboard;

    }
    private void RoundCountDown() //Game Timer
    {

        if (TimeText == null) return;

        timer += Time.deltaTime;

        if (timer >= 1f)
        {
            timer = 0f;
            timeRemaining.Value--;
         
        }

        if (timeRemaining.Value <= 0)
        {
            ChangeState(gameState.ROUNDOVER);
        }
    }
    private void UpgradeCountDown() //Upgrade selection Timer
    {
        if (TimeText == null) return;

        timer += Time.deltaTime;

        if (timer >= 1f)
        {

            timer = 0f;
            upgradeTimRemaining.Value--;

        }
         
        if (upgradeTimRemaining.Value <= 0) //Only give a certain amount of time for upgrades
        {
            ChangeState(gameState.STARTGAME);
        }
    }


    private void UpdateGameDisplay()
    {

        if(state.Value == gameState.GAMEINPROGRESS) 
        TimeText.text = $"Round over in: {timeRemaining.Value}";

        if(state.Value == gameState.ROUNDOVER)
       TimeText.text = $"Upgrade time over in: {upgradeTimRemaining.Value}";

    }

    private void OnStateChanged(gameState previousValue, gameState newValue)
    {
        ChangeGameState(newValue);
    }
    private void ChangeState(gameState newValue) //Triggers OnStateChanged
    {
        if (!IsServer) return;
        state.Value = newValue;
    }

    private void ChangeGameState(gameState gamestate)
    {
      
        switch (state.Value)
        {
            case gameState.ROUNDOVER:
                TimeText.text = "";

                if (!IsServer) return;
             
                TurnOffGamePlayUI();
                CalculatePlayerRanks();
                DisplayRoundOverUI();
               
                break;

            case gameState.GAMEINPROGRESS:

                
                break;

            case gameState.STARTGAME:

                ResetGame();
                SetGameDisplayRpc();
             
                //after setting everything up, game in progress
                
                ChangeState(gameState.GAMEINPROGRESS);


                break;


            case gameState.MATCHOVER:
                TurnOffGamePlayUI();
                DisplayMatchStatsRpc(); //Send Results to Everyone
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

    public void ReturnToLobby()
    {
        if (!IsServer) return;
        
        NetworkManager.SceneManager.LoadScene("Lobby", LoadSceneMode.Single);          
      
    }

    [Rpc(SendTo.Everyone)]
    private void DisplayMatchStatsRpc()
    {
        ToggleUpgradePanel(false);
        ToggleWaitingPanel(false);

        RoundOverPanel.SetActive(false);
        MatchOverPanel.SetActive(true);

        Leaderboard.SetActive(true);

        //Set Leaderboard to be centered
        RectTransform rectTransform = Leaderboard.GetComponent<RectTransform>();

        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;

        backToLobbyButton.SetActive(true);

    }

    private void DisplayRoundOverUI()
    {
        RoundOverPanel.SetActive(true); //Server Side (waiting for players to finish upgrades)
    }


    private void CalculatePlayerRanks()
    {
        if (upgradesGenerated) return;


        RoundStatText.text = ""; 

        for (int i = 0; i < rankedPlayers.Count; i++)
        {
            PlayerNetworkData player = rankedPlayers[i];

            if (player.playerState.Value == PlayerNetworkData.PlayerState.SPECTATOR) continue;

            float score = player.CalculateScore();

            if (IsServer)
            {
                player.Placement.Value = i + 1;
                player.Score.Value += score;
            }

            RoundStatText.text += $"{i + 1}. {player.PlayerName.Value}({score}) \n"; // Server displays this

          

            if (player.Score.Value >= scoreToWin) //network Variable score is for overall score, local varaible score is for currentRound score
            {
                ChangeState(gameState.MATCHOVER);

                //reset player Data
                player.ownedUpgrades.Clear();
                player.currentTier.Value = UpgradeTier.tier0;
                player.hasChosenUpgrade.Value = false;

                break;
            }
      
            if (i == 0) //if 1st
            {
               
                player.currentTier.Value = UpgradeTier.tier1; //trigger OnTierChange in playerNetworkData

                if (IsServer)
                {
                    player.hasChosenUpgrade.Value = true; // forced as true as he doesnt get an upgrade
                }
                

            }
            else if (i == 1) //if 2nd
            {
                List<UpgradeType> availableUpgrades = GetAvailableUpgradesTier2(player); //adds all available abilities to list
                GenerateUpgradeChoices(player, availableUpgrades);                       //creates choices using the available abilities 
                player.currentTier.Value = UpgradeTier.tier2;                           //trigger OnTierChange in playerNetworkData
                
            }

            else //if 3rd or worse
            {
                List<UpgradeType> availableUpgrades = GetAvailableUpgradesTier3(player);//adds all available abilities to list
                GenerateUpgradeChoices(player, availableUpgrades);                      //creates choices using the available abilities 
                player.currentTier.Value = UpgradeTier.tier3;                           //trigger OnTierChange in playerNetworkData
                
            }   
        }
        upgradesGenerated = true;
    }

    //---> Helpers for filtering which upgrades havent been chosen yet
    private List<UpgradeType> GetAvailableUpgradesTier2(PlayerNetworkData player)
    {
        List<UpgradeType> available = new List<UpgradeType>(tier2Upgrades); // New list that only has the tier 2 upgrades 

        Debug.Log("Owned upgrades:");
        Debug.Log("Player:" + player.ownedUpgrades);
        Debug.Log("Player owns this many upgrades:" + player.ownedUpgrades.Count); 
        foreach (int ownedUpgrade in player.ownedUpgrades) // remove the upgrades that are in the ownedUpgrades list from the availability list so they cant be chosen again
        {
            UpgradeType upgrade = (UpgradeType)ownedUpgrade;
            Debug.Log(upgrade);
            available.Remove(upgrade);
        }
        return available;
    }

    private List<UpgradeType> GetAvailableUpgradesTier3(PlayerNetworkData player)
    {
        List<UpgradeType> available = new List<UpgradeType>(tier3Upgrades); // New list that only has the tier 2 upgrades 

        foreach (int ownedUpgrade in player.ownedUpgrades) // remove the upgrades that are in the ownedUpgrades list from the availability list so they cant be chosen again
        {
            UpgradeType owned = (UpgradeType)ownedUpgrade;
            available.Remove(owned);
        }
        return available;
    }

    private void GenerateUpgradeChoices(PlayerNetworkData player, List<UpgradeType> availableUpgrades)
    {
        
       if (availableUpgrades.Count <= 0)// if no more upgrades are available, just set it to nothing
        {
            player.UpgradeChoice1.Value = UpgradeType.NULL;
            player.UpgradeChoice2.Value = UpgradeType.NULL;
            return;
        }

        var random = new System.Random();
        UpgradeType choice1 = availableUpgrades[random.Next(availableUpgrades.Count)];

        availableUpgrades.Remove(choice1); //makes sure button 2 isnt the same upgrade as button 1

        UpgradeType choice2 = availableUpgrades[random.Next(availableUpgrades.Count)];

       
        //choices decided on server, not client

        player.UpgradeChoice1.Value = choice1; 
        player.UpgradeChoice2.Value = choice2;

       
    }

    public void Button1Pressed()
    {


        localPlayer.SelectUpgradeRpc(upgradeType1);

        localPlayer.PlayerUpgradedRpc(); //Make everyone know the player has selected an upgrade

        ToggleUpgradePanel(false);
        ToggleWaitingPanel(true);

    }

    public void Button2Pressed()
    {
        localPlayer.SelectUpgradeRpc(upgradeType2);

        localPlayer.PlayerUpgradedRpc(); //Make everyone know the player has selected an upgrade

        ToggleUpgradePanel(false);
        ToggleWaitingPanel(true);

       
    }

 
    private bool CheckEveryoneUpgraded()
    {
        if (rankedPlayers == null || rankedPlayers.Count <= 1) return false;


        foreach (var player in rankedPlayers)
        {
            if (player.playerState.Value == PlayerState.SPECTATOR) continue; //skip spectators

            if (!player.hasChosenUpgrade.Value) return false; //players are marked as ready in UpgradeChanges
        }
        return true;

    }

    public void RegisterPlayerMidGame(ulong clientId, FixedString64Bytes sessionId, FixedString64Bytes name)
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

    private void ResetGame()
    {
        if (currentPlayers == null) return;

        SpawnManager spawnManager = FindFirstObjectByType<SpawnManager>();

        if (spawnManager == null) return;

        foreach (PlayerNetworkData player in currentPlayers) 
        {
            
            if (player.playerState.Value == PlayerState.SPECTATOR)//Bring Specators back
            {
                player.playerState.Value = PlayerState.INGAME;
            }

            player.hasChosenUpgrade.Value = false; //set votes to false

            Transform spawnPoint = spawnManager.GetRandomSpawnPoints();
            if (spawnPoint == null) continue;

            player.damageCount.Value = 0; //Set important values to 0
            player.deathCount.Value = 0;
            player.Health.Value = 100;

            player.TeleportPlayerRpc(spawnPoint.position); //Set them to a random spawnPoint
             
        }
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

    //private void showUI()
    //{
    //  //  StartUI.SetActive(!isConnected);
    //    //StopUI.SetActive(isConnected);
    //}
    public void StopConnection()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
            //isConnected = false;
            SceneManager.LoadScene("Main Menu");
           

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
