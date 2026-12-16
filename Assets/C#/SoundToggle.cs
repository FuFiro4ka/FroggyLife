using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class SoundToggle : MonoBehaviour
{
    [SerializeField] private GameObject mutedMark;
    [SerializeField, Range(0f, 1f)] private float croakVolume = 0.8f;

    private const string SoundEnabledKey = "FroggyLife.SoundEnabled";
    private bool soundEnabled = true;
    private AudioSource clickAudioSource;

    private void Awake()
    {
        soundEnabled = PlayerPrefs.GetInt(SoundEnabledKey, 1) == 1;
        clickAudioSource = GetComponent<AudioSource>();

        if (clickAudioSource != null)
        {
            clickAudioSource.playOnAwake = false;
            clickAudioSource.loop = false;
            clickAudioSource.spatialBlend = 0f;
        }

        ApplySoundState();
    }

    private void Update()
    {
        if (soundEnabled && LeftMousePressedThisFrame() &&
            clickAudioSource != null && clickAudioSource.clip != null)
        {
            clickAudioSource.PlayOneShot(clickAudioSource.clip, croakVolume);
        }
    }

    public void ToggleSound()
    {
        soundEnabled = !soundEnabled;
        PlayerPrefs.SetInt(SoundEnabledKey, soundEnabled ? 1 : 0);
        PlayerPrefs.Save();
        ApplySoundState();
    }

    private void ApplySoundState()
    {
        AudioListener.volume = soundEnabled ? 1f : 0f;
        if (mutedMark != null)
            mutedMark.SetActive(!soundEnabled);
    }

    private static bool LeftMousePressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }
}
