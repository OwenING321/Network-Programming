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

public class PlayerNetworkData : NetworkBehaviour
{
    [SerializeField] private TMP_Text playerInfoText;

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


    private void Update()
    {
        if(IsOwner && !hasRecievedName) //Tidy up later
        {
            string requestedName = SessionData.Instance.playerName;
            NetworkGameManager gameManager = FindFirstObjectByType<NetworkGameManager>();
            MenuManager menuManager = GetComponent<MenuManager>();
            lobbyManager = FindFirstObjectByType<LobbyManager>();

            if (string.IsNullOrWhiteSpace(requestedName))
            {
                requestedName = SessionData.Instance != null ? SessionData.Instance.playerName : $"Player {OwnerClientId}"; //name or player id
            }
            Debug.Log("requested name " + requestedName);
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
        
    }
    
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {

        Debug.Log($"Unity sceneLoaded: {scene.name}, mode={mode}");

        if (!IsOwner) return;

        if (scene.name == "GrassMap" || scene.name == "GrassMap 2" || scene.name == "GrassMap 3" || scene.name == "Lobby")
        {
            CameraFollow cameraFollow = Camera.main.GetComponent<CameraFollow>();
            cameraFollow.SetTarget(transform);

            NetworkGameManager gameManager = FindFirstObjectByType<NetworkGameManager>();
            MenuManager menuManager = GetComponent<MenuManager>();
            lobbyManager = FindFirstObjectByType<LobbyManager>();


            if (scene.name == "Lobby")
                return; // The lobby name RPC already sets the lobby list name.

            Debug.Log($"GameManager={gameManager}");
            gameManager.localPlayer = this; // manager knows which player belongs to local client


            string requestedName = SessionData.Instance.playerName;

            if (string.IsNullOrWhiteSpace(requestedName))

                requestedName = SessionData.Instance != null ? SessionData.Instance.playerName: $"Player {OwnerClientId}"; //name or player id

            if (IsServer)
            {
                transform.position = new Vector3(5, 0, 0f);
            }

   
           // SetPlayerNameRpc(new FixedString64Bytes(requestedName));
          //  RegisterSessionRpc(new FixedString64Bytes(SessionData.Instance.sessionId));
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

    private LobbyPlayerData GetPlayer(ulong clientId)
    {
        if (lobbyManager == null)
            lobbyManager = FindFirstObjectByType<LobbyManager>();

        if (lobbyManager == null)
            return default;

        int i = lobbyManager.FindOrAddPlayerIndex(clientId);

        Debug.Log($"GetPlayer -> Client:{clientId} Index:{i}");

        return lobbyManager.players[i];
    }

    private void SetPlayer(LobbyPlayerData player)
    {
        if (lobbyManager == null)
            lobbyManager = FindFirstObjectByType<LobbyManager>();

        if (lobbyManager == null)
            return;

        int i = lobbyManager.FindPlayerIndex(player.clientId);

        if (i == -1) return;

        lobbyManager.players[i] = player;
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

    [Rpc(SendTo.Server)]
    private void SetPlayerNameRpc(FixedString64Bytes newName, RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        string value = newName.ToString().Trim();

        if (string.IsNullOrEmpty(value))
            value = $"Player {clientId}";

        if (value.Length > 16)
            value = value.Substring(0, 16);

        LobbyPlayerData player = GetPlayer(clientId);

        if (player.clientId != clientId)
        {
            Debug.LogWarning($"Could not find lobby player for client {clientId}.");
            return;
        }

        player.name = new FixedString64Bytes(value);

        SetPlayer(player); //refresh specific player data

        PlayerName.Value = player.name;
      
    }

    [Rpc(SendTo.Server)]
    private void toggleReadyRpc(RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        LobbyPlayerData player = GetPlayer(clientId);

        if (player.clientId != clientId)
        {
            Debug.LogWarning($"Could not find lobby player for client {clientId}.");
            return;
        }

        player.isReady = !player.isReady;

        SetPlayer(player);

        isReady.Value = player.isReady;

        NetworkGameManager gameManager = FindFirstObjectByType<NetworkGameManager>();
        if (gameManager != null)
        {
            Debug.Log(player + " ready status " + isReady.Value);
            gameManager.CheckAllPlayersReady();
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

        Debug.Log(  $"IsServer: {IsServer} " +  $"OwnerClientId: {OwnerClientId}");
        if (!IsServer)
            return;

        int i = lobbyManager.FindPlayerIndex(OwnerClientId);

        if (i == -1) Debug.Log("CLIENTID AND OWNERIDS DONT MATCH");

        LobbyPlayerData player = lobbyManager.players[i];

        player.score += amount;

        // SetPlayer(player); //refresh specific player data
        lobbyManager.players[i] = player;

        Score.Value = player.score;

        Debug.Log("player score " + player.score);


    }

    public void RestoreScore(int amount)
    {
        if (!IsServer) return;

        int i = lobbyManager.FindPlayerIndex(OwnerClientId);

  
        if (i == -1) Debug.Log("CLIENTID AND OWNERIDS DONT MATCH");

        LobbyPlayerData player = lobbyManager.players[i];
        player.score = amount;

        //  SetPlayer(player); //refresh specific player data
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
