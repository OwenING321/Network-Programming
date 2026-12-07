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

    private void OnEnable()
    {
        if (LobbyManager.Instance != null)
        {
           
            lobbyWaitingForPlayers.gameObject.SetActive(true);
            mapPick.gameObject.SetActive(false);
        }
    }

    public void UpdatePlayerLobbyUI() //This script is called when a player joins or disconnects
    {
        foreach (GameObject pillar in spawnedPillars) //Destroy Pillars
        {
            Destroy(pillar);
        }

        spawnedPillars.Clear();

        if (lobbyManager == null)
            lobbyManager = FindFirstObjectByType<LobbyManager>();
       
        for (int i = 0; i < lobbyManager.players.Count && i < PlayerUISpawnPoint.Length; i++)
        {
            Transform spawnPoint = PlayerUISpawnPoint[i]; //Get SpawnPoint

            GameObject pillar = Instantiate(PlayerUIPillar, spawnPoint.position, spawnPoint.rotation, spawnPoint);

            spawnedPillars.Add(pillar); //Add pillar to SpawnedPillar list

            //Get UI player details

            TMP_Text playerText = pillar.GetComponentInChildren<TMP_Text>(true);
            SpriteRenderer playerSprite = pillar.GetComponentInChildren<SpriteRenderer>(true);


            // Update player name, skin and ready status on the pillar

            string readyStatus = lobbyManager.players[i].isReady ? "READY" : "NOT READY";

            playerText.text = $"{lobbyManager.players[i].name} - {readyStatus}";

            playerSprite.sprite = lobbyManager.availableSkins[lobbyManager.players[i].currentSkinIndex];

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
