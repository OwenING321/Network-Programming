using System.Collections;
using System.Xml.Serialization;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor.EventSystems;
using UnityEditor.Networking.PlayerConnection;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static PlayerNetworkData;
using static UnityEngine.CullingGroup;

public class PlayerNetworkData : NetworkBehaviour
{
    [SerializeField] private TMP_Text playerInfoText;

     private TMP_Text playerSpectatingText;
    private PlayerNetworkData currentSpectatedPlayer;

    public enum PlayerState { LOBBY, INGAME, MAPSELECTION, SPECTATOR }

    public NetworkVariable<PlayerState> playerState = new(PlayerState.LOBBY);

    public NetworkVariable<FixedString64Bytes> PlayerName = new NetworkVariable<FixedString64Bytes>("Player"); // NetworkVariables keep the sync

    public NetworkVariable<int> Health = new NetworkVariable<int>(100);

    public NetworkVariable<int> Score = new NetworkVariable<int>(0);

    public NetworkVariable<bool> isReady = new NetworkVariable<bool>(false);

    public NetworkVariable<bool> isPlaying = new NetworkVariable<bool>(false);

    public NetworkVariable<float> facingAngle = new NetworkVariable<float>(0f); //stores facing angle

    public NetworkVariable<int> Ammo = new NetworkVariable<int>(0);

    public NetworkVariable<bool> isAlive = new NetworkVariable<bool>(true);

    public NetworkVariable<float> respawnTime = new NetworkVariable<float>(0);
    private float respawnTimer;
    [SerializeField] private float respawnDelay = 2f;
    private int maxHealth = 100;
    [SerializeField] private Transform playerVisual;

    //[SerializeField] private SpriteRenderer ownerPlayer;

    [SerializeField] private GameObject localPlayerMarker;
    private LobbyManager lobbyManager;
    private bool hasRecievedName;

    private void Start()
    {
        playerSpectatingText = GameObject.Find("SpectatorText")?.GetComponent<TMP_Text>();
    }
    private void Update()
    {
        if(IsOwner && !hasRecievedName) 
        {
            string requestedName = SessionData.Instance.playerName;
            NetworkGameManager gameManager = FindFirstObjectByType<NetworkGameManager>();
            MenuManager menuManager = GetComponent<MenuManager>();
            lobbyManager = FindFirstObjectByType<LobbyManager>();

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
            ChangeStateRpc(PlayerState.SPECTATOR);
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
            localPlayerMarker.SetActive(IsOwner); //add colour change aswell

        SceneManager.sceneLoaded += OnSceneLoaded;
        facingAngle.OnValueChanged += OnFacingAngleChanged;
        PlayerName.OnValueChanged += OnNameChanged;
        isReady.OnValueChanged += OnBoolValueChanged;
        isPlaying.OnValueChanged += OnPlayingValueChanged;
        Health.OnValueChanged += OnIntValueChanged;
        Score.OnValueChanged += OnIntValueChanged;
        Ammo.OnValueChanged += OnIntValueChanged;
        isAlive.OnValueChanged += OnAliveChanged;
        playerState.OnValueChanged += OnStateChanged;

        UpdatePlayerDisplay();
        UpdateAliveDisplay();
        ApplyFacingValue(facingAngle.Value);
    }

    public override void OnNetworkDespawn()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        PlayerName.OnValueChanged -= OnNameChanged;
        isReady.OnValueChanged -= OnBoolValueChanged;
        isPlaying.OnValueChanged -= OnPlayingValueChanged;
        Health.OnValueChanged -= OnIntValueChanged;
        Score.OnValueChanged -= OnIntValueChanged;
        facingAngle.OnValueChanged -= OnFacingAngleChanged;
        Ammo.OnValueChanged -= OnIntValueChanged;
        isAlive.OnValueChanged -= OnAliveChanged;
        playerState.OnValueChanged -= OnStateChanged;
    }

    [Rpc(SendTo.Server)]
    private void ChangeStateRpc( PlayerState state)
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
        }
       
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

    private void MoveToSpectatorBox()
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
            lobbyManager = FindFirstObjectByType<LobbyManager>();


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

    private void OnNameChanged(FixedString64Bytes previousValue,
                               FixedString64Bytes newValue)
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

    private void OnIntValueChanged(int previousValue, int newValue)
    {
        UpdatePlayerDisplay();
    }

    private void OnStateChanged(PlayerState previousValue, PlayerState newValue)
    {
        UpdatePlayerDisplay();
       
        if(newValue == PlayerState.SPECTATOR)
        {
            MoveToSpectatorBox();
            ShowSpectatorUI();
        }
        if(IsOwner)
        {
            SetCamera();
        }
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
        if (playerInfoText == null)
            return;

        string status = "";
        if (isAlive.Value == false)
            status = "\n DEAD";

        string readyStatus = isPlaying.Value ? "PLAYING" : (isReady.Value ? "READY" : "NOT READY"); //if playing is true = playing, else check if ready

        playerInfoText.text =
            $"{PlayerName.Value}" +
            $" | HP: {Health.Value}\n" +
            $" | Score: {Score.Value}\n" +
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
      $" | Score: {Score.Value}\n" +
      $"DEAD\n" +
      $"Respawning in {secondsRemaining}...";
   

    }

    private void ShowSpectatorUI()
    {
        if (playerSpectatingText == null) return;

        if (playerState.Value != PlayerState.SPECTATOR)
        {
            playerSpectatingText.text = " ";
        }

        playerSpectatingText.text = $"Spectating {currentSpectatedPlayer.PlayerName.Value}";
    }


    [Rpc(SendTo.Server)]
    private void toggleReadyRpc(RpcParams rpcParams = default) 
    {
        if (lobbyManager == null)
        {
            lobbyManager = FindFirstObjectByType<LobbyManager>();
        }

        if (lobbyManager == null)
            return;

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
    private void PlayerJoinRpc(FixedString64Bytes sessionId, FixedString64Bytes requestedName, RpcParams rpcParams = default)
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

        if(Health.Value <= 0) //check if player is dead
        {
            isAlive.Value = false;
            respawnTime.Value = (float)NetworkManager.ServerTime.Time + respawnDelay;

            Debug.Log($"{PlayerName.Value} has died");

            return true;
        }
        return false;
    }

    public void AddScore(int amount)
    {
        
        if (!IsServer) return;
      

        if(lobbyManager == null)
        {
            lobbyManager = FindFirstObjectByType<LobbyManager>();
        }
     
        int i = lobbyManager.FindPlayerIndex(OwnerClientId);

        Debug.Log($"Shooter OwnerClientId = {OwnerClientId}");

        if (i == -1)
            return;

        LobbyPlayerData player = lobbyManager.players[i];

        player.score += amount;

        Debug.Log("add score" + player.score);

        lobbyManager.players[i] = player; //refresh data

        Score.Value = player.score; // set the networked version to the player



    }

    public void RestoreScore(int amount)
    {
        if (!IsServer) return;

        if (lobbyManager == null)
        {
            lobbyManager = FindFirstObjectByType<LobbyManager>();
        }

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

    private void TeleportPlayerRpc(Vector3 pos)
    {
        transform.position = pos; //player pos is set to a random spawnpoint
    }

  


}
