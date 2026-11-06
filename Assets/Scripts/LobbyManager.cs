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

public class LobbyManager : NetworkBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    enum LobbyState {  EMPTY, CHECKINGFORPLAYERS, PICKINGMAP, STARTINGGAME,  GAMEINPROGRESS }
    private LobbyState lobbyState;
   [SerializeField] private TMP_Text[] playerInfoText;

    public NetworkList<LobbyPlayerData> players;
    private bool isStarting = false;

    [SerializeField] private TMP_Text lobbyWaitingForPlayers;

    [SerializeField] private Canvas mapPick;

    private int MapOneVoteCounter = 0;
    private int MapTwoVoteCounter = 0;

    private void Awake()
    {
       

        players = new NetworkList<LobbyPlayerData>();
       
    }

    public override void OnNetworkSpawn()
    {
      if(IsServer) SwitchLobbyState(LobbyState.EMPTY);

        players.OnListChanged += OnPlayersChanged;

        if (IsClient && SessionData.Instance != null)
        {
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

        players.Add(new LobbyPlayerData(SessionData.Instance.playerName, false, clientId, false, MapVote.NONE));

       
        UpdatePlayerLobbyUI();
    }

    private void OnClientDisconnect(ulong clientId)
    {
       
    }

    private void UpdatePlayerLobbyUI()
    {
        if (playerInfoText == null) return;


        foreach (TMP_Text text in playerInfoText)
        {
            text.text = " "; //clear text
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

        for (int i = 0; i < players.Count; i++) //loop through players
        {  
        
            LobbyPlayerData playerData = players[i]; 

            if(playerData.clientId == senderClientId) 
            {
                playerData.name = newName; //set name
                players[i] = playerData; //change own copy of struct to new copy
                break;
            }
        
        }
    }

    [Rpc(SendTo.Server)]
    public void ToggleReadyRPC(RpcParams rpcParams = default)
    {
        ulong senderClientId = rpcParams.Receive.SenderClientId; //get the clientId of the player who sent the RPC

       
        for (int i = 0; i < players.Count; i++)
        {
            LobbyPlayerData playerData = players[i];

            if (playerData.clientId == senderClientId)
            {
               
                playerData.isReady = !playerData.isReady; //toggle ready status

                players[i] = playerData;

                break;
            }

        }
    }

  

    // Update is called once per frame
    void Update()
    {

        LobbyController();

        if (Input.GetKeyDown(KeyCode.P))
        {
            Debug.Log($"Players Count: {players.Count}");
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            ToggleReadyRPC();
        }

    }

    private void LobbyController()
    {
        if (!IsServer) return;

        if (isStarting) return;

       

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
        if (players.Count == 0) return false;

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
        lobbyWaitingForPlayers.gameObject.SetActive(players.Count >= 1); //text to show waiting for players
        mapPick.gameObject.SetActive(false);
    }

    [Rpc(SendTo.Everyone)]
    private void SendMapVoteRPC()
    {
        mapPick.gameObject.SetActive(true);
    }

    public void VoteMap1() //Connected to Map1 button
    {
        VoteMapRPC(MapVote.MAP1); 
    }

    public void VoteMap2() //Connected to Map2 button
    {
        VoteMapRPC(MapVote.MAP2);
    }

    [Rpc(SendTo.Server)]

    private void VoteMapRPC(MapVote mapVote, RpcParams rpcParams = default)
    {

        ulong senderClientId = rpcParams.Receive.SenderClientId; //Get the Senders info

        for (int i = 0; i < players.Count; i++) //take everyones vote
        {
            LobbyPlayerData player = players[i];

            if (player.clientId != senderClientId) continue; //Get player who voted

            if (player.hasVoted) return;

            player.hasVoted = true;
            player.vote = mapVote; //vote = whatever button they pressed

            players[i] = player; //refresh player data

            if (mapVote == MapVote.MAP1) MapOneVoteCounter++;
            Debug.Log("Map 1 Votes: " + MapOneVoteCounter);
            if (mapVote == MapVote.MAP2) MapTwoVoteCounter++;
            Debug.Log("Map 2 Votes: " + MapTwoVoteCounter);
            break;

        }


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


    

 

