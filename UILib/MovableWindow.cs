using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UILib;

// HS1 fix build: trimmed copy of UILib's MovableWindow. Only the window dragging is kept; camera
// blocking is done by MoveController itself (see Hs1Patches), so nothing here touches the camera.
public class MovableWindow : UIBehaviour, IPointerDownHandler, IEventSystemHandler, IDragHandler, IPointerUpHandler
{
	private Vector2 _cachedDragPosition;

	private Vector2 _cachedMousePosition;

	private bool _pointerDownCalled = false;

	public RectTransform toDrag;

	public event Action<PointerEventData> onPointerDown;

	public event Action<PointerEventData> onDrag;

	public event Action<PointerEventData> onPointerUp;

	public void OnPointerDown(PointerEventData eventData)
	{
		_pointerDownCalled = true;
		_cachedDragPosition = (Vector2)((Transform)toDrag).position;
		_cachedMousePosition = (Vector2)Input.mousePosition;
		onPointerDown?.Invoke(eventData);
	}

	public void OnDrag(PointerEventData eventData)
	{
		if (_pointerDownCalled)
		{
			((Transform)toDrag).position = (Vector3)(_cachedDragPosition + ((Vector2)Input.mousePosition - _cachedMousePosition));
			onDrag?.Invoke(eventData);
		}
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		if (_pointerDownCalled)
		{
			_pointerDownCalled = false;
			onPointerUp?.Invoke(eventData);
		}
	}
}
