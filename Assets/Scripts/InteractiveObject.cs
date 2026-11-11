using UnityEngine;

public class InteractiveObject : Interactive
{
    public new void Interact()
    {
        transform.Rotate(20f, 20f, 20f);
    }
}
