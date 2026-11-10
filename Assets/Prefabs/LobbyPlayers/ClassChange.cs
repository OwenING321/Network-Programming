//using UnityEngine;
//using UnityEngine.InputSystem;
//using Unity.Netcode;
//public class ClassChange : NetworkBehaviour
//{
//    // Start is called once before the first execution of Update after the MonoBehaviour is created
//    [SerializeField] private SpriteRenderer[] playerSprites;
//    [SerializeField] private GameObject PlayerPrefab; 
//    [SerializeField] private Transform[] iconSpawnPoints;
//    private enum PlayerSkin {CHICKEN, BIRD, SMILES };
//    private NetworkVariable<PlayerSkin> currentSkin = new(PlayerSkin.CHICKEN);
//    private NetworkVariable<int> playerSprite;

//    private int playerSpriteIndex;
  

//    void Start()
//    {
//        initLobbySprites();

//        playerSpriteIndex = 0;
//        SpriteRenderer sprite = PlayerPrefab.GetComponent<SpriteRenderer>();
//        currentSkin.OnValueChanged += OnClassChanged; //subscibe
//    }

//    private void initLobbySprites()
//    {
//        foreach (var spawnPoint in iconSpawnPoints) {
//            var obj = Instantiate(PlayerPrefab, spawnPoint.position, Quaternion.identity);
//        }
//    }
//    private void OnNetworkDestroy()
//    {
//        currentSkin.OnValueChanged -= OnClassChanged;
//    }

//    void Update()
//    {
//        if(!IsOwner) return;

//    }

//    private void OnClassChanged(PlayerSkin previous, PlayerSkin current)
//    {
       
//    }

//    [Rpc(SendTo.Server)]
//    private void UpdateSprites(int index)
//    {
        
//    }

//    public void ToggleSkinLeft() {

//        ChangeClassRPC(1);
//    }

//    public void ToggleSkinRight()
//    {
//        ChangeClassRPC(-1);

//    }

//    [Rpc(SendTo.Server)]
//    private void ChangeClassRPC(int index)
//    {
//        for (int i = 0; i < classIcons.Length; i++)
//        {
//            if (classIcons[i].activeInHierarchy)
//            {
//                i += index;

//                if (i >= classIcons.Length)
//                    i = 0;
//                ChangeClass((PlayerClass)i);
//                break;
//            }
//        }
//    }

//    private void ChangeClass(PlayerSkin state) //rotate through classes on button press
//    {
//        currentSkin.Value = state;
//        switch (currentSkin.Value)
//        {
//            case PlayerSkin.CHICKEN:
                 
//                break;

//            case PlayerSkin.BIRD:
//                Debug.Log("Ninja Class");
//                break;

//            case PlayerSkin.SMILES:
//                Debug.Log("Sniper Class");
//                break;
//        }
        

//    }

   
//}
