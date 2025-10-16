using UnityEngine;

public class GrassIdle : MonoBehaviour
{
    public float swayAmplitude = 5f;   // угол колебания
    public float swaySpeed = 2f;       // скорость колебания
    float baseYRot;
    float randomOffset;

    void Start()
    {
        baseYRot = transform.eulerAngles.y;
        randomOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        float angle = Mathf.Sin(Time.time * swaySpeed + randomOffset) * swayAmplitude;
        transform.eulerAngles = new Vector3(0f, baseYRot + angle, 0f);
    }
}
