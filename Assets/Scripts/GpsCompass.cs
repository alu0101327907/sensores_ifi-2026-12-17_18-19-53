using System.Collections;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

/// <summary>Pide el permiso de ubicación y arranca el GPS y la brújula.</summary>
public static class GpsCompass
{
    public static IEnumerator StartServices()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            Permission.RequestUserPermission(Permission.FineLocation);
            float limit = Time.realtimeSinceStartup + 30f;
            while (!Permission.HasUserAuthorizedPermission(Permission.FineLocation)
                   && Time.realtimeSinceStartup < limit)
                yield return null;
        }
#endif
        if (Input.location.status == LocationServiceStatus.Stopped
            || Input.location.status == LocationServiceStatus.Failed)
            Input.location.Start(5f, 1f); // precisión 5 m, actualiza cada 1 m
        Input.compass.enabled = true;
        yield break;
    }
}
