using System.ComponentModel.Design.Serialization;
using Unity.Netcode;
using UnityEngine;

public class PlayerController : NetworkBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private float moveSpeed = 5f;
    private float sprintMultiplyer = 2f;
  
    [SerializeField] private Transform bodyTransform; //only rotate the body
    private Vector2 moveInput;
    private bool isSprinting = false;
    private PlayerControls controls;
    private Rigidbody2D rb;
    private Vector2 mouse;



    private void Awake()
    {
        controls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
       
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
        if (!IsOwner)
            return;

        moveInput = controls.Player.Move.ReadValue<Vector2>();
        isSprinting = controls.Player.Sprint.IsPressed();
        mouse = controls.Player.Mouse.ReadValue<Vector2>();

        Vector3 mousePos = Camera.main.ScreenToWorldPoint(mouse);
        Vector3 mouseDir = mousePos - rb.transform.position;
        if (moveInput.sqrMagnitude > 1f)
        {
            moveInput.Normalize();
        }

        if (moveInput.sqrMagnitude >= 0.00f)
        {
            float angle = Mathf.Atan2(-mouseDir.x, mouseDir.y) * Mathf.Rad2Deg;
            bodyTransform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void FixedUpdate()
    {
        if (!IsOwner) 
            return;

        float currentSpeed = moveSpeed;
        if (isSprinting)
        {
            currentSpeed *= sprintMultiplyer;
      
        }

        Vector2 nextPos = rb.position + moveInput * currentSpeed * Time.fixedDeltaTime;

        rb.MovePosition(nextPos);

      
    }
}
