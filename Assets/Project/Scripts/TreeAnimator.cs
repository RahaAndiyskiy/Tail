using UnityEngine;

public class TreeAnimator : MonoBehaviour
{
    [Header("Параметры покачивания")]
    public float swayAmplitude = 2f;   // угол в градусах
    public float swaySpeed = 1f;       // скорость колебания
    public float scaleAmplitude = 0.03f; // насколько "дышит" дерево
    public float scaleSpeed = 1.5f;

    float randomOffsetRot;
    float randomOffsetScale;
    Vector3 baseScale;
    float baseYRot;

    void Start()
    {
        baseScale = transform.localScale;
        baseYRot = transform.eulerAngles.y;
        randomOffsetRot = Random.Range(0f, Mathf.PI * 2f);
        randomOffsetScale = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        // Покачивание
        float angle = Mathf.Sin(Time.time * swaySpeed + randomOffsetRot) * swayAmplitude;
        transform.eulerAngles = new Vector3(0f, baseYRot + angle, 0f);

        // "Дыхание" — микропульсация масштаба
        float s = 1f + Mathf.Sin(Time.time * scaleSpeed + randomOffsetScale) * scaleAmplitude;
        transform.localScale = baseScale * s;
    }
}
