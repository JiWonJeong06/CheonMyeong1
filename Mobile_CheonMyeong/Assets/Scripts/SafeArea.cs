using UnityEngine;

/// <summary>
/// 이 오브젝트의 RectTransform을 폰의 안전 영역(Screen.safeArea) 안에 맞춘다.
/// 노치·카메라 구멍·제스처 바 밑에 UI가 가려지지 않게, Canvas 바로 아래 "SafeArea" 오브젝트에 붙여 쓴다.
/// 화면 크기나 방향이 바뀌면(폴더블 펼침 등) 다시 맞춘다.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    RectTransform _rect;
    Rect _lastSafeArea;
    Vector2Int _lastScreenSize;

    void OnEnable()
    {
        _rect = GetComponent<RectTransform>();
        Apply();
    }

    void Update()
    {
        if (Screen.safeArea != _lastSafeArea || Screen.width != _lastScreenSize.x || Screen.height != _lastScreenSize.y)
            Apply();
    }

    void Apply()
    {
        _lastSafeArea = Screen.safeArea;
        _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

        if (Screen.width <= 0 || Screen.height <= 0)
            return;

        Vector2 min = _lastSafeArea.position;
        Vector2 max = _lastSafeArea.position + _lastSafeArea.size;
        min.x /= Screen.width;
        min.y /= Screen.height;
        max.x /= Screen.width;
        max.y /= Screen.height;

        _rect.anchorMin = min;
        _rect.anchorMax = max;
        _rect.offsetMin = Vector2.zero;
        _rect.offsetMax = Vector2.zero;
    }
}
