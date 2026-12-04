using System.Collections;
using System.Collections.Generic;
using System.Xml.Serialization;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor.EventSystems;
using UnityEditor.Experimental.GraphView;
using UnityEditor.Networking.PlayerConnection;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static NetworkGameManager;
using static PlayerNetworkData;
using static UnityEngine.CullingGroup;

public class PlayerNetworkData : NetworkBehaviour
{

    public enum UpgradeTier
    {
        tier0, tier1, tier2, tier3
    }

    public NetworkVariable<UpgradeTier> currentTier = new NetworkVariable<UpgradeTier>(UpgradeTier.tier0); //default to 0 so the OnChange is triggered
    public NetworkList<int> ownedUpgrades; // List of Upgrades selected by players
    [SerializeField] private TMP_Text playerInfoText;
    [SerializeField] private TMP_Text playerScoreText;

    [SerializeField] private TMP_Text playerHealthBarText;
    [SerializeField] private Image healthBar;


    private TMP_Text playerSpectatingText;
    public PlayerNetworkData currentSpectatedPlayer;

    public enum PlayerState { LOBBY, INGAME, MAPSELECTION, SPECTATOR }

    public NetworkVariable<PlayerState> playerState = new(PlayerState.LOBBY);

    public NetworkVariable<FixedString64Bytes> PlayerName = new NetworkVariable<FixedString64Bytes>("Player"); // NetworkVariables keep the sync

    public NetworkVariable<int> Health = new NetworkVariable<int>(100);

    public NetworkVariable<float> Score = new NetworkVariable<float>(0);
    public NetworkVariable<int> deathCount = new NetworkVariable<int>(0);
    public NetworkVariable<float> damageCount = new NetworkVariable<float>(0);
    public NetworkVariable<int> Placement = new NetworkVariable<int>(0);

    public NetworkVariable<int> CurrentSkinIndex = new NetworkVariable<int>(0);

    public NetworkVariable<bool> isReady = new NetworkVariable<bool>(false);
    public NetworkVariable<bool> hasChosenUpgrade = new NetworkVariable<bool>(false);

    public NetworkVariable<bool> isPlaying = new NetworkVariable<bool>(false);

    public NetworkVariable<float> facingAngle = new NetworkVariable<float>(0f); //stores facing angle

    public NetworkVariable<int> Ammo = new NetworkVariable<int>(0);

    public NetworkVariable<bool> isAlive = new NetworkVariable<bool>(true);

    public NetworkVariable<float> respawnTime = new NetworkVariable<float>(0);

    public NetworkVariable<UpgradeType> UpgradeChoice1 = new();
    public NetworkVariable<UpgradeType> UpgradeChoice2 = new();
    private float respawnTimer;
    [SerializeField] private float respawnDelay = 2f;
    private int maxHealth = 100;
    [SerializeField] private Transform playerVisual;
    [SerializeField] private Sprite[] availableSkins;

    //[SerializeField] private SpriteRenderer ownerPlayer;

    [SerializeField] private GameObject localPlayerMarker;
    private LobbyManager lobbyManager;
    private bool hasRecievedName;
   // private NetworkGameManager networkGameManager;
    private void Start()
    {
        playerSpectatingText = GameObject.Find("SpectatorText")?.GetComponent<TMP_Text>();
    }

    private void Awake()
    {
     ///  networkGameManager = FindAnyObjectByType<NetworkGameManager>();
        GetLobbyManager();
    
    }


    private void GetLobbyManager() //Its important and might not be retreved on awake
    {
      
        if (lobbyManager == null)
        {
            lobbyManager = LobbyManager.Instance;
        }
    }


