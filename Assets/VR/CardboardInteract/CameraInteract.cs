using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum InteractMode
{
    None = 0,
    Dwell,
    Twist,
    Press, //added
    Hold, //added
    TwistHold // look at it, tilt the head past twistHoldAngle and keep it there until the circle fills
}

public class CameraInteract : MonoBehaviour
{
    [SerializeField] InteractMode defaultInteractionMode = InteractMode.Twist;
    [SerializeField] float defaultDwellTimer = 1.5f;
    [SerializeField] float defaultTwistMultiplier = 6f;
    [SerializeField] float maxInteractDistance = 30f;
    [SerializeField] float playerHeight = 1.7f;
    [SerializeField] LayerMask interactLayer = ~0;
    [SerializeField] GameObject dwellCircle;
    [SerializeField] GameObject twistCrosshair;
    [SerializeField] GameObject reticle;
    [SerializeField] Material otherCrosshair;
    [SerializeField] Transform player;
    [Header("Twist & hold (buttons)")]
    [Tooltip("Head roll (degrees, either side) needed to start filling the circle.")]
    [SerializeField] float twistHoldAngle = 15f;
    [Tooltip("Seconds the tilt must be held until the button fires.")]
    [SerializeField] float twistHoldTime = 1f;
    [Tooltip("After a button fired, the head must come back below this roll before another one can fire.")]
    [SerializeField] float twistHoldResetAngle = 10f;
    float holdStart = -1f;
    bool holdArmed = true;
    static CameraInteract instance;
    public static Interactive selected = null;
    static RaycastHit hit;
    InteractMode lastMode = InteractMode.Twist;
    public static float dwellTimer = 1.5f;
    public static float twistMultiplier = 6f;
    float timer = 0;
    float startAngle = 0;
    int twistVisual = 0;
    bool rollReset = true;

    public static RaycastHit GetLatestHit() { return hit; }
    public static Transform GetPlayerTransform()
    {
        return instance.player ? instance.player : Camera.main.transform.parent;
    }
    public static float GetPlayerHeight() {  return instance.playerHeight; }

    private void Start()
    {
        instance = this;
    }

