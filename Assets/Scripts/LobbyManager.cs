using NUnit.Framework;
using NUnit.Framework.Constraints;
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Jobs;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using static UnityEngine.LowLevelPhysics2D.PhysicsLayers;
using UnityEngine.SceneManagement;
using JetBrains.Annotations;
using UnityEngine.UIElements;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;
using System.Runtime.InteropServices;

public class LobbyManager : NetworkBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    enum LobbyState { EMPTY, CHECKINGFORPLAYERS, PICKINGMAP, STARTINGGAME, GAMEINPROGRESS }
    private LobbyState lobbyState;


    [SerializeField] private GameObject disconnectButton;

    [SerializeField] private Sprite[] availableSkins;
    [SerializeField] private GameObject PlayerUIPillar;
    [SerializeField] private Transform[] PlayerUISpawnPoint;

    private List<GameObject> spawnedPillars = new List<GameObject>(); //keep track of spawned pillars

    public NetworkList<LobbyPlayerData> players;
    private bool isStarting = false;

    [SerializeField] private TMP_Text lobbyWaitingForPlayers;

    [SerializeField] private Canvas mapPick;

    private int MapOneVoteCounter = 0;
    private int MapTwoVoteCounter = 0;

    private bool playerCountChecked = false;
    private bool hasSentName = false;

    private void Awake()
    {
    
        players = new NetworkList<LobbyPlayerData>();
       
    }

    public override void OnNetworkSpawn()
    {
        
     
        disconnectButton.gameObject.SetActive(!IsServer); //only show to clients
     
        lobbyWaitingForPlayers.gameObject.SetActive(true);
        mapPick.gameObject.SetActive(false);

        if (IsServer) SwitchLobbyState(LobbyState.EMPTY);

        players.OnListChanged += OnPlayersChanged;

        if (IsServer) return;

        }

    public override void OnNetworkDespawn()
    {
        players.OnListChanged -= OnPlayersChanged;

    }
    private void OnEnable()
    {
        if (NetworkManager.Singleton != null)
        {
           
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;
        }
    }

    private void OnDisable()
    {
        if (NetworkManager.Singleton == null) return;

            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;
    }

    private void OnPlayersChanged(NetworkListEvent<LobbyPlayerData> changeEvent)
    {
        UpdatePlayerLobbyUI();
    }
 
    private void OnClientConnected(ulong clientId)
    {
        if (!IsServer) return;
        Debug.Log($"Adding player {clientId}");

        if (FindPlayerIndex(clientId) != -1)
            return;

        players.Add(new LobbyPlayerData($"Player {clientId}", false, clientId, false)); //create player data

        int i = FindPlayerIndex(clientId);

      Debug.Log( $"Stored player clientId = {players[i].clientId}");
        UpdatePlayerLobbyUI();
    }

    private void OnClientDisconnect(ulong clientId)
    {
        if (!IsServer) return;

        int i = FindPlayerIndex(clientId);

        if (i == -1) return; //if player not found return

        ReconnectManager.Instance.SavePlayerData(players[i]);

        players.Remove(players[i]); //remove player from that index
        
        UpdatePlayerLobbyUI();
    }

    public int FindPlayerIndex(ulong clientId) //Get the player index
    {
        Debug.Log($"Looking for {clientId}");

        for (int i = 0; i < players.Count; i++)
        {
            Debug.Log($"Player[{i}] = {players[i].clientId}");

            if (players[i].clientId == clientId)
            {
                return i;
            }
        }
        return -1;
    }

    public int FindOrAddPlayerIndex(ulong clientId)
    {
        int index = FindPlayerIndex(clientId);

        if (index != -1)
            return index;

        players.Add(new LobbyPlayerData($"Player {clientId}", false, clientId, false));
        return players.Count - 1;
    }

    private void UpdatePlayerLobbyUI()
    {
        foreach (GameObject pillar in spawnedPillars) //Destroy Pillars
        {
            Destroy(pillar);
        }

        spawnedPillars.Clear();

        //spawn a pillar for every player

        for (int i = 0; i < players.Count && i < PlayerUISpawnPoint.Length; i++)
        {
            Transform spawnPoint = PlayerUISpawnPoint[i]; //Get SpawnPoint

            GameObject pillar = Instantiate(PlayerUIPillar, spawnPoint.position, spawnPoint.rotation, spawnPoint);

            spawnedPillars.Add(pillar); //Add pillar to SpawnedPillar list


            // Get components inside the pillars
            TMP_Text playerText = pillar.GetComponentInChildren<TMP_Text>(true);

            SpriteRenderer playerSprite = pillar.GetComponentInChildren<SpriteRenderer>(true);

            // Update player name and ready status
            string readyStatus = players[i].isReady ? "READY" : "NOT READY";
             
            playerText.text = $"{players[i].name} - {readyStatus}";

            playerSprite.sprite = availableSkins[players[i].currentSkinIndex];

            ulong clientId = players[i].clientId; //get playerID

            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
            {
                if (client.PlayerObject != null)
                {
                    SpriteRenderer playerVisual = client.PlayerObject.GetComponentInChildren<SpriteRenderer>(); //find sprite renderer

                    if (playerVisual == null) return;

                    playerVisual.sprite = availableSkins[players[i].currentSkinIndex]; //set tje sprite to the current selected one


                }


            }
        }
    }

    [Rpc(SendTo.Server)]
    public void SubmitNameRPC(FixedString64Bytes newName, RpcParams rpcParams = default) //RPCparams to submit name to server
    {
        
        ulong senderClientId = rpcParams.Receive.SenderClientId; //get the clientId of the player who sent the RPC

     //   Debug.Log($"SubmitNameRPC called. IsServer={IsServer} IsClient={IsClient}");
       // Debug.Log($"SenderClientId={senderClientId}");

        int i = FindPlayerIndex(senderClientId);

        if (i == -1) return; //if not found senderClientId return

         LobbyPlayerData playerData = players[i];

        // Debug.Log("Changing Names in if statement");
         playerData.name = newName; //set name
         players[i] = playerData; //change own copy of struct to new copy
         hasSentName = true;
  
    }

    //[Rpc(SendTo.Server)]
    //public void ToggleReadyRPC(RpcParams rpcParams = default)
    //{

    //    ulong senderClientId = rpcParams.Receive.SenderClientId; //get the clientId of the player who sent the RPC

    //    int i = FindPlayerIndex(senderClientId);

    //    if (i == -1) return; //if not found senderClientId return

    //    LobbyPlayerData playerData = players[i];

    //    playerData.isReady = !playerData.isReady; //toggle ready status

    //    players[i] = playerData;

    //}


    [Rpc(SendTo.Server)]

    private void ChangeSkinRPC(int direction, RpcParams rpcParams = default)
    {
        ulong senderClientId = rpcParams.Receive.SenderClientId; //get the clientId of the player who sent the RPC

        int i = FindPlayerIndex(senderClientId);

        if (i == -1) return;

        LobbyPlayerData player = players[i];

        player.currentSkinIndex += direction;

        if (player.currentSkinIndex >= availableSkins.Length)
        {
            player.currentSkinIndex = 0;
        }
        if(player.currentSkinIndex < 0)
        {
            player.currentSkinIndex = availableSkins.Length - 1;
        }
        players[i] = player; //update data 
    }

 



    // Update is called once per frame
    void Update()
    {
        LobbyController();

        if (Input.GetKeyDown(KeyCode.P))
        {
            Debug.Log($"Players Count: {players.Count}");
        }

        if (Input.GetKeyDown(KeyCode.O))
        {
            SubmitNameRPC(SessionData.Instance.playerName);
        }
        if (Input.GetKeyDown(KeyCode.J))
        {
            ChangeSkinRPC(-1);
        }

        if (Input.GetKeyDown(KeyCode.L))
        {
            ChangeSkinRPC(1);
        }

    }

    private void LobbyController()
    {
        if (!IsServer) return;

        if (isStarting) return;

       if(players.Count > 1 && lobbyState == LobbyState.EMPTY && playerCountChecked == false)
        {
            NoLongerWaitingRPC();
        }
       

        if (lobbyState == LobbyState.PICKINGMAP)
        {
            if (EveryoneHasVoted()) //if everyone has picked a map, start game
            {
                Debug.Log("Startin Game");
                SwitchLobbyState(LobbyState.STARTINGGAME);
            }
        }

        if (PlayerChecker())
        {
            Debug.Log("Startin to pick a map");
            SwitchLobbyState(LobbyState.PICKINGMAP);
        }

    }

    private bool PlayerChecker()
    {
        if (players.Count <= 1) return false;

        foreach (var player in players)
        {
            if (!player.isReady) return false;
        }
        

        return true;
    
    }
    private void SwitchLobbyState(LobbyState state)
    {
        if (lobbyState == state)
            return;

        lobbyState = state;

        switch (state)
        {
            case LobbyState.EMPTY:

                
               SetEmptyLobbyUIRpc();

                break;
               

            case LobbyState.PICKINGMAP:

                
                SendMapVoteRPC();

                break;


            case LobbyState.STARTINGGAME:

                if (IsServer)
                {
                    string gameScene = " ";

                    if (MapOneVoteCounter >= MapTwoVoteCounter) //if tie or win, defualt map
                    {
                        gameScene = "GrassMap";

                    }
                    if (MapOneVoteCounter < MapTwoVoteCounter)
                    {
                        gameScene = "GrassMap 2";
                    }

                    NetworkManager.SceneManager.LoadScene(gameScene, LoadSceneMode.Single);

                    
                }
          break;
        }
    }
 

    [Rpc(SendTo.Everyone)]
    private void SetEmptyLobbyUIRpc()
    {
        Debug.Log("Setting Empty Lobby UI");
        lobbyWaitingForPlayers.gameObject.SetActive(true); //text to show waiting for players
        mapPick.gameObject.SetActive(false);
    }

    [Rpc(SendTo.Everyone)]
    private void SendMapVoteRPC()
    {
        mapPick.gameObject.SetActive(true);
    }

    [Rpc(SendTo.Everyone)]

    private void NoLongerWaitingRPC()
    {
        lobbyWaitingForPlayers.gameObject.SetActive(false);
        playerCountChecked = true;
    }

 
    public void VoteMap1() //Connected to Map1 button
    {
        VoteMapRPC(MapVote.MAP1); 
    }

    public void VoteMap2() //Connected to Map2 button
    {
        VoteMapRPC(MapVote.MAP2);
    }

   
    public void Disconnect()
    {
        if (IsServer) return;

        if(NetworkManager.Singleton.IsClient)
        {
            

            NetworkManager.Singleton.Shutdown();
        }
        SceneManager.LoadScene("Main Menu");
    }

    [Rpc(SendTo.Server)]

    private void VoteMapRPC(MapVote mapVote, RpcParams rpcParams = default)
    {

        ulong senderClientId = rpcParams.Receive.SenderClientId; //Get the Senders info

        int i = FindPlayerIndex(senderClientId);

         if (i == -1) return;
                   
         LobbyPlayerData player = players[i];

         if (player.hasVoted) return;

         player.hasVoted = true;
         player.vote = mapVote; //vote = whatever button they pressed

         players[i] = player; //refresh player data

         if (mapVote == MapVote.MAP1) MapOneVoteCounter++;
           
         if (mapVote == MapVote.MAP2) MapTwoVoteCounter++;
         
    }

    private bool EveryoneHasVoted()
    {
        if (players.Count == 0) return false;

        foreach (var player in players)
        {
            if (!player.hasVoted) return false;
        }
        return true;
    }
}


    

 

