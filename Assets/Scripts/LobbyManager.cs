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

public class LobbyManager : NetworkBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    enum LobbyState {  EMPTY, CHECKINGFORPLAYERS, PICKINGMAP, STARTINGGAME,  GAMEINPROGRESS }
    private LobbyState lobbyState;
    [SerializeField] private TMP_Text[] playerInfoText;
    [SerializeField] private Transform[] iconSpawnPoints;
    [SerializeField] private GameObject disconnectButton;
    [SerializeField] private SpriteRenderer[] playerSprites;
    [SerializeField] private GameObject PlayerPrefab;
    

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

        if (IsClient && SessionData.Instance != null)
        {
            Debug.Log("Submitting Name From Client");

            SubmitNameRPC(new FixedString64Bytes(SessionData.Instance.playerName));
        }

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
        
        players.Add(new LobbyPlayerData($"Player {clientId}", false, clientId, false)); //create player data

        UpdatePlayerLobbyUI();
    }

    private void OnClientDisconnect(ulong clientId)
    {
        if (!IsServer) return;

        int i = FindPlayerIndex(clientId);

        if (i == -1) return; //if player not found return

        players.Remove(players[i]); //remove player from that index
        
        UpdatePlayerLobbyUI();
    }

    public int FindPlayerIndex(ulong clientId) //Get the player index
    {
        for (int i = 0; i < players.Count; i++)
        {
            if (players[i].clientId == clientId)
            {
                return i;
            }
        }
        return -1;
    }
 
    private void UpdatePlayerLobbyUI()
    {
        if (playerInfoText == null) return;

        if(playerSprites == null) return;

        SpriteRenderer playerSprite = PlayerPrefab.GetComponent<SpriteRenderer>();
        playerSprite = playerSprites[0]; //set playerSprite to defualt 


        foreach (TMP_Text text in playerInfoText)
        {
            text.text = " "; //clear text
        }

        foreach (var spawnPos in iconSpawnPoints)
        {
            Instantiate(PlayerPrefab, spawnPos.position, Quaternion.identity); //create player on spawn Point
        }

        for (int i = 0; i < players.Count && i < playerInfoText.Length; i++) {

            string readyStatus = players[i].isReady ? "READY" : "NOT READY";

            playerInfoText[i].text = $"{players[i].name} - {readyStatus}";

        }
    }

    [Rpc(SendTo.Server)]
    public void SubmitNameRPC(FixedString64Bytes newName, RpcParams rpcParams = default) //RPCparams to submit name to server
    {
        
        ulong senderClientId = rpcParams.Receive.SenderClientId; //get the clientId of the player who sent the RPC

        Debug.Log($"SubmitNameRPC called. IsServer={IsServer} IsClient={IsClient}");
        Debug.Log($"SenderClientId={senderClientId}");

        int i = FindPlayerIndex(senderClientId);

        if (i == -1) return; //if not found senderClientId return

         LobbyPlayerData playerData = players[i];

         Debug.Log("Changing Names in if statement");
         playerData.name = newName; //set name
         players[i] = playerData; //change own copy of struct to new copy
         hasSentName = true;
  
    }

    [Rpc(SendTo.Server)]
    public void ToggleReadyRPC(RpcParams rpcParams = default)
    {

        ulong senderClientId = rpcParams.Receive.SenderClientId; //get the clientId of the player who sent the RPC

        int i = FindPlayerIndex(senderClientId);

        if (i == -1) return; //if not found senderClientId return

        LobbyPlayerData playerData = players[i];

        playerData.isReady = !playerData.isReady; //toggle ready status

        players[i] = playerData;

    }

    public void ToggleSkinLeft()
    {

        ChangeSkinRPC(1);
    }

    public void ToggleSkinRight()
    {
        ChangeSkinRPC(-1);

    }

    [Rpc(SendTo.Server)]

    private void ChangeSkinRPC(int direction, RpcParams rpcParams = default)
    {
        ulong senderClientId = rpcParams.Receive.SenderClientId; //get the clientId of the player who sent the RPC

        int i = FindPlayerIndex(senderClientId);

        if (i == -1) return;

        LobbyPlayerData player = players[i];

        player.currentSkinIndex += direction;

        if (player.currentSkinIndex >= playerSprites.Length)
        {
            player.currentSkinIndex = 0;
        }
        if(player.currentSkinIndex < playerSprites.Length)
        {
            player.currentSkinIndex = playerSprites.Length - 1;
        }
        players[i] = player; //update data 

        UpdateSkin(i);
    }

    private void UpdateSkin(int i)
    {
        LobbyPlayerData player = players[i]; //set player to playerSprite

        playerSprites[i].sprite = player.currentSkinIndex;

    }



    // Update is called once per frame
    void Update()
    {
        if (!hasSentName) //on client connect wasnt working cause the name was being submitted to early
        {
            SubmitNameRPC(SessionData.Instance.playerName);
        }

        LobbyController();

        if (Input.GetKeyDown(KeyCode.P))
        {
            Debug.Log($"Players Count: {players.Count}");
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            ToggleReadyRPC();
        }
        if (Input.GetKeyDown(KeyCode.O))
        {
            SubmitNameRPC(SessionData.Instance.playerName);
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


    

 

