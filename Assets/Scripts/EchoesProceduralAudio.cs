using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(AudioSource))]
public class EchoesProceduralAudio : MonoBehaviour
{
    [Header("Volume Settings")]
    [Range(0f, 1f)] public float ambientVolume = 0.04f;
    [Range(0f, 1f)] public float footstepVolume = 0.22f;
    [Range(0f, 1f)] public float eerieVolume = 0.34f;
    [Range(0f, 1f)] public float sfxVolume = 0.55f;

    [Header("Random Eerie Sound Timing")]
    public float minEerieInterval = 12f;
    public float maxEerieInterval = 26f;
    public float eerieMinDistance = 8f;
    public float eerieMaxDistance = 20f;

    [Header("Optional Real Eerie Clips (Recommended for Realism)")]
    public AudioClip[] customEerieClips;

    [Header("Optional Real Footstep Clips (Override Procedural)")]
    public AudioClip[] customWalkClips;
    public AudioClip[] customSprintClips;

    [Header("Footstep Timing")]
    public float walkStepInterval = 0.50f;
    public float sprintStepInterval = 0.31f;

    [Header("Radio 09.4 Proximity")]
    public float radioProximityRange = 28f;

    private EchoesPlayerController controller;
    private CharacterController charCtrl;
    private AudioSource sfxSource;
    private AudioSource footstepSource;
    private AudioSource ambientSource;
    private AudioSource radioStaticSource;
    private AudioSource eerie3DSource;

    private AudioClip logChimeClip;
    private AudioClip cablePickupClip;
    private AudioClip radioPulseClip;
    private AudioClip endingAClip;
    private AudioClip endingBClip;
    private AudioClip healClip;
    private AudioClip hurtClip;
    private AudioClip procWalkStepClip;
    private AudioClip procSprintStepClip;
    private AudioClip[] eerieClips;

    private float lastBlood = -1f;
    private float hurtSoundCooldown;
    private float stepTimer;
    private float eerieTimer;
    private bool leftFootNext = true;
    private bool endingAudioPlayed;

    private void Awake()
    {
        controller = GetComponent<EchoesPlayerController>();
        charCtrl = GetComponent<CharacterController>();

        sfxSource = GetComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.volume = sfxVolume;

        footstepSource = gameObject.AddComponent<AudioSource>();
        footstepSource.playOnAwake = false;
        footstepSource.loop = false;
        footstepSource.spatialBlend = 0f;
        footstepSource.volume = footstepVolume;

        logChimeClip = CreateToneSequence(new float[] { 520f, 680f, 880f }, 0.09f, 0.45f, false);
        cablePickupClip = CreateToneSequence(new float[] { 440f, 880f }, 0.07f, 0.5f, false);
        radioPulseClip = CreateRadioSignalClip(1.2f);
        endingAClip = CreateToneSequence(new float[] { 440f, 554f, 659f, 880f }, 0.14f, 0.5f, false);
        endingBClip = CreateToneSequence(new float[] { 440f, 349f, 261f }, 0.18f, 0.5f, false);
        healClip = CreateToneSequence(new float[] { 600f, 750f }, 0.08f, 0.35f, false);
        hurtClip = CreateToneSequence(new float[] { 190f, 140f }, 0.09f, 0.4f, true);

        procWalkStepClip = CreateRealisticFootstepClip(0.14f, 85f, 0.55f, false);
        procSprintStepClip = CreateRealisticFootstepClip(0.12f, 105f, 0.72f, true);

        eerieClips = new AudioClip[]
        {
            CreateEerieWhisperDroneClip(1.8f),
            CreateEerieSignalBlipClip(0.85f),
            CreateEerieHollowTapClip(1.1f)
        };

        if (controller != null)
        {
            if (controller.sfxSource == null) controller.sfxSource = sfxSource;
            if (controller.log1Clip == null) controller.log1Clip = logChimeClip;
            if (controller.radioClip == null) controller.radioClip = radioPulseClip;
            lastBlood = controller.currentBlood;
        }

        GameObject ambGo = new GameObject("AmbientIslandAudio");
        ambGo.transform.SetParent(transform, false);
        ambientSource = ambGo.AddComponent<AudioSource>();
        ambientSource.clip = CreateIslandWindLoop(4f);
        ambientSource.loop = true;
        ambientSource.playOnAwake = false;
        ambientSource.spatialBlend = 0f;
        ambientSource.volume = ambientVolume;
        ambientSource.Play();

        GameObject radGo = new GameObject("Radio094StaticAudio");
        radGo.transform.SetParent(transform, false);
        radioStaticSource = radGo.AddComponent<AudioSource>();
        radioStaticSource.clip = CreateRadioSignalClip(2.0f);
        radioStaticSource.loop = true;
        radioStaticSource.playOnAwake = false;
        radioStaticSource.spatialBlend = 0f;
        radioStaticSource.volume = 0f;
        radioStaticSource.Play();

        GameObject eerieGo = new GameObject("RandomEerieEmitter");
        eerie3DSource = eerieGo.AddComponent<AudioSource>();
        eerie3DSource.playOnAwake = false;
        eerie3DSource.loop = false;
        eerie3DSource.spatialBlend = 0.85f;
        eerie3DSource.minDistance = 4f;
        eerie3DSource.maxDistance = 30f;
        eerie3DSource.rolloffMode = AudioRolloffMode.Linear;
        eerie3DSource.volume = eerieVolume;

        eerieTimer = Random.Range(minEerieInterval * 0.6f, maxEerieInterval * 0.8f);
    }