    private void Update()
    {
        if(IsOwner && !hasRecievedName) 
        {
            string requestedName = SessionData.Instance.playerName;
            NetworkGameManager gameManager = FindFirstObjectByType<NetworkGameManager>();
            MenuManager menuManager = GetComponent<MenuManager>();
            

            if (string.IsNullOrWhiteSpace(requestedName))
            {
                requestedName = SessionData.Instance != null ? SessionData.Instance.playerName : $"Player {OwnerClientId}"; //name or player id
            }
            PlayerJoinRpc(new FixedString64Bytes(SessionData.Instance.sessionId), new FixedString64Bytes(requestedName));

            hasRecievedName = true;
        }

        if (!isAlive.Value)
        {
            UpdateRespawnDisplay();
        }

        if (IsOwner && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            toggleReadyRpc();
        }

        if(IsOwner && Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
        {
            ChangeStateRpc(PlayerState.SPECTATOR); //TEST FEATURE, NOT IN FULL GAME
        }

        if (!IsServer)
            return;

        if (!isAlive.Value && NetworkManager.ServerTime.Time >= respawnTime.Value)
        {
            Respawn();
        }
    }


    public override void OnNetworkSpawn() //when the connection is made
    {
        hasRecievedName = false;

        if (localPlayerMarker != null)
            localPlayerMarker.SetActive(IsOwner); 

        SceneManager.sceneLoaded += OnSceneLoaded;
        facingAngle.OnValueChanged += OnFacingAngleChanged;
        PlayerName.OnValueChanged += OnNameChanged;
        isReady.OnValueChanged += OnBoolValueChanged;
        isPlaying.OnValueChanged += OnPlayingValueChanged;
        Health.OnValueChanged += OnHealthValueChanged;
        Score.OnValueChanged += OnFloatValueChanged;
        damageCount.OnValueChanged += OnFloatValueChanged;
        CurrentSkinIndex.OnValueChanged += OnSkinChanged;
        Ammo.OnValueChanged += OnIntValueChanged;
        isAlive.OnValueChanged += OnAliveChanged;
        playerState.OnValueChanged += OnStateChanged;
        deathCount.OnValueChanged += OnIntValueChanged;
        currentTier.OnValueChanged += OnTierChanged;
        UpgradeChoice1.OnValueChanged += OnChoice1Changed;
        UpgradeChoice2.OnValueChanged += OnChoice2Changed;
        Placement.OnValueChanged += OnPlacementChanged;
        hasChosenUpgrade.OnValueChanged += OnBoolValueChanged;

        UpdatePlayerDisplay();
        UpdateAliveDisplay();
        ApplyFacingValue(facingAngle.Value);
        ApplySkin(CurrentSkinIndex.Value);
    }

    public override void OnNetworkDespawn()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        PlayerName.OnValueChanged -= OnNameChanged;
        isReady.OnValueChanged -= OnBoolValueChanged;
        isPlaying.OnValueChanged -= OnPlayingValueChanged;
        Health.OnValueChanged -= OnHealthValueChanged;
        Score.OnValueChanged -= OnFloatValueChanged;
        damageCount.OnValueChanged -= OnFloatValueChanged;
        CurrentSkinIndex.OnValueChanged -= OnSkinChanged;
        deathCount.OnValueChanged -= OnIntValueChanged;
        facingAngle.OnValueChanged -= OnFacingAngleChanged;
        Ammo.OnValueChanged -= OnIntValueChanged;
        isAlive.OnValueChanged -= OnAliveChanged;
        playerState.OnValueChanged -= OnStateChanged;
        currentTier.OnValueChanged -= OnTierChanged;
        UpgradeChoice1.OnValueChanged -= OnChoice1Changed;
        UpgradeChoice2.OnValueChanged -= OnChoice2Changed;
        Placement.OnValueChanged -= OnPlacementChanged;
        hasChosenUpgrade.OnValueChanged -= OnBoolValueChanged;
    }



    private void OnSkinChanged(int previousIndex, int newIndex)
    {
        ApplySkin(newIndex);
    }

    private void ApplySkin(int skinIndex)
    {
        if (playerVisual == null || availableSkins == null)
            return;

        if (skinIndex < 0 || skinIndex >= availableSkins.Length)
            return;

        SpriteRenderer spriteRenderer = playerVisual.GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
            spriteRenderer = playerVisual.GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
            spriteRenderer.sprite = availableSkins[skinIndex];
    }

   

    [Rpc(SendTo.Server)]
    public void ChangeStateRpc( PlayerState state)
    {
        playerState.Value = state;
    }

    private void SetCamera()
    {
       
        CameraFollow cameraFollow = Camera.main.GetComponent<CameraFollow>();

        if (playerState.Value == PlayerState.INGAME)
        {
            cameraFollow.SetTarget(transform);
        }
        else
        {
            PlayerNetworkData target = FindNextSpectateTarget();
            if (target == null) return; // if no player can be specated return

            cameraFollow.SetTarget(target.transform);
            currentSpectatedPlayer = target;

            NetworkGameManager gameManager = FindFirstObjectByType<NetworkGameManager>();
            gameManager.ShowSpectatorUI();
        }
       
    }

