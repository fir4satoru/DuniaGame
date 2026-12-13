using UnityEngine;

namespace VintageBakery
{
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 10f;
    public float screenBoundaryX = 7.5f;

    void Start()
    {
        if (moveSpeed <= 0f) moveSpeed = 10f;
        if (screenBoundaryX <= 0f) screenBoundaryX = 7.5f;
    }

    void Update()
    {
        float moveInput = Input.GetAxisRaw("Horizontal");
        Vector3 newPos = transform.position + Vector3.right * moveInput * moveSpeed * Time.deltaTime;

        newPos.x = Mathf.Clamp(newPos.x, -screenBoundaryX, screenBoundaryX);
        transform.position = newPos;
    }
}
}
