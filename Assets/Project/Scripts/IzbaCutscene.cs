using System.Collections;
using UnityEngine;

public class IzbaCutscene_FlashWindow : MonoBehaviour
{
    [Header("Distance trigger (no physics)")]
    public Transform player;                 // камера игрока
    public Transform catScenePoint;          // точка срабатывания
    public float triggerDistance = 2f;
    public bool oneTime = true;

    [Header("Refs")]
    public Animator izbaAnimator;            // Animator избы
    public GameObject windowLight;           // объект со светом окна (на нём компонент Light)
    private Light _winLight;

    [Header("Disable during cutscene")]
    public Behaviour[] controlsToDisable;    // сюда добавь контроллер(ы) игрока (на PlayerRoot и т.п.)

    [Header("Animator (triggers / states)")]
    public bool useTriggers = true;
    public string turnTrigger = "Turn";
    public string turnStateName = "Izba_Turn_180";
    public string seatTrigger = "Seat";
    public string seatStateName = "Izba_Seat";
    public float turnTimeout = 5f;
    public float seatTimeout = 5f;
    public bool useDurationFallbackIfStateNotFound = true;
    public float turnDurationFallback = 1.2f;
    public float seatDurationFallback = 0.8f;

    [Header("SFX (optional)")]
    public AudioSource sfx;
    public AudioClip sfxStart, sfxTurn, sfxSeat, sfxLightOn;

    [Header("WindowLight flash (uses windowLight.Light)")]
    public float baseIntensity = 50f;        // старт
    public float peakIntensity = 5000f;      // пик
    public float baseRange = 1f;             // старт радиуса
    public float peakRange = 15f;            // пик радиуса
    public float riseTime = 4.0f;            // рост 50->5000 и 1->15 за 4 сек
    public float holdTime = 1.0f;            // держим 1 сек на пике
    public bool turnWindowLightOffAfter = true; // погасить и выключить GO в конце

    [Header("Camera shake (gentle, growing)")]
    public Transform shakeTarget;            // обычно CameraBob или MainCamera
    public float shakePosAmp = 0.01f;        // позиционный дрожж на пике (мягкий)
    public float shakeRotAmpDeg = 0.6f;      // угловой дрожж на пике (°)
    public float shakeFrequency = 22f;       // частота дрожжа

    bool _running, _triggered;

    void Awake()
    {
        if (windowLight)
        {
            _winLight = windowLight.GetComponent<Light>();
            if (_winLight)
            {
                _winLight.intensity = baseIntensity;
                _winLight.range = baseRange;
            }
            windowLight.SetActive(false);
        }
    }

    void Update()
    {
        if (_running || (_triggered && oneTime)) return;
        if (!player || !catScenePoint) return;

        if (Vector3.Distance(player.position, catScenePoint.position) <= triggerDistance)
        {
            _triggered = true;
            StartCoroutine(RunCutscene());
        }
    }

    IEnumerator RunCutscene()
    {
        _running = true;

        // отключить управление
        SetControls(false);
        PlayOneShot(sfxStart);

        // поворот избы
        PlayOneShot(sfxTurn);
        if (useTriggers) izbaAnimator.SetTrigger(turnTrigger);
        else izbaAnimator.CrossFadeInFixedTime(turnStateName, 0.05f, 0);
        yield return WaitForStateDoneSafe(turnStateName, turnTimeout, turnDurationFallback);

        // «сесть»
        PlayOneShot(sfxSeat);
        if (useTriggers) izbaAnimator.SetTrigger(seatTrigger);
        else izbaAnimator.CrossFadeInFixedTime(seatStateName, 0.05f, 0);
        yield return WaitForStateDoneSafe(seatStateName, seatTimeout, seatDurationFallback);

        // включаем окно + вспышка (рост 4с → удержание 1с → off)
        if (windowLight) windowLight.SetActive(true);
        PlayOneShot(sfxLightOn);
        yield return FlashWindowWithGentleShake();

        if (turnWindowLightOffAfter && windowLight) windowLight.SetActive(false);

        // вернуть управление
        SetControls(true);
        _running = false;
    }

