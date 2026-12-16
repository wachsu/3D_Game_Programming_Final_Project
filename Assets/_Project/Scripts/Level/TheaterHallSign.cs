using TMPro;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 影廳門口燈箱：只顯示影廳編號，用亮／暗表示該廳是否正在放映。
    /// 跟該廳的 <see cref="TheaterShowCycle"/> 連動（IsDark＝廳內熄燈＝放映中）。
    /// </summary>
    public class TheaterHallSign : MonoBehaviour
    {
        [SerializeField] private TheaterShowCycle showCycle;
        [SerializeField] private int hallNumber = 1;
        [Tooltip("勾選：放映中燈箱亮、沒放映時暗。取消勾選則相反。")]
        [SerializeField] private bool litWhileShowing = true;

        [Header("Parts")]
        [SerializeField] private TMP_Text numberLabel;
        [SerializeField] private Renderer face;
        [SerializeField] private Light glow;

        [Header("Look")]
        [SerializeField] private Material litMaterial;
        [SerializeField] private Material dimMaterial;
        [SerializeField] private Color litNumberColor = new Color(0.1f, 0.1f, 0.12f);
        [SerializeField] private Color dimNumberColor = new Color(0.35f, 0.33f, 0.3f);

        private bool _hasState;
        private bool _lastLit;

        public int HallNumber => hallNumber;
        public bool IsShowing => showCycle != null && showCycle.IsDark;

        private void Awake() => ApplyLabel();

        private void Update()
        {
            bool lit = IsShowing == litWhileShowing;
            if (_hasState && lit == _lastLit) return;
            _hasState = true;
            _lastLit = lit;
            ApplyLit(lit);
        }

        /// <summary>由編輯器建置工具呼叫。</summary>
        public void Configure(TheaterShowCycle cycle, int number)
        {
            showCycle = cycle;
            hallNumber = number;
            ApplyLabel();
            ApplyLit(!litWhileShowing); // 編輯模式下 IsDark＝false，顯示「沒放映」的樣子
        }

        [ContextMenu("Apply Label")]
        public void ApplyLabel()
        {
            if (numberLabel != null) numberLabel.text = hallNumber.ToString();
        }

        private void ApplyLit(bool lit)
        {
            var mat = lit ? litMaterial : dimMaterial;
            if (face != null && mat != null) face.sharedMaterial = mat;
            if (numberLabel != null) numberLabel.color = lit ? litNumberColor : dimNumberColor;
            if (glow != null) glow.enabled = lit;
        }
    }
}
