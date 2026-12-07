using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.MiniProjects.C
{
    // Mini project 4.C.2：按 C 切換鏡頭
    // 俯瞰全場 (36 個小孩都在畫面內) ↔ 第三人稱跟著玩家
    public class OverviewCameraToggle : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera _overviewCamera;  // 俯瞰鏡頭 (Priority 要比 PlayerCamera 高)
        [SerializeField] private bool _startInOverview = true;       // 一開始就用俯瞰

        private bool _overview;

        private void Start()
        {
            SetOverview(_startInOverview);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.cKey.wasPressedThisFrame)
                SetOverview(!_overview);
        }

        private void SetOverview(bool on)
        {
            _overview = on;
            _overviewCamera.gameObject.SetActive(_overview);
            Debug.Log($"[Camera] {(on ? "俯瞰全場" : "第三人稱")}");
        }
    }
}