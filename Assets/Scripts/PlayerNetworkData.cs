using System.Xml.Serialization;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerNetworkData : NetworkBehaviour
{
    [SerializeField] private TMP_Text playerInfoText;

    public NetworkVariable<FixedString64Bytes> PlayerName = new NetworkVariable<FixedString64Bytes>("Player"); // NetworkVariables keep the sync

    public NetworkVariable<int> Health =  new NetworkVariable<int>(100);

    public NetworkVariable<int> Score = new NetworkVariable<int>(0);

    public NetworkVariable<bool> isReady = new NetworkVariable<bool>(false);

    public NetworkVariable<float> facingAngle = new NetworkVariable<float>(0f); //stores facing angle

    public NetworkVariable<int> Ammo = new NetworkVariable<int>(0);


    [SerializeField] private Transform playerVisual;

    //[SerializeField] private SpriteRenderer ownerPlayer;

    [SerializeField] private GameObject localPlayerMarker;

   

    private void Awake()
    {
       
        //ownerPlayer = GetComponent<SpriteRenderer>();
    }
    public override void OnNetworkSpawn() //when the connection is made
    {
        if (localPlayerMarker != null)
            localPlayerMarker.SetActive(IsOwner); //add colour change aswell

        facingAngle.OnValueChanged += OnFacingAngleChanged;
        PlayerName.OnValueChanged += OnNameChanged;
        isReady.OnValueChanged += OnBoolValueChanged;
        Health.OnValueChanged += OnIntValueChanged;
        Score.OnValueChanged += OnIntValueChanged;
        Ammo.OnValueChanged += OnIntValueChanged;

      
    
        UpdatePlayerDisplay();
        ApplyFacingValue(facingAngle.Value);

        if (!IsOwner) return;

        CameraFollow cameraFollow = Camera.main.GetComponent<CameraFollow>();
        cameraFollow.SetTarget(transform);

        NetworkGameManager gameManager = FindFirstObjectByType<NetworkGameManager>();
      
        gameManager.localPlayer = this; // manager knows which player belongs to local client

        string requestedName = gameManager.GetPlayerName();

        if (string.IsNullOrWhiteSpace(requestedName))
            requestedName = $"Player {OwnerClientId}";

        if (IsServer)
        {
            transform.position = new Vector3(5, 0, 0f); //0*3 = 0, 1*3 = 3
        }

        SetPlayerNameRpc(new FixedString64Bytes(requestedName));
    }

    public override void OnNetworkDespawn()
    {
        PlayerName.OnValueChanged -= OnNameChanged;
        isReady.OnValueChanged -= OnBoolValueChanged;
        Health.OnValueChanged -= OnIntValueChanged;
        Score.OnValueChanged -= OnIntValueChanged;
        facingAngle.OnValueChanged -= OnFacingAngleChanged;
        Ammo.OnValueChanged -= OnIntValueChanged;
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


    private void OnIntValueChanged(int previousValue, int newValue)
    {
        UpdatePlayerDisplay();
    }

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

        playerInfoText.text =
            $"{PlayerName.Value}" +
            $" | HP: {Health.Value}\n" +
            $" | Score: {Score.Value}\n" + 
            $"Ready? {isReady.Value}\n" +
            $"Ammo: {Ammo.Value}";

       
    }

    [Rpc(SendTo.Server)]
    private void SetPlayerNameRpc(FixedString64Bytes newName)
    {
        string value = newName.ToString().Trim();

        if (string.IsNullOrEmpty(value))
            value = $"Player {OwnerClientId}";

        if (value.Length > 16)
            value = value.Substring(0, 16);

        PlayerName.Value = new FixedString64Bytes(value);
    }

    [Rpc(SendTo.Server)]
    public void setReadyRpc(bool ready)
    {
        isReady.Value = ready;
    }
  
    public void TakeDamage(int damage)
    {
        if (!IsServer)
            return;

        Health.Value = Mathf.Max(Health.Value - damage, 0);
    }

    public void AddScore(int amount)
    {
        if (!IsServer)
            return;

        Score.Value += amount;
    }

    [Rpc(SendTo.Server)]
    public void SetFacingAngleRPC(float angle)
    {
       
        facingAngle.Value = angle;

    }

    private void Update()
    {
        // TEMPORARY LAB TEST CODE 
        if (!IsServer)
            return;

        if (Keyboard.current.hKey.wasPressedThisFrame)
            TakeDamage(10);

        if (Keyboard.current.pKey.wasPressedThisFrame)
            AddScore(1);
    }
}