using UnityEngine;

public class SkyBoxManager : MonoBehaviour
{

    public float SkySpeed;

    // Update is called once per frame
    void Update()
    {
        RenderSettings.skybox.SetFloat("_Rotation", Time.time * SkySpeed);
    }
}
