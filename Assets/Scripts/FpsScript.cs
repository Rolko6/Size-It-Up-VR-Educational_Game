using TMPro;
using UnityEngine;

public class FrameRateSetup : MonoBehaviour
{
    void Awake()
    {
        QualitySettings.vSyncCount = 0;      // na mobile musí byť 0, inak sa targetFrameRate ignoruje
        // 60 = every frame stays exactly 2 refreshes on the phone's 120 Hz display (even motion).
        // 120 was uneven on the phone: frames alternated between 8.3 and 16.7 ms (~75 FPS).
        Application.targetFrameRate = 60;
    }

}
