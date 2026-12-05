using TMPro;
using UnityEngine;

public class FrameRateSetup : MonoBehaviour
{
    void Awake()
    {
        QualitySettings.vSyncCount = 0;      // na mobile musí byť 0, inak sa targetFrameRate ignoruje
        Application.targetFrameRate = 120;    // alebo 120
    }

}
