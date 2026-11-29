using UnityEngine;

public class IsGrounded : MonoBehaviour
{
    [Header("Ground Check")]
    public float groundCheckDistance = 0.3f;
    public float groundCheckRadius = 0.25f;
    public LayerMask groundLayer;

    bool isGrounded;

    void Start()
    {
        
    }

    bool CheckGrounded()
    {
        Vector3 checkPoint = transform.position + Vector3.down * groundCheckDistance;
        return isGrounded = Physics.CheckSphere(checkPoint, groundCheckRadius, groundLayer);
    }

    public bool GetIsGrounded()
    {
        return isGrounded;
    }

    void Update()
    {
        CheckGrounded();
    }
}
