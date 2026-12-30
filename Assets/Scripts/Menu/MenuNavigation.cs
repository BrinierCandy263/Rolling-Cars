using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// MenuNavigation script // Lets a menu be used with keyboard or gamepad:
/// selects the first button and maps Cancel (Escape) to the back button
/// </summary>
public sealed class MenuNavigation : MonoBehaviour
{
    [SerializeField] private Selectable firstSelected;
    [SerializeField] private Button cancelButton;

    private int _openedFrame;

    private void Start()
    {
        _openedFrame = Time.frameCount;
        SelectFirst();
    }

    private void Update()
    {
        if (EventSystem.current == null) return;

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        bool nothingSelected = selected == null || !selected.activeInHierarchy;
        if (nothingSelected && (Input.GetAxisRaw("Horizontal") != 0 || Input.GetAxisRaw("Vertical") != 0)) SelectFirst();

        if (cancelButton == null || !cancelButton.isActiveAndEnabled || Time.frameCount == _openedFrame) return;

        //Escape closes an open dropdown first, "Dropdown List" is the name Unity gives it
        if (Input.GetButtonDown("Cancel") && GameObject.Find("Dropdown List") == null) cancelButton.onClick.Invoke();
    }

    private void SelectFirst()
    {
        if (EventSystem.current != null && firstSelected != null) EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
    }
}
