using UnityEngine;

public class ParameterDisplay : MonoBehaviour
{
    [Header("References")]
    public WaypointManager waypointManager;
    public AvatarController avatarController;

    [Header("Display Settings")]
    public bool showOnScreenDisplay = true;
    public float displayDuration = 3f; // How long to show parameter changes

    private string displayText = "";
    private float displayTimer = 0f;

    void Update()
    {
        if (displayTimer > 0)
        {
            displayTimer -= Time.deltaTime;
        }

        // Show parameters when specific keys are pressed
        if (Input.GetKeyDown(KeyCode.P))
        {
            ShowCurrentParameters();
        }
    }

    void OnGUI()
    {
        if (!showOnScreenDisplay) return;

        // Always show current parameters in top-left corner
        GUI.color = Color.white;
        string currentParams = "";

        if (waypointManager != null)
        {
            currentParams += $"Speed: {waypointManager.avatarMoveSpeed:F1} units/sec\n";
        }

        if (avatarController != null)
        {
            currentParams += $"Status: {(avatarController.IsMoving ? "Moving" : "Stopped")}";
        }

        GUI.Label(new Rect(10, 10, 300, 80), currentParams);

        // Show temporary parameter change notifications
        if (displayTimer > 0 && !string.IsNullOrEmpty(displayText))
        {
            GUI.color = Color.yellow;
            GUI.Label(new Rect(10, 100, 400, 50), displayText);
        }

        // Show controls help
        GUI.color = Color.gray;
        string controlsHelp = "Controls:\nS - Start/Stop\nP - Show Parameters\n↑↓ - Speed\n←→ - Wait Time\nRight Thumbstick - Adjust Parameters";
        GUI.Label(new Rect(10, Screen.height - 120, 300, 120), controlsHelp);
    }

    public void ShowParameterChange(string message)
    {
        displayText = message;
        displayTimer = displayDuration;
    }

    void ShowCurrentParameters()
    {
        if (waypointManager != null)
        {
            Debug.Log($"=== AVATAR PARAMETERS ===");
            Debug.Log($"Movement Speed: {waypointManager.avatarMoveSpeed:F1} units per second");
            Debug.Log($"Status: {(avatarController?.IsMoving == true ? "Currently Moving" : "Stopped")}");
        }
    }
}