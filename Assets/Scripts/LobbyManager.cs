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
using System.Collections;

public class LobbyManager : NetworkBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public enum LobbyState { EMPTY, PICKINGMAP, STARTINGGAME}
    public LobbyState lobbyState;

    [SerializeField] public Sprite[] availableSkins;
    [SerializeField] private GameObject disconnectButton;
    public static LobbyManager Instance;

    public NetworkList<LobbyPlayerData> players;
    private bool isStarting = false;

    private int[] mapVotes = new int[4]; //how many maps there are

    private string[] mapNames =
     {
        "Map 1", "Map 2", "Map 3", "Map 4"    
    };

     public bool playerCountChecked = false;


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Multiple LobbyManager instances exist in the same scene.");
        }

        Instance = this;

        Debug.Log(
       $"Awake Scene:{SceneManager.GetActiveScene().name} " + $"ID:{GetInstanceID()}");
        
        if (players == null)
        {
            players = new NetworkList<LobbyPlayerData>();
        }


    }
    public override void OnNetworkSpawn()
    {
        if (IsServer) SwitchLobbyState(LobbyState.EMPTY);

        disconnectButton.gameObject.SetActive(!IsServer); //only show to clients
        players.OnListChanged += OnPlayersChanged;

        if (IsServer) return;

     }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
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
        LobbyUI lobbyUI = FindFirstObjectByType<LobbyUI>();
        if (lobbyUI != null)
        lobbyUI.UpdatePlayerLobbyUI();
    }

    private void OnClientConnected(ulong clientId)
    {
        if (!IsServer) return;

        FindOrAddPlayerIndex(clientId); //create or find player
        LobbyUI lobbyUI = FindFirstObjectByType<LobbyUI>();
        if (lobbyUI != null)
        {
            lobbyUI.UpdatePlayerLobbyUI();
        }

        StartCoroutine(CheckPlayer(clientId));

        Debug.Log("[player connected through LobbyManager");
        Debug.Log("player coiunt = " + players.Count);
    }

    private IEnumerator CheckPlayer(ulong clientId) //wait a second to fully load client 
    {
       yield return new WaitForSeconds(1f);

        CheckPlayerState(clientId);

        if(lobbyState == LobbyState.PICKINGMAP)
        {
            SendMapVoteRPC(); //send map vote to late joiner
        }
    }
    private void CheckPlayerState(ulong clientId)
    {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client))
            {
            if (client.PlayerObject != null)
            {
                PlayerNetworkData player = client.PlayerObject?.GetComponent<PlayerNetworkData>();

                if (player != null)
                {
                    if (lobbyState == LobbyState.STARTINGGAME)
                    {
                        player.playerState.Value = PlayerNetworkData.PlayerState.SPECTATOR; //make him a spectator if the game is in progres
                    }
                    else
                    {
                        player.playerState.Value = PlayerNetworkData.PlayerState.INGAME; //Let him play
                    }

                }
            }
        }
    }

    private void OnClientDisconnect(ulong clientId)
    {
        if (!IsServer) return;

        int i = FindPlayerIndex(clientId);

        if (i == -1) return; //if player not found return

        ReconnectManager.Instance.SavePlayerData(players[i]);

        players.Remove(players[i]); //remove player from that index
        LobbyUI lobbyUI = FindFirstObjectByType<LobbyUI>();
        if (lobbyUI != null)
        {
            lobbyUI.UpdatePlayerLobbyUI();
        }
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

    public int FindOrAddPlayerIndex(ulong clientId)
    {
        int index = FindPlayerIndex(clientId); //get client id

        if (index != -1)
            return index; //if a returning player, return

        players.Add(new LobbyPlayerData($"Player {clientId}", false, clientId, false)); //if player not found, create player data
        return players.Count - 1;
    }

  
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

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(senderClientId, out NetworkClient client))
        {
            PlayerNetworkData playerNetworkData = client.PlayerObject?.GetComponent<PlayerNetworkData>();

            if (playerNetworkData != null)
                playerNetworkData.CurrentSkinIndex.Value = player.currentSkinIndex;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (!IsSpawned) return;
        LobbyController();

        if (Input.GetKeyDown(KeyCode.P))
        {
            Debug.Log($"Players Count: {players.Count}");
        }

        if (Input.GetKeyDown(KeyCode.J))
        {
            Debug.Log($"Spawned: {IsSpawned}");
            ChangeSkinRPC(-1);
        }

        if (Input.GetKeyDown(KeyCode.L))
        {
            Debug.Log($"Spawned: {IsSpawned}");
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
               
                SwitchLobbyState(LobbyState.STARTINGGAME);
            }
        }

        if (PlayerChecker())
        {
          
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

                if (!IsSpawned) return;
                 SendMapVoteRPC();

                break;


            case LobbyState.STARTINGGAME:

                if (IsServer)
                {
                    int winningMapIndex = 0;

                    //Find map with most votes

                    for (int i = 0; i < mapVotes.Length; i++)
                    {
                        if (mapVotes[i] > mapVotes[winningMapIndex])
                        {
                            winningMapIndex = i;
                        }

                    }

                    //Find Name of Scene 
                    string gameScene = mapNames[winningMapIndex];

                    NetworkGameManager networkGame = FindFirstObjectByType<NetworkGameManager>();

                    if(networkGame == null)
                    {
                        Debug.Log("networkGameManager is null in LobbyManager!");
                    }
                    Debug.Log(networkGame.state);
                    networkGame.state.Value = NetworkGameManager.gameState.STARTGAME;

                    Debug.Log(networkGame.state);
                    NetworkManager.SceneManager.LoadScene(gameScene, LoadSceneMode.Single);
                }
          break;

      
        }
    }
 



 
    public void VoteMap1() //Connected to Map1 button
    {
        VoteMapRPC(MapVote.MAP1); 
    }

    public void VoteMap2() //Connected to Map2 button
    {
        VoteMapRPC(MapVote.MAP2);
    }
    public void VoteMap3() //Connected to Map1 button
    {
        VoteMapRPC(MapVote.MAP3);
    }

    public void VoteMap4() //Connected to Map2 button
    {
        VoteMapRPC(MapVote.MAP4);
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

    [Rpc(SendTo.Everyone)]
    public void SetEmptyLobbyUIRpc()
    {
        LobbyUI lobbyUI = FindFirstObjectByType<LobbyUI>();
        lobbyUI.SetEmptyLobbyUI();

    }

    [Rpc(SendTo.Everyone)]
    public void SendMapVoteRPC()
    {
        LobbyUI lobbyUI = FindFirstObjectByType<LobbyUI>();
        lobbyUI.SendMapVote();
    }

    [Rpc(SendTo.Everyone)]

    public void NoLongerWaitingRPC()
    {
        LobbyUI lobbyUI = FindFirstObjectByType<LobbyUI>();
        lobbyUI.NoLongerWaiting();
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

        mapVotes[(int)mapVote]++; //Add 1 to whatever map was voted by player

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


    

 

