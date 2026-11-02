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

public class LobbyManager : NetworkBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
 

    [SerializeField] private TMP_Text[] playerInfoText;

    public NetworkList<LobbyPlayerData> players;


    private void Awake()
    {
        players = new NetworkList<LobbyPlayerData>();
        Debug.Log($"(Awake) IsServer: {IsServer}");
        Debug.Log($"(Awake) Players: {players.Count}");
    }

    public override void OnNetworkSpawn()
    {
        Debug.Log($"(networkSpawn) IsServer: {IsServer}");
        Debug.Log($"(networkSpawn) Players: {players.Count}");
        players.OnListChanged += OnPlayersChanged;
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
        }
            
      
    }

    private void OnDisable()
    {
       if(NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
    }

    private void OnPlayersChanged(NetworkListEvent<LobbyPlayerData> changeEvent)
    {
        UpdatePlayerLobbyUI();
    }
 
    private void OnClientConnected(ulong clientId)
    {

        if (!IsServer) return;

        Debug.Log($"Client Connected: {clientId}");

        players.Add(new LobbyPlayerData(SessionData.Instance.playerName, false, clientId)); //set players in list to their names set in main menu and ready to false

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
    public void SubmitNameRPC(FixedString64Bytes newName)
    {
        for (int i = 0; i < players.Count; i++) {
        
            LobbyPlayerData playerData = players[i]; //loop through players

            if(playerData.clientId == OwnerClientId) //if player is the owner
            {
                playerData.name = newName; //set name
                players[i] = playerData; //change own copy of struct to new copy
                break;
            }
        
        }
    }
    public void PlayGame()
    {
       
    }
    // Update is called once per frame
    void Update()
    {

        if (Input.GetKeyDown(KeyCode.P))
        {
            Debug.Log($"Players Count: {players.Count}");
        }

    }

}


    

 

