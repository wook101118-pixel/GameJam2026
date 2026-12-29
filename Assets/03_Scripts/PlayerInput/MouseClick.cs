using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RTSController))]
public class MouseClick : MonoBehaviour
{
    private List<RaycastResult> uiHits;
    private RTSController rtsController;
    private ChamberBuilder builder;
    private Camera mainCamera;
    private int layerUnit;
    private int layerGround;
    private int layerHexagon;

    private void Awake()
    {
        uiHits        = new List<RaycastResult>();
        rtsController = GetComponent<RTSController>();
        builder       = GetComponent<ChamberBuilder>();
        mainCamera    = Camera.main;
        layerUnit     = LayerMask.GetMask("Unit");
        layerGround   = LayerMask.GetMask("Ground");
        layerHexagon  = LayerMask.GetMask("Hexagon");
    }

    private void OnEnable()
    {
        if (rtsController.Input)
            rtsController.Input.RightButtonDown += OnRightClick;
    }

    private void OnDisable()
    {
        if (rtsController.Input)
            rtsController.Input.RightButtonDown -= OnRightClick;
    }

    public bool IsOverUI(Vector2 point)
    {
        var system = EventSystem.current;

        if (!system) return false;

        var pointer = new PointerEventData(system) 
        { 
            position = point
        };

        system.RaycastAll(pointer, uiHits);

        foreach (var hit in uiHits)
        {
            if (hit.module is GraphicRaycaster) return true;
        }

        return false;
    }

    public void OnLeftClick(Vector2 point)
    {
        if (!isActiveAndEnabled || !mainCamera || IsOverUI(point)) return;

        if (builder && builder.IsPlacing)
        {
            builder.PlaceAt(point);
            return;
        }

        bool shift = rtsController.Input.ShiftPressed;
        bool selectUnit = rtsController.CurrentMode == SelectionMode.Unit;
        Ray ray = mainCamera.ScreenPointToRay(point);
        if (!Physics.Raycast(ray, out var hit, Mathf.Infinity, selectUnit ? layerUnit : layerHexagon))
        {
            if (!shift) rtsController.DeselectAll();
            return;
        }

        if (selectUnit)
        {
            var unit = hit.collider.GetComponentInParent<UnitController>();
            if (!unit || !unit.isActiveAndEnabled) return;

            if (rtsController.Input.CtrlPressed) rtsController.SelectSingleUnit(unit);
            else if (shift) rtsController.ShiftClickSelectUnit(unit);
            else rtsController.ClickSelectUnit(unit);
        }
        else
        {
            var hexagon = hit.collider.GetComponentInParent<HexTile>();
            if (!hexagon || !hexagon.isActiveAndEnabled) return;

            if (shift) rtsController.ShiftClickSelectHexagon(hexagon);
            else       rtsController.ClickSelectHexagon(hexagon);
        }
    }

    private void OnRightClick(Vector2 point)
    {
        if (IsOverUI(point)) return;

        if (builder && builder.IsPlacing)
        {
            builder.StopPlacing();
            return;
        }

        if (rtsController.CurrentMode == SelectionMode.Hexagon)
        {
            rtsController.InteractSelectedHexagons();
            return;
        }

        if (mainCamera && Physics.Raycast(mainCamera.ScreenPointToRay(point), out var hit, Mathf.Infinity, layerGround))
            rtsController.MoveSelectedUnits(hit.point);
    }
}
