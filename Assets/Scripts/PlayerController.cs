using System.ComponentModel.Design.Serialization;
using Unity.Netcode;
using UnityEngine;

public class PlayerController : NetworkBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private Transform bodyTransform; //only rotate the body

    
    private Vector2 moveInput;
    private PlayerControls controls;
    private Rigidbody2D rb;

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
      
        if (moveInput.sqrMagnitude > 1f)
        {
            moveInput.Normalize();
        }

        if (moveInput.sqrMagnitude > 0.01f)
        {
            float angle = Mathf.Atan2(-moveInput.x, moveInput.y) * Mathf.Rad2Deg;
            bodyTransform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void FixedUpdate()
    {
        if (!IsOwner) 
            return;
       
        Vector2 nextPos = rb.position + moveInput * moveSpeed * Time.fixedDeltaTime;

        rb.MovePosition(nextPos);

      
    }
}