    private void OnDestroy()
    {
        if (eerie3DSource != null)
            Destroy(eerie3DSource.gameObject);
    }

    private void Update()
    {
        if (controller == null) return;

        if (ambientSource != null)
            ambientSource.volume = ambientVolume;

        if (hurtSoundCooldown > 0f) hurtSoundCooldown -= Time.deltaTime;

        HandleBloodAudio();
        HandleFootsteps();
        HandleRandomEerieSounds();
        HandleRadioProximityAndEndings();
    }

    private void HandleRandomEerieSounds()
    {
        if (controller.currentBlood <= 0f || eerie3DSource == null)
            return;

        bool hasCustom = customEerieClips != null && customEerieClips.Length > 0;
        if (!hasCustom && (eerieClips == null || eerieClips.Length == 0))
            return;

        eerieTimer -= Time.deltaTime;
        if (eerieTimer <= 0f)
        {
            float minGap = Mathf.Max(2f, Mathf.Min(minEerieInterval, maxEerieInterval));
            float maxGap = Mathf.Max(minGap + 1f, Mathf.Max(minEerieInterval, maxEerieInterval));
            eerieTimer = Random.Range(minGap, maxGap);

            float angleRad = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(eerieMinDistance, eerieMaxDistance);
            Vector3 offset = new Vector3(Mathf.Cos(angleRad) * dist, Random.Range(0.5f, 3f), Mathf.Sin(angleRad) * dist);

            eerie3DSource.transform.position = transform.position + offset;
            eerie3DSource.pitch = Random.Range(0.84f, 1.08f);

            AudioClip chosen = hasCustom
                ? customEerieClips[Random.Range(0, customEerieClips.Length)]
                : eerieClips[Random.Range(0, eerieClips.Length)];

            if (chosen != null)
                eerie3DSource.PlayOneShot(chosen, eerieVolume * Random.Range(0.75f, 1.05f));
        }
    }