    public string GetSpectatorText()
    {
        if (playerState.Value != PlayerState.SPECTATOR)
            return "";

        if (currentSpectatedPlayer == null)
            return "No player to spectate";

        return $"Spectating {currentSpectatedPlayer.PlayerName.Value}";
    }

    private PlayerNetworkData FindNextSpectateTarget()
    {

        PlayerNetworkData[] players = FindObjectsByType<PlayerNetworkData>(FindObjectsSortMode.None);


        foreach (PlayerNetworkData player in players)
        {
            if (player.playerState.Value == PlayerState.INGAME && player.isAlive.Value)
            {
                return player;
    
            }
        }
        return null;
    }

    private void MoveToSpectatorBox() //when in spectate state, move to spectator box
    {
        SpawnManager spawnManager = FindFirstObjectByType<SpawnManager>();

        Transform spectatorPos = spawnManager.SpectatorSpawnPoint();

        transform.position = spectatorPos.position;
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {

        Debug.Log($"Unity sceneLoaded: {scene.name}, mode={mode}");

        if (!IsOwner) return;
        

            SetCamera();

            NetworkGameManager gameManager = FindFirstObjectByType<NetworkGameManager>();
            MenuManager menuManager = GetComponent<MenuManager>();
          


            if (scene.name == "Lobby")
                return; // The lobby name RPC already sets the lobby list name.

         
            gameManager.localPlayer = this; // manager knows which player belongs to local client


            string requestedName = SessionData.Instance.playerName;

            if (string.IsNullOrWhiteSpace(requestedName))

                requestedName = SessionData.Instance != null ? SessionData.Instance.playerName : $"Player {OwnerClientId}"; //name or player id

            if (IsServer)
            {
                transform.position = new Vector3(5, 0, 0f);
            }

        
    }

    public void SetPlaying()
    {
        if (!IsServer) return;
        isPlaying.Value = true;
    }

    public void Disconnect()
    {

    }

    private void OnNameChanged(FixedString64Bytes previousValue, FixedString64Bytes newValue)
    {

        UpdatePlayerDisplay();
    }
    private void OnBoolValueChanged(bool previousValue, bool newValue)
    {
        UpdatePlayerDisplay();
    }

    private void OnPlayingValueChanged(bool previousValue, bool newValue)
    {
        UpdatePlayerDisplay();
    }

    private void OnHealthValueChanged(int previousValue, int newValue)
    {
        UpdatePlayerDisplay();

        healthBar.fillAmount = newValue / (float)maxHealth;  //change health bar UI when health is changed
    }
    private void OnIntValueChanged(int previousValue, int newValue)
    {

        UpdatePlayerDisplay();
    }
    private void OnFloatValueChanged(float previousValue, float newValue)
    {

        UpdatePlayerDisplay();
    }

    private void OnTierChanged(UpgradeTier previousValue, UpgradeTier newValue) 
    {
        if (!IsOwner) return;
        NetworkGameManager gameManager = FindFirstObjectByType<NetworkGameManager>();
        switch (newValue)
        {
            
            case UpgradeTier.tier1:
                TierOneUpgrades();
                break;

            case UpgradeTier.tier2:
                TierTwoUpgrades();
               
                gameManager.ToggleUpgradePanel(true, Placement.Value, newValue);
                break;

            case UpgradeTier.tier3:
                TierThreeUpgrades();
                
                gameManager.ToggleUpgradePanel(true, Placement.Value, newValue);
                break;
        }

        
        
    }

    private void OnPlacementChanged(int previousValue, int newValue)
    {
        if (!IsOwner) return;

        NetworkGameManager gameManager = FindFirstObjectByType<NetworkGameManager>();
        if(gameManager == null) return;

        if (newValue >= 2) //if not 1st get upgrade
        {
            Debug.Log("Tweaking");
            gameManager.ToggleUpgradePanel(true, newValue, currentTier.Value);
            gameManager.ToggleWaitingPanel(false);
        }
        else
        {
            gameManager.ToggleUpgradePanel(false);
            gameManager.ToggleWaitingPanel(true);
        }



    }

    private void OnStateChanged(PlayerState previousValue, PlayerState newValue)
    {
        UpdatePlayerDisplay();
       
        if(newValue == PlayerState.SPECTATOR)
        {
            MoveToSpectatorBox();
           
        }
        if(IsOwner)
        {
            SetCamera();
        }
    }

    private void OnChoice1Changed(UpgradeType previousType, UpgradeType newType)
    {
        if (!IsOwner) return;
        NetworkGameManager gameManager = FindAnyObjectByType<NetworkGameManager>();
        gameManager.button1Text.text = newType.ToString(); //Change buttons text to appropriate upgrade
        gameManager.upgradeType1 = newType;                //Changes the functionality of the button to appropriate upgrade
    }
    private void OnChoice2Changed(UpgradeType previousType, UpgradeType newType)
    {
        if (!IsOwner) return;
        NetworkGameManager gameManager = FindAnyObjectByType<NetworkGameManager>();
        gameManager.button2Text.text = newType.ToString(); //Change buttons text
        gameManager.upgradeType2 = newType;                //Changes the functionality of the button to appropriate upgrade
    }

    private void OnAliveChanged(bool previousValue, bool newValue)
    {
        UpdatePlayerDisplay();
        UpdateAliveDisplay();

        if (!newValue)
        {
            respawnTimer = (float)NetworkManager.ServerTime.Time + respawnDelay;
            Debug.Log($"{PlayerName.Value} is now dead on this client");
        }
    }

    //private void OnRespawnChanged(float previousValue, float newValue)
    //{
    //   UpdatePlayerDisplay();
    //   UpdateRespawnDisplay();
    //}
    private void OnFacingAngleChanged(float oldAngle, float newAngle)
    {
        if (IsOwner) return;

        ApplyFacingValue(newAngle);

    }

    private void ApplyFacingValue(float angle)
    {
        if (playerVisual == null) return;

        playerVisual.localRotation = Quaternion.Euler(0f, 0f, angle);
    }


    private void UpdatePlayerDisplay()
    {
        if (playerInfoText == null) return;
        if (playerHealthBarText == null) return;

        string status = "";
        if (isAlive.Value == false)
            status = "\n DEAD";

       
        string readyStatus = isPlaying.Value ? "PLAYING" : (isReady.Value ? "READY" : "NOT READY"); //if playing is true = playing, else check if ready
        string healthStatus = $"HP: {Health.Value}";

        float score = CalculateScore();

        string scoreStatus = $"{score}";

        playerScoreText.text = scoreStatus;
        playerHealthBarText.text = healthStatus;

        playerInfoText.text =
            $"{PlayerName.Value}" +
           $" | Kills: {damageCount.Value}\n" +
           $" | Deaths: {deathCount.Value}\n" +
           $" | Total Score: {Score.Value}\n" +
            $"{readyStatus}\n" +
            $"Ammo: {Ammo.Value}\n" +
            status;
    }


    private void UpdateAliveDisplay()
    {
        if(playerVisual != null)
        {
            playerVisual.gameObject.SetActive(isAlive.Value);
        }
    }

    private void UpdateRespawnDisplay()
    {
        if (playerInfoText == null) return;

        if (isAlive.Value) return;

        float remainingTime = respawnTimer - (float)NetworkManager.ServerTime.Time;
        int secondsRemaining = Mathf.CeilToInt(remainingTime);
        secondsRemaining = Mathf.Max(secondsRemaining, 0);

        playerInfoText.text =
      $"{PlayerName.Value}" +
      $" | Kills: {damageCount.Value}\n" +
      $" | Deaths: {deathCount.Value}\n" +
      $"DEAD\n" +
      $"Respawning in {secondsRemaining}...";
   

    }

    public float CalculateScore()
    {
        return damageCount.Value - deathCount.Value; 
    }


    [Rpc(SendTo.Server)]
    private void toggleReadyRpc(RpcParams rpcParams = default) 
    {
        
         GetLobbyManager();

        ulong clientId = rpcParams.Receive.SenderClientId;
       
        int i = lobbyManager.FindPlayerIndex(clientId); //find the player who triggered the rpc call

        if (i == -1) return;

        LobbyPlayerData player = lobbyManager.players[i];
    
        player.isReady = !player.isReady;
     
        lobbyManager.players[i] = player; //update ready status

        isReady.Value = player.isReady; //sync ready status with UI ready status
      
  
        NetworkGameManager gameManager = FindFirstObjectByType<NetworkGameManager>();

        if (gameManager != null)
        {
          //  gameManager.CheckAllPlayersReady();
        }

        if (gameManager == null || gameManager.RoundStarted) return;

      
         
    }

    [Rpc(SendTo.Server)]
    public void PlayerUpgradedRpc(RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;

        if (clientId != OwnerClientId) return; //if is not localplayer

        if (hasChosenUpgrade.Value) return; //if has voted return

        hasChosenUpgrade.Value = true;
        
    }

    [Rpc(SendTo.Server)]
    public void SelectUpgradeRpc(NetworkGameManager.UpgradeType upgradeType, RpcParams rpcParams = default) 
    {

        ulong clientId = rpcParams.Receive.SenderClientId;
       
        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client))
        {
        
            if (client.PlayerObject != null)
            {

                PlayerNetworkData player = client.PlayerObject?.GetComponent<PlayerNetworkData>();

                if (player != null)
                {
                    UpgradeChanges upgradeChanges = FindAnyObjectByType<UpgradeChanges>();
                    upgradeChanges.SelectUpgrade(upgradeType, player);
                }
                  
            }
        }

    }

    [Rpc(SendTo.Server)]
    public void PlayerJoinRpc(FixedString64Bytes sessionId, FixedString64Bytes requestedName, RpcParams rpcParams = default)
    {
        if (ReconnectManager.Instance == null) return;
        ReconnectManager.Instance.RegisterPlayerSession(rpcParams.Receive.SenderClientId, sessionId, requestedName); //register player data
     
    }
    public bool TakeDamage(int damage)
    {
        if (!IsServer)
            return false;

        if(!isAlive.Value) return false; //dead man takes no damage

        Health.Value = Mathf.Max(Health.Value - damage, 0); //take damage

        if (Health.Value <= 0) //check if player is dead
        {
            isAlive.Value = false;
            respawnTime.Value = (float)NetworkManager.ServerTime.Time + respawnDelay;
            deathCount.Value++;
            Debug.Log($"{PlayerName.Value} has died");

            return true;
        }
        return false;
    }

    public void AddScore(float amount)
    {
        if (!IsServer) return;

        damageCount.Value = Mathf.Round((damageCount.Value + amount) * 100f) / 100f ;
    }


    public void RestoreScore(int amount)
    {
        if (!IsServer) return;

        if(lobbyManager == null)
        GetLobbyManager();

        int i = lobbyManager.FindPlayerIndex(OwnerClientId);

        if (i == -1)
            return;

        LobbyPlayerData player = lobbyManager.players[i];

        player.score = amount;

        lobbyManager.players[i] = player;

        Score.Value = player.score;
        Debug.Log( "player score " + player.score);
     
      
    }

    [Rpc(SendTo.Server)]
    public void SetFacingAngleRPC(float angle)
    {
       
        facingAngle.Value = angle;

    }

    private void TierOneUpgrades()
    {
        Debug.Log("winner");

        NetworkGameManager networkGameManager = FindAnyObjectByType<NetworkGameManager>();
        var player = networkGameManager.localPlayer;
        PlayerWeapon playerWeapon = player.GetComponent<PlayerWeapon>();
        playerWeapon.canShoot.Value = false;
        networkGameManager.ToggleUpgradePanel(false);
        networkGameManager.ToggleWaitingPanel(true);

    }
    private void TierTwoUpgrades()
    {
        Debug.Log("2ND WINNER");
        NetworkGameManager networkGameManager = FindAnyObjectByType<NetworkGameManager>();
        var player = networkGameManager.localPlayer;
        PlayerWeapon playerWeapon = player.GetComponent<PlayerWeapon>();
        playerWeapon.canShoot.Value = false;
        networkGameManager.ToggleUpgradePanel(true, Placement.Value, currentTier.Value);

    }
    private void TierThreeUpgrades()
    {
        NetworkGameManager networkGameManager = FindAnyObjectByType<NetworkGameManager>();
        var player = networkGameManager.localPlayer;
        PlayerWeapon playerWeapon = player.GetComponent<PlayerWeapon>();
        playerWeapon.canShoot.Value = false;
        networkGameManager.ToggleUpgradePanel(true, Placement.Value, currentTier.Value);
    }
    private void Respawn()
    {
        SpawnManager spawnManager = FindFirstObjectByType<SpawnManager>(); //find spawnManager

        if (spawnManager == null) return;

        Transform spawnPoint = spawnManager.GetRandomSpawnPoints();

        if(spawnPoint == null) return;

        TeleportPlayerRpc(spawnPoint.position);

        Health.Value = maxHealth;
        isAlive.Value = true;
    }


    [Rpc(SendTo.Owner)]

    public void TeleportPlayerRpc(Vector3 pos)
    {
        transform.position = pos; //player pos is set to a random spawnpoint
    }


  

}
