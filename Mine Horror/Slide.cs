using UnityEngine;

public class Slide : MonoBehaviour
{
    [Header("Slide")]
    public float slideDuration = 0.7f;
    float slideTimer = 0f;
    public IsSliding isSliding;

    [SerializeField] CapsuleCollider capsuleCollider;
    float originalColliderHeight;
    float originalColliderCenterY;
    [SerializeField] Rigidbody rb;

    IsGrounded isGrounded;

    void Start()
    {
        isGrounded = FindObjectOfType<IsGrounded>();
    }

    public  void sSlide()
    {
        if (isGrounded && !isSliding.GetIsSliding())
        {
            isSliding.SlideTrue();
            slideTimer = slideDuration;
            capsuleCollider.height = originalColliderHeight * 0.5f;
            capsuleCollider.center = new Vector3(0, originalColliderCenterY * 0.5f, 0);
            HandleSlide();
        }
        else if (!isGrounded)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, -20f, rb.linearVelocity.z);
        }
    }

    void HandleSlide()
    {
        if (!isGrounded) return;

        slideTimer -= Time.deltaTime;

        if (slideTimer <= 0f)
        {
            EndSlide();
        }
    }

    void EndSlide()
    {
        isSliding.SlideFalse();
        capsuleCollider.height = originalColliderHeight;
        capsuleCollider.center = new Vector3(0, originalColliderCenterY, 0);
    }

    void Update()
    {
        
    }
}