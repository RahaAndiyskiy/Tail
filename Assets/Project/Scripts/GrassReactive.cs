using UnityEngine;

public class GrassReactive : MonoBehaviour
{
    public Transform playerCamera;       // В Inspector перетащи Main Camera
    public float reactionRadius = 2f;    // Радиус, в котором трава реагирует
    public float moveDistance = 0.5f;    // Насколько трава отклоняется по оси X
    public float moveSpeed = 5f;         // Скорость возвращения

    Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
        if (!playerCamera)
            playerCamera = Camera.main.transform;
    }

    void Update()
    {
        float dist = Vector3.Distance(playerCamera.position, transform.position);

        if (dist < reactionRadius)
        {
            // Вычисляем направление от камеры до травы
            Vector3 dir = (transform.position - playerCamera.position).normalized;
            // Двигаем траву вбок по локальной оси X
            Vector3 targetPos = startPos + dir.x * moveDistance * Vector3.right;
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * moveSpeed);
        }
        else
        {
            // Возврат в исходную позицию
            transform.position = Vector3.Lerp(transform.position, startPos, Time.deltaTime * moveSpeed);
        }
    }
}
