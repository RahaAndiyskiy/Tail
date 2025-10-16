using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement (танковое)")]
    public bool moveInWorldZ = true;     // true: двигаться строго по мировому Z
    public float forwardSpeed = 0.3f;    // м/с (ты просил именно 0.3)
    public float backwardSpeed = 0.3f;   // м/с
    public KeyCode forwardKey = KeyCode.W;
    public KeyCode backwardKey = KeyCode.S;

    [Header("Look (мышь с ограничениями)")]
    public Transform cameraPivot;        // узел yaw/pitch
    public Transform cameraBob;          // узел боба/свая/ролла
    public float sensX = 1.2f;
    public float sensY = 1.0f;
    public float maxYaw = 45f;
    public float maxPitch = 25f;
    public float lookSmooth = 12f;

    [Header("Шаг (синхрон от скорости)")]
    public float stepLengthMeters = 0.22f; // длина шага (под твои 0.3 м/с даст ~1.36 шага/с)
    public float stepBobY = 0.035f;        // амплитуда провала (м)
    public float stepSwayX = 0.02f;        // увод вбок (м)
    public float stepRollDeg = 2f;         // ролл (°)
    public float bobReturnSmooth = 12f;    // возвращение к нулю на стопе

    [Header("Footstep SFX")]
    public AudioSource footstepSource;     // можно обычный AudioSource на камере
    public AudioClip[] footstepClips;      // если пусто, возьмём footstepSource.clip
    public float footstepVolume = 0.9f;
    public float footstepPitchJitter = 0.04f;

    [Header("KickShake (по контакту)")]
    public bool kickEnabled = true;
    public float kickPosAmp = 0.012f;
    public float kickRotAmpDeg = 1.0f;
    public float kickDuration = 0.11f;
    public float kickDamping = 12f;
    public float kickNoise = 0.15f;

    // --- internal
    float _targetYaw, _targetPitch, _yaw, _pitch;
    Vector3 _bobBasePos; Quaternion _bobBaseRot;

    float _phase01;          // фаза шага [0..1)
    int _stepIndex;          // 0/1/2... определяет лев/прав знак
    bool _midPlayed;         // чтобы удар/звук сработал один раз на 0.5

    // kick
    float _kickT;
    Vector3 _kickPos, _kickTargetPos;
    Vector3 _kickRot, _kickTargetRot;

    void Start()
    {
        if (cameraBob) { _bobBasePos = cameraBob.localPosition; _bobBaseRot = cameraBob.localRotation; }
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    void Update()
    {
        HandleLook();
        HandleMoveAndSteps();
        UpdateKick();
    }

    void HandleLook()
    {
        if (!cameraPivot) return;
        float mx = Input.GetAxis("Mouse X") * sensX;
        float my = Input.GetAxis("Mouse Y") * sensY;

        _targetYaw = Mathf.Clamp(_targetYaw + mx, -maxYaw, maxYaw);
        _targetPitch = Mathf.Clamp(_targetPitch - my, -maxPitch, maxPitch);

        float k = 1f - Mathf.Exp(-lookSmooth * Time.deltaTime);
        _yaw = Mathf.Lerp(_yaw, _targetYaw, k);
        _pitch = Mathf.Lerp(_pitch, _targetPitch, k);

        cameraPivot.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
    }

    void HandleMoveAndSteps()
    {
        // ввод W/S
        float input = 0f;
        if (Input.GetKey(forwardKey)) input += 1f;
        if (Input.GetKey(backwardKey)) input -= 1f;

        // скорость и знак направления
        float signedSpeed =
            (input > 0f) ? +forwardSpeed :
            (input < 0f) ? -backwardSpeed : 0f;

        // направление движения (танковое, камера не влияет)
        Vector3 dir = moveInWorldZ ? Vector3.forward : transform.forward;

        // ДВИЖЕНИЕ — В ТОМ ЧИСЛЕ НАЗАД (знак важен!)
        Vector3 delta = dir * signedSpeed * Time.deltaTime;
        transform.position += delta;

        // шаг: фаза растёт от пройденной дистанции (без знака)
        float meters = Mathf.Abs(signedSpeed) * Time.deltaTime;
        bool moving = meters > 1e-5f && stepLengthMeters > 1e-5f;

        if (moving)
        {
            _phase01 += meters / stepLengthMeters;        // частота = speed / stepLength
            if (!_midPlayed && _phase01 >= 0.5f)
            {
                PlayFootstep();
                if (kickEnabled) DoKick();
                _midPlayed = true;
            }
            if (_phase01 >= 1f)
            {
                _phase01 -= 1f;
                _stepIndex++;
                _midPlayed = false;
            }
            ApplyBobSwayRoll(_phase01, _stepIndex);
        }
        else
        {
            // возврат к базе
            if (cameraBob)
            {
                float k = 1f - Mathf.Exp(-bobReturnSmooth * Time.deltaTime);
                cameraBob.localPosition = Vector3.Lerp(cameraBob.localPosition, _bobBasePos, k);
                cameraBob.localRotation = Quaternion.Slerp(cameraBob.localRotation, _bobBaseRot, k);
            }
            _midPlayed = false; // чтобы старт шага сработал корректно
        }
    }

    void ApplyBobSwayRoll(float phase01, int stepIndex)
    {
        if (!cameraBob) return;

        float sin = Mathf.Sin(phase01 * Mathf.PI);     // 0 -> 1 -> 0
        float sign = (stepIndex % 2 == 0) ? +1f : -1f; // левая/правая

        float x = _bobBasePos.x + sign * stepSwayX * sin;
        float y = _bobBasePos.y - stepBobY * sin;
        float z = _bobBasePos.z;

        float roll = sign * stepRollDeg * sin;

        cameraBob.localPosition = new Vector3(x, y, z);
        cameraBob.localRotation = _bobBaseRot * Quaternion.Euler(0f, 0f, roll);
    }

    // --- звук шага ---
    void PlayFootstep()
    {
        if (!footstepSource) return;

        AudioClip clip = null;
        if (footstepClips != null && footstepClips.Length > 0)
            clip = footstepClips[Random.Range(0, footstepClips.Length)];
        else
            clip = footstepSource.clip; // используем тот, что на самом AudioSource

        if (!clip) return;
        footstepSource.pitch = 1f + Random.Range(-footstepPitchJitter, footstepPitchJitter);
        footstepSource.PlayOneShot(clip, footstepVolume);
    }

    // --- KickShake ---
    void DoKick()
    {
        float noise = 1f + Random.Range(-kickNoise, kickNoise);
        float lrSign = (_stepIndex % 2 == 0) ? +1f : -1f;

        _kickTargetPos = new Vector3(0f, -kickPosAmp * noise, kickPosAmp * 0.6f * noise);
        _kickTargetRot = new Vector3(kickRotAmpDeg * noise, 0f, lrSign * kickRotAmpDeg * 0.5f * noise);
        _kickT = 0f;
    }

    void UpdateKick()
    {
        if (!cameraBob) return;

        if (_kickT >= kickDuration)
        {
            float k = 1f - Mathf.Exp(-kickDamping * Time.deltaTime);
            _kickPos = Vector3.Lerp(_kickPos, Vector3.zero, k);
            _kickRot = Vector3.Lerp(_kickRot, Vector3.zero, k);
        }
        else
        {
            _kickT += Time.deltaTime;
            float p = Mathf.Clamp01(_kickT / Mathf.Max(0.0001f, kickDuration));
            float shape = Mathf.Sin(p * Mathf.PI); // 0..1..0

            Vector3 desiredPos = _kickTargetPos * shape;
            Vector3 desiredRot = _kickTargetRot * shape;

            float k = 1f - Mathf.Exp(-kickDamping * Time.deltaTime);
            _kickPos = Vector3.Lerp(_kickPos, desiredPos, k);
            _kickRot = Vector3.Lerp(_kickRot, desiredRot, k);
        }

        cameraBob.localPosition += _kickPos;
        cameraBob.localRotation *= Quaternion.Euler(_kickRot);
    }

    void OnDisable()
    {
        if (Cursor.lockState == CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
}

