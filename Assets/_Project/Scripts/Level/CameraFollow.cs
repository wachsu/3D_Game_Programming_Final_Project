
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 第三人稱環繞鏡頭：以玩家的頭為中心，滑鼠左右 (yaw)、上下 (pitch) 繞著頭轉，滾輪拉近拉遠，C 切換第一人稱。
/// 這裡只決定「沒有障礙物時」的鏡頭位置；撞到牆的處理在 CameraObstacleAvoidance。
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public Transform player;
    public GameObject characterModel;

    public float distance = 8f;
    public float minDistance = 3f;
    public float maxDistance = 12f;
    public float zoomSpeed = 0.1f;

    [Tooltip("鏡頭往右偏多少公尺。0 = 玩家的頭固定在畫面正中間")]
    public float shoulderOffset = 1.5f;

    [Tooltip("環繞中心在頭頂 (CharacterController 的頂端) 下方多少公尺")]
    public float headTopOffset = 0.1f;

    [Tooltip("滑鼠上下能轉到的角度：負的 = 從下往上看，正的 = 從上往下看")]
    public float minPitch = -10f;
    public float maxPitch = 25f;

    private bool isFirstPerson = false;

    public float mouseSensitivity = 0.15f;

    private const float StartPitch = 10f;

    private float yaw = 0f;
    private float pitch = StartPitch;

    private Transform controllerOwner;
    private CharacterController controller;

    public bool IsFirstPerson => isFirstPerson;
    public float Pitch => pitch;

    /// <summary>環繞中心：玩家的頭。用碰撞膠囊的頂端算，所以改玩家身高時會自動跟著變。</summary>
    public Vector3 Pivot
    {
        get
        {
            if (controllerOwner != player)
            {
                controllerOwner = player;
                controller = player.GetComponent<CharacterController>();
            }
            if (controller == null)
                return player.position + Vector3.up * 1.5f;

            Vector3 headTop = player.TransformPoint(controller.center + Vector3.up * (controller.height * 0.5f));
            return headTop + Vector3.down * headTopOffset;
        }
    }

    /// <summary>鏡頭的旋轉。extraPitch = 為了避開障礙物，額外往上抬幾度。</summary>
    public Quaternion OrbitRotation(float extraPitch = 0f) => Quaternion.Euler(pitch + extraPitch, yaw, 0f);

    /// <summary>沒有障礙物時，鏡頭相對於頭的位置 (還沒旋轉)：在頭的正後方 distance 公尺。</summary>
    public Vector3 CameraOffset => new Vector3(shoulderOffset, 0f, -distance);

    void OnEnable()
    {
        Game.Core.GameEvents.LevelStarted += OnLevelStarted;
    }

    void OnDisable()
    {
        Game.Core.GameEvents.LevelStarted -= OnLevelStarted;
    }

    // 每關開始時玩家已經傳送到出生點：鏡頭轉到玩家背後，跟玩家看同一個方向 (電梯門)
    void OnLevelStarted(int level)
    {
        if (player == null)
            return;
        yaw = player.eulerAngles.y;
        pitch = StartPitch;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // 正式遊戲（有 GameManager）時 Esc 交給暫停選單處理；單獨的 Demo 場景才直接離開。
        if (Game.Core.GameManager.Instance == null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            return;
        }
    }

    void LateUpdate()
    {
        if (player == null || Mouse.current == null || Time.timeScale == 0f)
            return;   // 暫停時不轉動鏡頭

        if (Keyboard.current.cKey.wasPressedThisFrame)
        {
            isFirstPerson = !isFirstPerson;

            if (characterModel != null)
            {
                characterModel.SetActive(!isFirstPerson);
            }
        }

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        yaw += mouseDelta.x * mouseSensitivity;
        pitch -= mouseDelta.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        Quaternion rotation = OrbitRotation();

        if (isFirstPerson)
        {
            transform.position = Pivot;
            transform.rotation = rotation;
        }
        else
        {
            float scroll = Mouse.current.scroll.ReadValue().y;

            distance -= scroll * zoomSpeed;
            distance = Mathf.Clamp(
                distance,
                minDistance,
                maxDistance
            );

            // 環繞：把「頭後方 distance 公尺」這個向量旋轉，再加到頭的位置上
            // 位置和朝向用同一個 rotation，所以鏡頭永遠正對著頭
            transform.position = Pivot + rotation * CameraOffset;
            transform.rotation = rotation;
        }
    }
}