    IEnumerator FlashWindowWithGentleShake()
    {
        // базовые позы для shakeTarget
        Vector3 basePos = Vector3.zero; Vector3 baseRot = Vector3.zero;
        if (shakeTarget)
        {
            basePos = shakeTarget.localPosition;
            baseRot = shakeTarget.localEulerAngles;
        }
        if (_winLight)
        {
            _winLight.intensity = baseIntensity;
            _winLight.range = baseRange;
        }

        float t = 0f;

        // RISE: плавный рост Intensity 50->5000 и Range 1->15 за riseTime, дрожж растёт 0->1
        while (t < riseTime)
        {
            float k = Mathf.Clamp01(t / Mathf.Max(0.0001f, riseTime)); // 0..1

            if (_winLight)
            {
                _winLight.intensity = Mathf.Lerp(baseIntensity, peakIntensity, k);
                _winLight.range = Mathf.Lerp(baseRange, peakRange, k);
            }

            ApplyShake(shakeTarget, basePos, baseRot, k); // по нарастающей
            t += Time.deltaTime;
            yield return null;
        }

        if (_winLight)
        {
            _winLight.intensity = peakIntensity;
            _winLight.range = peakRange;
        }

        // HOLD: 1 сек на максимуме, дрожж = 1 (но амплитуды мягкие)
        float h = 0f;
        while (h < holdTime)
        {
            ApplyShake(shakeTarget, basePos, baseRot, 1f);
            h += Time.deltaTime;
            yield return null;
        }

        // OFF: мгновенно в ноль и вернуть камеру
        if (_winLight)
        {
            _winLight.intensity = 0f;
            _winLight.range = 0f; // или верни к baseRange, если нужен слабый хвост
        }
        if (shakeTarget)
        {
            shakeTarget.localPosition = basePos;
            shakeTarget.localRotation = Quaternion.Euler(baseRot);
        }
    }

    void ApplyShake(Transform target, Vector3 basePos, Vector3 baseRot, float power01)
    {
        if (!target || power01 <= 0f) return;

        float t = Time.time * shakeFrequency;

        // Perlin → [-1..1]
        float nx = (Mathf.PerlinNoise(t, 0.37f) - 0.5f) * 2f;
        float ny = (Mathf.PerlinNoise(0.19f, t) - 0.5f) * 2f;
        float nz = (Mathf.PerlinNoise(t * 0.7f, t * 1.3f) - 0.5f) * 2f;

        Vector3 posOff = new Vector3(nx, ny, nz) * (shakePosAmp * power01);
        Vector3 rotOff = new Vector3(
            ny * shakeRotAmpDeg,
            nx * shakeRotAmpDeg * 0.4f,
            nz * shakeRotAmpDeg * 0.4f
        ) * power01;

        // ставим ПОВЕРХ базовой позы (без накопления)
        target.localPosition = basePos + posOff;
        target.localRotation = Quaternion.Euler(baseRot + rotOff);
    }

    // -------- helpers ----------
    IEnumerator WaitForStateDoneSafe(string stateName, float timeout, float fallbackSeconds, int layer = 0)
    {
        if (!izbaAnimator) yield break;

        int targetHash = Animator.StringToHash(stateName);
        float t = 0f;

        // дождаться входа
        while (true)
        {
            var st = izbaAnimator.GetCurrentAnimatorStateInfo(layer);
            var next = izbaAnimator.GetNextAnimatorStateInfo(layer);
            bool inCurrent = st.shortNameHash == targetHash;
            bool inNext = izbaAnimator.IsInTransition(layer) && next.shortNameHash == targetHash;

            if (inCurrent || inNext) break;

            if (t >= timeout)
            {
                if (useDurationFallbackIfStateNotFound)
                    yield return new WaitForSeconds(fallbackSeconds);
                yield break;
            }
            t += Time.deltaTime;
            yield return null;
        }

        // дождаться завершения
        t = 0f;
        while (true)
        {
            var st = izbaAnimator.GetCurrentAnimatorStateInfo(layer);
            bool done = st.shortNameHash == targetHash && st.normalizedTime >= 1f && !izbaAnimator.IsInTransition(layer);
            if (done) break;

            if (t >= timeout) break;
            t += Time.deltaTime;
            yield return null;
        }
    }

    void SetControls(bool enabled)
    {
        if (controlsToDisable == null) return;
        foreach (var b in controlsToDisable) if (b) b.enabled = enabled;
    }

    void PlayOneShot(AudioClip c)
    {
        if (sfx && c) sfx.PlayOneShot(c);
    }
}
