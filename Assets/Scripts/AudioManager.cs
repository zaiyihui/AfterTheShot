using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public AudioClip gunSound;
    public AudioClip hitSound;
    public AudioClip deathSound;
    public AudioClip lootSound;
    public AudioClip healSound;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void PlaySound(AudioClip clip)
    {
        if (clip == null)
        {
            return;
        }

        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogWarning("Cannot play sound because there is no MainCamera.", this);
            return;
        }

        AudioSource.PlayClipAtPoint(clip, mainCamera.transform.position);
    }
}