    void Update()
    {
        Interactive previousSelected = selected;
        InteractMode previousMode = lastMode;

        if (Physics.Raycast(transform.position, transform.forward, out hit, maxInteractDistance, interactLayer) && hit.transform.GetComponent<Interactive>())
        {
            if (!selected || hit.transform.gameObject != selected.gameObject)
            {
                // Tells the object the gaze just left (e.g. a button stops its highlight).
                if (selected) selected.SendMessage("GazeExit", SendMessageOptions.DontRequireReceiver);
                selected = hit.transform.GetComponent<Interactive>();
                lastMode = selected.interactModeOverride;
                dwellTimer = selected.dwellTimerOverride;
                twistMultiplier = selected.twistMultiplierOverride;
                if(lastMode == InteractMode.None)
                    lastMode = defaultInteractionMode;
                if(dwellTimer <= 0)
                    dwellTimer = defaultDwellTimer;
                if(twistMultiplier <= 0)
                    twistMultiplier = defaultTwistMultiplier;
                timer = Time.time;
                holdStart = -1f;
                // Tells the newly looked-at object (e.g. a button plays its hover click).
                selected.SendMessage("GazeEnter", SendMessageOptions.DontRequireReceiver);
                startAngle = transform.rotation.eulerAngles.z > 180 ? transform.rotation.eulerAngles.z - 360 : transform.rotation.eulerAngles.z;
            }
        }
        else if (selected)
        {
            selected.SendMessage("GazeExit", SendMessageOptions.DontRequireReceiver);
            selected = null;
        }

        reticle.SetActive(selected && lastMode == InteractMode.Dwell);

        dwellCircle.SetActive(selected && lastMode == InteractMode.Dwell && Time.time - timer < dwellTimer);
        if(selected && lastMode == InteractMode.Dwell)
        {
            if(Time.time-timer > dwellTimer && timer > 0)
            {
                selected.SendMessage("Interact");
                timer = 0;
            }
            dwellCircle.GetComponent<Renderer>().sharedMaterial.SetFloat("_Cutoff", Mathf.Clamp(1.3f - (Time.time - timer) / dwellTimer * 1.3f, 0.0f, 1.0f));
        }

        // Twist & hold: just looking does nothing. Tilt the head (either side) past
        // twistHoldAngle and keep it there - the circle fills over twistHoldTime and then the
        // object fires. Straightening the head early empties the circle. After firing, the
        // head has to come back level (below twistHoldResetAngle) before anything fires again,
        // so one tilt can never trigger two buttons in a row.
        {
            float roll = transform.rotation.eulerAngles.z;
            roll = Mathf.Abs(roll > 180 ? roll - 360 : roll);
            if (roll < twistHoldResetAngle) holdArmed = true;

            bool filling = selected && lastMode == InteractMode.TwistHold && holdArmed && roll >= twistHoldAngle;
            if (!filling) holdStart = -1f;
            else
            {
                if (holdStart < 0f) holdStart = Time.time;
                float progress = (Time.time - holdStart) / Mathf.Max(twistHoldTime, 0.01f);
                if (progress >= 1f)
                {
                    selected.SendMessage("Interact");
                    holdArmed = false;
                    holdStart = -1f;
                    filling = false;
                }
                else
                {
                    dwellCircle.GetComponent<Renderer>().sharedMaterial.SetFloat("_Cutoff", Mathf.Clamp(1.3f - progress * 1.3f, 0.0f, 1.0f));
                }
            }
            if (selected && lastMode == InteractMode.TwistHold) dwellCircle.SetActive(filling);
        }

        dwellCircle.GetComponent<Renderer>().sharedMaterial.SetTextureOffset("_MainTex", Vector2.up * 0.27f);
        dwellCircle.GetComponent<Renderer>().sharedMaterial.SetTextureScale("_MainTex", Vector2.one);

        twistCrosshair.SetActive(selected && (lastMode == InteractMode.Twist || lastMode == InteractMode.TwistHold) && twistVisual == 0);

        // Twist & hold uses the same twist crosshair, so the player sees the button wants a
        // head tilt: the cross turns with the head and is fully turned at twistHoldAngle
        // (when the circle starts filling). Green = ready, red = straighten the head first.
        if (selected && lastMode == InteractMode.TwistHold)
        {
            float signedRoll = transform.rotation.eulerAngles.z;
            signedRoll = signedRoll > 180 ? signedRoll - 360 : signedRoll;
            Vector3 crosshairEuler = new Vector3(Mathf.Clamp(signedRoll / Mathf.Max(twistHoldAngle, 1f) * 45f, -45f, 45f), -90, 90);
            twistCrosshair.transform.GetChild(0).localRotation = Quaternion.Euler(crosshairEuler);
            otherCrosshair.color = holdArmed ? Color.green : Color.red;
        }

        if(lastMode == InteractMode.Twist)
        {
            Quaternion straightRot = Quaternion.LookRotation(transform.forward, Vector3.left);
            Vector3 crosshairEuler = new Vector3(0, -90, 90);
            crosshairEuler.x = transform.rotation.eulerAngles.z;
            crosshairEuler.x = crosshairEuler.x > 180 ? crosshairEuler.x-360 : crosshairEuler.x;

            // Continuous value while gazing (e.g. twist-to-resize): the absolute head roll in
            // degrees (0 = level), sent every frame regardless of the discrete ±45 deg gesture below.
            if (selected)
                selected.SendMessage("TwistUpdate", crosshairEuler.x, SendMessageOptions.DontRequireReceiver);

            float angdiff = (crosshairEuler.x-startAngle)*twistMultiplier;
            crosshairEuler.x = Mathf.Clamp(angdiff, -45f, 45f);

            otherCrosshair.color = rollReset ? Color.green : Color.red;

            if(angdiff < 0 && selected)
            {
                dwellCircle.GetComponent<Renderer>().sharedMaterial.SetTextureOffset("_MainTex", Vector2.up * 0.72f);
                dwellCircle.GetComponent<Renderer>().sharedMaterial.SetTextureScale("_MainTex", new Vector2(1, -1));
            }

            if (Mathf.Abs(angdiff) > 5f && selected)
            {
                dwellCircle.SetActive(twistVisual == 1 && rollReset);
                dwellCircle.GetComponent<Renderer>().sharedMaterial.SetFloat("_Cutoff", 1f - (Mathf.Abs(angdiff)-5) / 40f);
            }

            twistCrosshair.transform.GetChild(0).localRotation = Quaternion.Euler(crosshairEuler);
            if ((angdiff <= -45f || angdiff >= 45f) && rollReset && selected)
            {
                selected.SendMessage("Interact");
                timer = 0;
                rollReset = false;
            }
            if (angdiff > -30f && angdiff < 30f)
                rollReset = true;
        }

        // Gaze left a Twist object (moved to another object or to nothing): tell it to stop.
        if (previousSelected != selected && previousSelected != null && previousMode == InteractMode.Twist)
            previousSelected.SendMessage("TwistEnd", SendMessageOptions.DontRequireReceiver);
    }
}
