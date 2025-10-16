using UnityEngine;
using UnityEngine.InputSystem; // New Input System

public class CameraRigMover : MonoBehaviour
{
    [Header("Movement (world Z only)")]
    public float moveSpeed = 1.8f;   // медленный шаг
    public float acceleration = 4f;
    public float deceleration = 6f;

    Vector3 currentVelocity;

    void Update()
    {
        // Целевой вектор скорости только по мировой оси Z
        Vector3 targetVelocity = Vector3.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) targetVelocity += Vector3.forward * moveSpeed;
            if (Keyboard.current.sKey.isPressed) targetVelocity -= Vector3.forward * moveSpeed;
        }

        float rate = (targetVelocity == Vector3.zero ? deceleration : acceleration) * Time.deltaTime;
        currentVelocity = Vector3.MoveTowards(currentVelocity, targetVelocity, rate);

        transform.position += currentVelocity * Time.deltaTime;
    }
}
