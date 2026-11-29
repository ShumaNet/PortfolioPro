using Unity.VisualScripting;
using UnityEngine;

public class Jump : MonoBehaviour
{
    private Rigidbody rb;
    
    private bool isSliding = false;
    private bool isJumping = false;
    public float jumpForce = 5f;

    bool StartRace = false;

    public StartoftheRace startOfTheRace;
    public IsGrounded isGrounded;

    bool gameStarted = false; 

    void Start()
    {
        if(rb == null)
           rb = GetComponent<Rigidbody>();

        if (startOfTheRace == null)
            startOfTheRace = FindObjectOfType<StartoftheRace>();

        if (startOfTheRace != null)
            startOfTheRace.StartingRace += GameIsStarted;

        if (isGrounded == null)
            isGrounded = GetComponent<IsGrounded>();
    }

    bool GameIsStarted()
    {
        StartRace = true;
        return true;
    }

    public void Jumping()
    {
        Debug.Log($"Jump called | isGrounded={isGrounded.GetIsGrounded()} | isSliding={isSliding} | isJumping={isJumping}");

        if (!isGrounded.GetIsGrounded() || isSliding || isJumping || gameStarted)
            return;

        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        isJumping = true;
        
    }

    void Update()
    {
        
    }

    private void OnDestroy()
    {
        startOfTheRace.StartingRace -= GameIsStarted;
    }
}
