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

public class LobbyManager : NetworkBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    enum LobbyState {  CHECKINGFORPLAYERS, STARTINGGAME,  GAMEINPROGRESS }
    private LobbyState lobbyState;
   [SerializeField] private TMP_Text[] playerInfoText;

    public NetworkList<LobbyPlayerData> players;


    private void Awake()
    {
        players = new NetworkList<LobbyPlayerData>();
        SwitchLobbyState(LobbyState.CHECKINGFORPLAYERS);
    }

    public override void OnNetworkSpawn()
    {
        Debug.Log($"(networkSpawn) IsServer: {IsServer}");
        Debug.Log($"(networkSpawn) Players: {players.Count}");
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
        Debug.Log("LobbyManager Enabled");
        if (NetworkManager.Singleton != null)
        {
            Debug.Log("Subscribing to connection");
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

        Debug.Log($"Client Connected: {clientId}");

        players.Add(new LobbyPlayerData(SessionData.Instance.playerName, false, clientId));

       
        UpdatePlayerLobbyUI();
    }

    private void OnClientDisconnect(ulong clientId)
    {
        NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;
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

        Debug.Log("Is this being called");
        for (int i = 0; i < players.Count; i++)
        {
            LobbyPlayerData playerData = players[i];

            if (playerData.clientId == senderClientId)
            {
                Debug.Log("is Ready or not");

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

        PlayerChecker();

        if (PlayerChecker() == true) {
            Debug.Log("Starting Game!!");
            SwitchLobbyStateRPC(LobbyState.STARTINGGAME);
        }
        
        
       
    }

    private bool PlayerChecker()
    {
        if (players.Count == 0) return false;

        foreach (var player in players)
        {
            if (!player.isReady) return false;
        }
        Debug.Log("Everyone is Ready");

        return true;
    
    }
    private void SwitchLobbyState(LobbyState state)
    {
       lobbyState = state;

        switch (state)
        {
            case LobbyState.CHECKINGFORPLAYERS:
                //just chilling
                break;

            case LobbyState.STARTINGGAME:

                PlayGame();
                break;
        }
    }

    [Rpc(SendTo.Server)]
    private void SwitchLobbyStateRPC(LobbyState state)
    {
        SwitchLobbyState(state);
    }

    private void PlayGame()
    {
        if (IsServer) {

            string gameScene = "Game";

            NetworkManager.SceneManager.LoadScene(gameScene, LoadSceneMode.Single);

        }
        

    }

}


    

 

