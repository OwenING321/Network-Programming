using System;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;

public class LobbyUI : MonoBehaviour
{ 
    // Start is called once before the first execution of Update after the MonoBehaviour is created

  


    [SerializeField] private GameObject PlayerUIPillar;
    [SerializeField] private Transform[] PlayerUISpawnPoint;
    [SerializeField] private TMP_Text lobbyWaitingForPlayers;
    private List<GameObject> spawnedPillars = new List<GameObject>(); //keep track of spawned pillars
    [SerializeField] private Canvas mapPick;

   private LobbyManager lobbyManager;
    void Start()
    {
        lobbyManager = LobbyManager.Instance;

        if (lobbyManager != null)
        {
            UpdatePlayerLobbyUI();
        }

    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnEnable()
    {
        if (LobbyManager.Instance != null)
        {
           
            lobbyWaitingForPlayers.gameObject.SetActive(true);
            mapPick.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        
    }


    public void UpdatePlayerLobbyUI()
    {
        foreach (GameObject pillar in spawnedPillars) //Destroy Pillars
        {
            Destroy(pillar);
        }

        spawnedPillars.Clear();

        //spawn a pillar for every player
        
        if (lobbyManager == null)
            lobbyManager = FindFirstObjectByType<LobbyManager>();
       
        for (int i = 0; i < lobbyManager.players.Count && i < PlayerUISpawnPoint.Length; i++)
        {
            Transform spawnPoint = PlayerUISpawnPoint[i]; //Get SpawnPoint

            GameObject pillar = Instantiate(PlayerUIPillar, spawnPoint.position, spawnPoint.rotation, spawnPoint);

            spawnedPillars.Add(pillar); //Add pillar to SpawnedPillar list

            // Get components inside the pillars
            TMP_Text playerText = pillar.GetComponentInChildren<TMP_Text>(true);

            SpriteRenderer playerSprite = pillar.GetComponentInChildren<SpriteRenderer>(true);


            // Update player name and ready status on the pillar
            string readyStatus = lobbyManager.players[i].isReady ? "READY" : "NOT READY";

            playerText.text = $"{lobbyManager.players[i].name} - {readyStatus}";

            playerSprite.sprite = lobbyManager.availableSkins[lobbyManager.players[i].currentSkinIndex];

            ulong clientId = lobbyManager.players[i].clientId; //get playerID

            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
            {
                if (client.PlayerObject != null)
                {
                    SpriteRenderer playerVisual = client.PlayerObject.GetComponentInChildren<SpriteRenderer>(); //find sprite renderer

                    if (playerVisual == null) return;

                    playerVisual.sprite = lobbyManager.availableSkins[lobbyManager.players[i].currentSkinIndex]; //set tje sprite to the current selected one


                }
            }
        }
    }

    public void SetEmptyLobbyUI()
    {
        lobbyWaitingForPlayers.gameObject.SetActive(true); //text to show waiting for players
        mapPick.gameObject.SetActive(false);
    }

    public void SendMapVote()
    {
        mapPick.gameObject.SetActive(true);
    }
  

    public void NoLongerWaiting()
    {
        lobbyWaitingForPlayers.gameObject.SetActive(false);
        lobbyManager.playerCountChecked = true;
    }

}