    private AudioClip CreateEerieWhisperDroneClip(float duration)
    {
        int sampleRate = 44100;
        int totalSamples = Mathf.RoundToInt(sampleRate * duration);
        float[] data = new float[totalSamples];
        System.Random rng = new System.Random(505);

        float lp = 0f;
        float hp = 0f;
        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;
            float normT = (float)i / totalSamples;
            float n = ((float)rng.NextDouble() * 2f - 1f);
            lp = Mathf.Lerp(lp, n, 0.11f);
            hp = Mathf.Lerp(hp, lp, 0.03f);
            float whisper = (lp - hp) * 2.6f;

            float swell = Mathf.Sin(Mathf.PI * normT);
            swell = swell * swell;
            float wobble = Mathf.Sin(2f * Mathf.PI * (78f + Mathf.Sin(2f * Mathf.PI * 1.6f * t) * 9f) * t) * 0.16f;
            float formant = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 2.2f * normT);
            data[i] = (whisper * formant + wobble) * swell * 0.42f;
        }

        AudioClip clip = AudioClip.Create("EerieWhisperDrone", totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateEerieSignalBlipClip(float duration)
    {
        int sampleRate = 44100;
        int totalSamples = Mathf.RoundToInt(sampleRate * duration);
        float[] data = new float[totalSamples];
        System.Random rng = new System.Random(904);

        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;
            float normT = (float)i / totalSamples;
            float env = Mathf.Sin(Mathf.PI * normT);
            float sweepFreq = Mathf.Lerp(1040f, 540f, normT) + Mathf.Sin(2f * Mathf.PI * 14f * t) * 35f;
            float tone = Mathf.Sin(2f * Mathf.PI * sweepFreq * t) * 0.22f;
            float crackle = (((float)rng.NextDouble() * 2f - 1f) > 0.84f) ? (((float)rng.NextDouble() * 2f - 1f) * 0.42f) : 0f;
            data[i] = (tone + crackle) * env * 0.38f;
        }

        AudioClip clip = AudioClip.Create("EerieSignalBlip", totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateEerieHollowTapClip(float duration)
    {
        int sampleRate = 44100;
        int totalSamples = Mathf.RoundToInt(sampleRate * duration);
        float[] data = new float[totalSamples];

        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;
            float normT = (float)i / totalSamples;
            float tap1 = Mathf.Exp(-t * 16f) * Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(165f, 118f, normT) * t);
            float tap2T = Mathf.Max(0f, t - 0.34f);
            float tap2 = (t >= 0.34f) ? Mathf.Exp(-tap2T * 18f) * Mathf.Sin(2f * Mathf.PI * 138f * tap2T) * 0.65f : 0f;
            float subTail = Mathf.Sin(Mathf.PI * normT) * Mathf.Sin(2f * Mathf.PI * 64f * t) * 0.14f;
            data[i] = (tap1 + tap2 + subTail) * 0.36f;
        }

        AudioClip clip = AudioClip.Create("EerieHollowTap", totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void HandleBloodAudio()
    {
        float curBlood = controller.currentBlood;
        if (lastBlood >= 0f)
        {
            float diff = curBlood - lastBlood;
            if (diff >= 15f && healClip != null)
            {
                sfxSource.PlayOneShot(healClip, sfxVolume * 0.8f);
            }
            else if (diff <= -3f && hurtSoundCooldown <= 0f && hurtClip != null)
            {
                sfxSource.PlayOneShot(hurtClip, sfxVolume * 0.7f);
                hurtSoundCooldown = 1.1f;
            }
        }
        lastBlood = curBlood;
    }

    private void HandleFootsteps()
    {
        bool grounded = charCtrl == null || !charCtrl.enabled || charCtrl.isGrounded;
        Vector3 horizVel = charCtrl != null ? new Vector3(charCtrl.velocity.x, 0f, charCtrl.velocity.z) : Vector3.zero;
        float speed = horizVel.magnitude;

        if (grounded && speed > 0.6f && controller.currentBlood > 0f)
        {
            bool isRunning = speed > controller.walkSpeed * 1.15f;
            float interval = isRunning ? sprintStepInterval : walkStepInterval;
            stepTimer -= Time.deltaTime;

            if (stepTimer <= 0f)
            {
                stepTimer = interval * Random.Range(0.92f, 1.08f);
                AudioClip chosen = PickFootstepClip(isRunning);
                if (chosen != null)
                {
                    float footSidePitch = leftFootNext ? 0.96f : 1.04f;
                    leftFootNext = !leftFootNext;
                    footstepSource.pitch = footSidePitch * Random.Range(0.95f, 1.05f);
                    footstepSource.PlayOneShot(chosen, footstepVolume * Random.Range(0.85f, 1.05f));
                }
            }
        }
        else
        {
            stepTimer = 0.04f;
        }
    }

    private AudioClip PickFootstepClip(bool isRunning)
    {
        if (isRunning && customSprintClips != null && customSprintClips.Length > 0)
            return customSprintClips[Random.Range(0, customSprintClips.Length)];

        if (!isRunning && customWalkClips != null && customWalkClips.Length > 0)
            return customWalkClips[Random.Range(0, customWalkClips.Length)];

        return isRunning ? procSprintStepClip : procWalkStepClip;
    }

    private AudioClip CreateRealisticFootstepClip(float duration, float heelFreq, float gain, bool heavy)
    {
        int sampleRate = 44100;
        int totalSamples = Mathf.RoundToInt(sampleRate * duration);
        float[] rawNoise = new float[totalSamples];
        float[] data = new float[totalSamples];
        System.Random rng = new System.Random(heavy ? 777 : 313);

        for (int i = 0; i < totalSamples; i++)
        {
            rawNoise[i] = ((float)rng.NextDouble() * 2f - 1f);
        }

        float lp = 0f;
        float hpState = 0f;
        for (int i = 0; i < totalSamples; i++)
        {
            float n = rawNoise[i];
            lp = Mathf.Lerp(lp, n, 0.22f);
            hpState = Mathf.Lerp(hpState, lp, 0.035f);
            float crunch = (lp - hpState) * 2.1f;

            float normT = (float)i / totalSamples;
            float heelEnv = Mathf.Exp(-normT * (heavy ? 18f : 24f));
            float pitchDrop = heelFreq * Mathf.Exp(-normT * 9f);
            float heelThump = Mathf.Sin(2f * Mathf.PI * pitchDrop * ((float)i / sampleRate)) * heelEnv * (heavy ? 0.55f : 0.35f);

            float crunchEnv = Mathf.Sin(Mathf.Clamp01(normT * 1.15f) * Mathf.PI) * Mathf.Pow(1f - normT, 1.8f);
            data[i] = (crunch * crunchEnv + heelThump) * gain;
        }

        AudioClip clip = AudioClip.Create(heavy ? "ProcSprintStep" : "ProcWalkStep", totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateToneSequence(float[] freqs, float noteDuration, float gain, bool gritty)
    {
        int sampleRate = 44100;
        int samplesPerNote = Mathf.RoundToInt(sampleRate * noteDuration);
        int totalSamples = samplesPerNote * freqs.Length;
        float[] data = new float[totalSamples];

        for (int n = 0; n < freqs.Length; n++)
        {
            float freq = freqs[n];
            for (int i = 0; i < samplesPerNote; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Sin(Mathf.PI * ((float)i / samplesPerNote));
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t);
                if (gritty) wave = Mathf.Sign(wave) * 0.6f + wave * 0.4f;
                data[n * samplesPerNote + i] = wave * env * gain;
            }
        }

        AudioClip clip = AudioClip.Create("ProcTone", totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateRadioSignalClip(float duration)
    {
        int sampleRate = 44100;
        int totalSamples = Mathf.RoundToInt(sampleRate * duration);
        float[] data = new float[totalSamples];
        System.Random rng = new System.Random(94);

        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;
            float env = Mathf.Clamp01(Mathf.Sin(Mathf.PI * (t / duration)) * 1.4f);
            float pulse = (Mathf.Sin(2f * Mathf.PI * 6f * t) > 0f) ? 1f : 0.25f;
            float carrier = Mathf.Sin(2f * Mathf.PI * 940f * t) * 0.35f;
            float staticNoise = ((float)rng.NextDouble() * 2f - 1f) * 0.14f;
            data[i] = (carrier * pulse + staticNoise) * env * 0.5f;
        }

        AudioClip clip = AudioClip.Create("ProcRadio094", totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateIslandWindLoop(float duration)
    {
        int sampleRate = 44100;
        int totalSamples = Mathf.RoundToInt(sampleRate * duration);
        float[] data = new float[totalSamples];
        System.Random rng = new System.Random(2026);
        float lp = 0f;

        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;
            float white = (float)rng.NextDouble() * 2f - 1f;
            lp = Mathf.Lerp(lp, white, 0.015f);
            float gust = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * (t / duration));
            float subHum = Mathf.Sin(2f * Mathf.PI * 94f * t) * 0.08f;
            data[i] = (lp * 2.4f * gust + subHum) * 0.35f;
        }

        AudioClip clip = AudioClip.Create("ProcIslandWind", totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void HandleRadioProximityAndEndings()
    {
        float targetStaticVol = 0f;
        if (controller.zone4Anchor != null && controller.currentBlood > 0f)
        {
            float dist = Vector3.Distance(transform.position, controller.zone4Anchor.position);
            if (dist <= radioProximityRange)
            {
                float closeness = 1f - Mathf.Clamp01(dist / radioProximityRange);
                targetStaticVol = closeness * closeness * (sfxVolume * 0.35f);
            }
        }

        if (radioStaticSource != null)
            radioStaticSource.volume = Mathf.Lerp(radioStaticSource.volume, targetStaticVol, Time.deltaTime * 6f);

        if (!endingAudioPlayed)
        {
            bool pressed1 = false;
            bool pressed2 = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                pressed1 |= kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
                pressed2 |= kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            pressed1 |= Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
            pressed2 |= Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
#endif
            if (pressed1 && endingAClip != null)
            {
                endingAudioPlayed = true;
                sfxSource.PlayOneShot(endingAClip, sfxVolume);
            }
            else if (pressed2 && endingBClip != null)
            {
                endingAudioPlayed = true;
                sfxSource.PlayOneShot(endingBClip, sfxVolume);
            }
        }
    }
}
