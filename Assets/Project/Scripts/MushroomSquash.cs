using UnityEngine;

public class MushroomSquash : MonoBehaviour
{
    [Header("Настройки дыхания / пульсации")]
    [Tooltip("Базовая скорость пульсации")]
    public float baseSpeed = 2f;

    [Tooltip("Максимальное отклонение скорости (например 0.5 даст ±0.5)")]
    public float speedVariation = 0.5f;

    [Tooltip("Сила сжатия (амплитуда)")]
    public float intensity = 0.15f;

    [Tooltip("Компенсировать ширину при сжатии (сохранять объем)")]
    public bool keepVolume = true;

    private Vector3 _startScale;
    private float _speed;
    private float _phase;

    void Start()
    {
        _startScale = transform.localScale;

        // Рандомная фаза и скорость для каждого гриба
        _phase = Random.Range(0f, Mathf.PI * 2f);
        _speed = baseSpeed + Random.Range(-speedVariation, speedVariation);
    }

    void Update()
    {
        // Волна с учетом индивидуальной фазы
        float wave = Mathf.Sin(Time.time * _speed + _phase);

        float yScale = _startScale.y * (1f - intensity * wave);

        if (keepVolume)
        {
            float xzScale = _startScale.x * (1f + intensity * wave * 0.5f);
            transform.localScale = new Vector3(xzScale, yScale, xzScale);
        }
        else
        {
            transform.localScale = new Vector3(_startScale.x, yScale, _startScale.z);
        }
    }
}
