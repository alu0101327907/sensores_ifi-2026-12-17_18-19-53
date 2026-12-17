using UnityEngine;

/// <summary>Sigue al personaje sin girar con él, para que se vea hacia dónde mira.</summary>
public class FollowCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 4f, -6f);

    void LateUpdate()
    {
        if (target != null) transform.position = target.position + offset;
    }
}
