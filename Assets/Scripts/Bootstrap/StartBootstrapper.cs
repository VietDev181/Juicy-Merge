using UnityEngine;

public class StartBootstrapper : MonoBehaviour
{
    [SerializeField] private AudioService audioServiceMono;
    IAudioService audioService;

    private void Awake()
    {
        audioService = audioServiceMono;
        audioService.PlayMainMenuBGM();
    }
}