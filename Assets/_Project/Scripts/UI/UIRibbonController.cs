using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the right-side HUD tab ribbon:
/// - Clicking INV / GEAR / SKILLS shows only that panel.
/// - Hotkeys:
///   1 = Inventory, 2 = Equipment, 3 = Skills.
/// Attach this to Panel_HUD_Right.
/// </summary>
public class UIRibbonController : MonoBehaviour
{
    [Header("Tab Buttons")]
    public Button inventoryButton;
    public Button equipmentButton;
    public Button skillsButton;

    [Header("Panels")]
    public GameObject inventoryPanel;
    public GameObject equipmentPanel;
    public GameObject skillsPanel;

    private void Awake()
    {
        // Hook up button clicks
        if (inventoryButton != null)
            inventoryButton.onClick.AddListener(() => ShowPanel(inventoryPanel));

        if (equipmentButton != null)
            equipmentButton.onClick.AddListener(() => ShowPanel(equipmentPanel));

        if (skillsButton != null)
            skillsButton.onClick.AddListener(() => ShowPanel(skillsPanel));
    }

    private void Start()
    {
        // Default to Inventory open
        ShowPanel(inventoryPanel);
    }

    private void Update()
    {
        // Simple hotkeys: 1/2/3
        if (Input.GetKeyDown(KeyCode.Alpha1))
            ShowPanel(inventoryPanel);
        else if (Input.GetKeyDown(KeyCode.Alpha2))
            ShowPanel(equipmentPanel);
        else if (Input.GetKeyDown(KeyCode.Alpha3))
            ShowPanel(skillsPanel);
    }

    private void ShowPanel(GameObject panelToShow)
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(panelToShow == inventoryPanel);

        if (equipmentPanel != null)
            equipmentPanel.SetActive(panelToShow == equipmentPanel);

        if (skillsPanel != null)
            skillsPanel.SetActive(panelToShow == skillsPanel);
    }
}
