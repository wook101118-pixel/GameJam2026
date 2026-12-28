using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using static Define;

public class UI_Joystick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, ICanvasRaycastFilter
{
	[SerializeField]
	private GameObject _background;

	[SerializeField]
	private GameObject _cursor;

	private float _radius;
	private Vector2 _touchPos;
	private RTSController _rtsController;

	public void Start()
	{
		_rtsController = FindAnyObjectByType<RTSController>();
		_radius = _background.GetComponent<RectTransform>().sizeDelta.y / 3;
	}

	public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
	{
		// RTS 드래그 중에는 조이스틱의 전체 화면 Blocker가 입력을 가로채지 않도록 한다.
		return !_rtsController || !_rtsController.isActiveAndEnabled;
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		_background.transform.position = eventData.position;
		_cursor.transform.position = eventData.position;
		_touchPos = eventData.position;

		//Debug.Log("OnPointerDown");
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		_cursor.transform.position = _touchPos;

		GameManager.Instance.JoystickDir = Vector2.zero;

		//Debug.Log("OnPointerUp");
	}

	public void OnDrag(PointerEventData eventData)
	{
		Vector2 touchDir = (eventData.position - _touchPos);

		float moveDist = Mathf.Min(touchDir.magnitude, _radius);
		Vector2 moveDir = touchDir.normalized;
		Vector2 newPosition = _touchPos + moveDir * moveDist;
		_cursor.transform.position = newPosition;

		GameManager.Instance.JoystickDir = moveDir;

		//Debug.Log("OnDrag");
	}
}
