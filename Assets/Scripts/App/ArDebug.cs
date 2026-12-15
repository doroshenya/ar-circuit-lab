using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class ArDebug : MonoBehaviour
{
    private ARPlaneManager planes;
    private GUIStyle style;

    private void OnGUI()
    {
        if (planes == null) planes = FindFirstObjectByType<ARPlaneManager>(FindObjectsInactive.Include);
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontSize = 36;
            style.normal.textColor = Color.yellow;
        }
        int n = (planes != null && planes.enabled) ? planes.trackables.count : -1;
        string t = "state: " + ARSession.state + "\nnotTracking: " + ARSession.notTrackingReason + "\nplanes: " + n;
        GUI.Label(new Rect(20, Screen.height * 0.12f, Screen.width - 40, 300), t, style);
    }
}