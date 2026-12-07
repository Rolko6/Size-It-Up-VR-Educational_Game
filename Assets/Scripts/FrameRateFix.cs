using UnityEngine;

public static class FrameRateFix

{

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]

    private static void Init()

    {
        QualitySettings.vSyncCount = 0;

        int maxHz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);

        if (maxHz <= 0) maxHz = 120;

        Application.targetFrameRate = maxHz;

    }

}