using System.ComponentModel.Design.Serialization;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : NetworkBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private float moveSpeed = 5f;
    private float sprintMultiplyer = 2f;
    

    [Header("Aiming")]
    [SerializeField] private Transform bodyTransform; //only rotate the body
    [SerializeField] private float aimAngleOffset = -90f;
    private PlayerNetworkData playerData;
    private Vector2 aimInput;
    private Vector2 moveInput;
    private bool isSprinting = false;
    private PlayerControls controls;
    private Rigidbody2D rb;
    private Vector2 mouse;



    private void Awake()
    {
        controls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
        playerData = GetComponent<PlayerNetworkData>();
      
    }

    private void OnEnable()
    {
        controls.Player.Enable();
    }

    private void OnDisable()
    {
        controls.Player.Disable();
    }

    private void Update()
    {
        if (!IsOwner) return;

        if (Keyboard.current.lKey.wasPressedThisFrame)
        {
            Debug.Log("Controller Says:" + gameManager.state.Value);
        }
           
        // check inputs 
        moveInput = controls.Player.Move.ReadValue<Vector2>();
        isSprinting = controls.Player.Sprint.IsPressed();
        aimInput = controls.Player.Mouse.ReadValue<Vector2>();

        if (!playerData.isAlive.Value) // if dead don't move
        {
            moveInput = Vector2.zero;
            return;
        }

        //Vector3 mousePos = Camera.main.ScreenToWorldPoint(aimInput); // convert screenspace mouse pos to world space
        //Vector3 mouseDir = mousePos - rb.transform.position;
        

        float distanceFromCamera = Mathf.Abs(Camera.main.transform.position.z - transform.position.z);
       
        
        
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(new Vector3(aimInput.x, aimInput.y, distanceFromCamera));
        Vector2 direction = (Vector2)mouseWorld - (Vector2)transform.position;

        //if (moveInput.sqrMagnitude > 1f)
        //    moveInput.Normalize();
 

        float angle = Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg - aimAngleOffset;

        bodyTransform.localRotation = Quaternion.Euler(0f, 0f, angle);

        playerData.SetFacingAngleRPC(angle);

    }

    private void FixedUpdate()
    {
        if (!IsOwner) return;

        if (!playerData.isAlive.Value) return; //if dead return

        float currentSpeed = moveSpeed;
        if (isSprinting)
        {
            currentSpeed *= sprintMultiplyer;
      
        }

        Vector2 nextPos = rb.position + moveInput * currentSpeed * Time.fixedDeltaTime;

        rb.MovePosition(nextPos);

      
    }
}
