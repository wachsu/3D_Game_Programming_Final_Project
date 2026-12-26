using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 小地圖：正上方正交攝影機畫到 RenderTexture，再顯示在圓形 RawImage 裡；
    /// 玩家固定在中心（北方朝上），玩家箭頭跟著朝向轉，NPC 以彩色圓點標示，
    /// 超出範圍的 NPC 會貼在圓邊緣指出方向。
    /// 廁所 (Tag = Restroom) 以「WC」圖示標示，超出範圍一樣貼在圓邊緣。
    /// </summary>
    public class MinimapView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RawImage _mapImage;
        [SerializeField] private RectTransform _markerLayer;     // 和 _mapImage 同大小、同中心
        [SerializeField] private Sprite _dotSprite;

        [Header("Camera")]
        [SerializeField] private float _orthoSize = 14f;          // 半徑（公尺）
        [SerializeField] private float _cameraHeight = 25f;       // 攝影機在玩家上方多高
        [SerializeField] private float _farClip = 32f;            // 越小越不會看到上層樓
        [SerializeField] private int _textureSize = 512;

        [Header("Markers")]
        [SerializeField] private float _npcMarkerSize = 16f;
        [SerializeField] private float _playerMarkerSize = 22f;
        [SerializeField] private float _restroomMarkerSize = 34f;
        [SerializeField] private float _sameFloorHeight = 8f;     // 廁所和玩家高度差在這以內才算同一層

        private Camera _camera;
        private RenderTexture _texture;
        private Transform _player;
        private RectTransform _playerMarker;
        private RectTransform _playerFacing;
        private Image _restroomMarker;
        private Transform _restroom;
        private float _nextRestroomScan;
        private readonly List<IRescueTarget> _targets = new List<IRescueTarget>();
        private readonly List<Image> _markers = new List<Image>();

        private void Awake()
        {
            _texture = new RenderTexture(_textureSize, _textureSize, 16) { name = "MinimapRT", antiAliasing = 4, filterMode = FilterMode.Bilinear };
            _mapImage.texture = _texture;

            var camGo = new GameObject("MinimapCamera");
            camGo.transform.SetParent(transform, false);
            _camera = camGo.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = _orthoSize;
            _camera.farClipPlane = _farClip;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.08f, 0.10f, 0.14f, 1f);
            _camera.targetTexture = _texture;
            _camera.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
            camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            Restyle();
            CreateRestroomMarker();    // 先建立，NPC 圓點和玩家才會疊在上面
            CreatePlayerMarker();
        }

        // Smooth circular frame: dark disc + shadow behind, crisp gold ring over the mask edge, compass N, soft vignette.
        private void Restyle()
        {
            var baseImg = GetComponent<Image>();
            if (baseImg != null)
            {
                baseImg.sprite = RuntimeUi.CircleHi;
                baseImg.color = new Color(0.04f, 0.06f, 0.1f, 1f);
                var sh = gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
                sh.effectDistance = new Vector2(0f, -6f);
            }

            var mask = _mapImage.transform.parent != null ? _mapImage.transform.parent.GetComponent<Mask>() : null;
            if (mask != null)
            {
                var maskImg = mask.GetComponent<Image>();
                if (maskImg != null) maskImg.sprite = RuntimeUi.CircleHi;
            }

            _mapImage.color = new Color(0.92f, 0.95f, 1f, 1f);
            var maskRt = (RectTransform)_mapImage.transform.parent;

            // vignette: ring-shaped fade near the edge, inside the mask
            var vig = RuntimeUi.Box("Vignette", maskRt, new Color(0f, 0.02f, 0.06f, 0.0f), false);
            vig.sprite = RuntimeUi.RingOutline;
            vig.color = new Color(0f, 0.02f, 0.06f, 0.55f);
            RuntimeUi.Stretch(vig.rectTransform, -4f);
            vig.transform.SetSiblingIndex(1);   // under the markers

            var frame = RuntimeUi.Box("Frame", transform, new Color(1f, 0.76f, 0.25f), false);
            frame.sprite = RuntimeUi.RingOutline;
            RuntimeUi.Stretch(frame.rectTransform);

            var north = RuntimeUi.Box("NorthBadge", transform, new Color(0.04f, 0.06f, 0.1f, 0.95f));
            north.sprite = RuntimeUi.Circle; north.type = Image.Type.Simple;
            RuntimeUi.Anchor(north.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(34f, 34f), new Vector2(0.5f, 0.5f));
            var n = RuntimeUi.Label("N", north.transform, "N", 22, new Color(1f, 0.76f, 0.25f), TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
            RuntimeUi.Stretch(n.rectTransform);
        }

        private void OnDestroy()
        {
            if (_texture != null) _texture.Release();
        }

        public void SetTargets(IReadOnlyList<IRescueTarget> targets)
        {
            _targets.Clear();
            _targets.AddRange(targets);

            foreach (var m in _markers)
                if (m != null) Destroy(m.gameObject);
            _markers.Clear();

            foreach (var t in _targets)
            {
                var go = new GameObject("Marker_" + t.Id, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_markerLayer, false);
                var img = go.GetComponent<Image>();
                img.sprite = _dotSprite;
                img.raycastTarget = false;
                img.rectTransform.sizeDelta = Vector2.one * _npcMarkerSize;
                _markers.Add(img);
            }
            _playerMarker.SetAsLastSibling();
        }

        private void LateUpdate()
        {
            if (_player == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _player = p.transform;
                else return;
            }

            Vector3 pp = _player.position;
            _camera.transform.position = new Vector3(pp.x, pp.y + _cameraHeight, pp.z);

            // 玩家朝向箭頭
            float yaw = _player.eulerAngles.y;
            _playerFacing.localRotation = Quaternion.Euler(0f, 0f, -yaw);

            float radius = _markerLayer.rect.width * 0.5f;
            float pixelsPerMeter = radius / _orthoSize;
            UpdateRestroomMarker(pp, radius, pixelsPerMeter);
            for (int i = 0; i < _targets.Count && i < _markers.Count; i++)
            {
                var t = _targets[i];
                var marker = _markers[i];
                if (t == null || t.Transform == null || marker == null) continue;

                Vector3 d = t.Transform.position - pp;
                Vector2 pos = new Vector2(d.x, d.z) * pixelsPerMeter;
                float maxLen = radius - _npcMarkerSize * 0.5f;
                bool outside = pos.magnitude > maxLen;
                if (outside) pos = pos.normalized * maxLen;

                marker.rectTransform.anchoredPosition = pos;
                Color c = ColorOf(t);
                c.a = outside ? 0.6f : 1f;
                marker.color = c;
                marker.enabled = t.State != RescueState.Arrived;   // 已抵達的不再顯示
            }
        }

        private void CreateRestroomMarker()
        {
            _restroomMarker = RuntimeUi.Box("RestroomMarker", _markerLayer, new Color(0.1f, 0.75f, 0.45f));
            _restroomMarker.sprite = RuntimeUi.Circle;
            _restroomMarker.type = Image.Type.Simple;
            _restroomMarker.raycastTarget = false;
            RuntimeUi.Anchor(_restroomMarker.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero,
                             Vector2.one * _restroomMarkerSize, new Vector2(0.5f, 0.5f));

            var label = RuntimeUi.Label("WC", _restroomMarker.transform, "WC", 16, Color.white,
                                        TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
            RuntimeUi.Stretch(label.rectTransform);
            _restroomMarker.gameObject.SetActive(false);
        }

        private void UpdateRestroomMarker(Vector3 playerPos, float radius, float pixelsPerMeter)
        {
            // 換關時廁所會換一個，所以定時重找
            if (Time.unscaledTime >= _nextRestroomScan)
            {
                _nextRestroomScan = Time.unscaledTime + 0.5f;
                _restroom = FindRestroom(playerPos.y);
            }

            _restroomMarker.gameObject.SetActive(_restroom != null);
            if (_restroom == null) return;

            Vector3 d = _restroom.position - playerPos;
            Vector2 pos = new Vector2(d.x, d.z) * pixelsPerMeter;
            float maxLen = radius - _restroomMarkerSize * 0.5f;
            if (pos.magnitude > maxLen) pos = pos.normalized * maxLen;
            _restroomMarker.rectTransform.anchoredPosition = pos;
        }

        private Transform FindRestroom(float playerY)
        {
            Transform best = null;
            float bestHeight = _sameFloorHeight;
            foreach (var go in GameObject.FindGameObjectsWithTag("Restroom"))
            {
                float height = Mathf.Abs(go.transform.position.y - playerY);
                if (height >= bestHeight) continue;
                best = go.transform;
                bestHeight = height;
            }
            return best;
        }

        private void CreatePlayerMarker()
        {
            var go = new GameObject("PlayerMarker", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_markerLayer, false);
            _playerMarker = (RectTransform)go.transform;
            _playerMarker.sizeDelta = Vector2.one * _playerMarkerSize;
            var img = go.GetComponent<Image>();
            img.sprite = _dotSprite;
            img.color = Color.white;
            img.raycastTarget = false;

            // 朝向指示：繞著玩家點旋轉的小點
            var arm = new GameObject("Facing", typeof(RectTransform));
            arm.transform.SetParent(_playerMarker, false);
            _playerFacing = (RectTransform)arm.transform;
            _playerFacing.sizeDelta = _playerMarker.sizeDelta;

            var tip = new GameObject("Tip", typeof(RectTransform), typeof(Image));
            tip.transform.SetParent(_playerFacing, false);
            var tipRt = (RectTransform)tip.transform;
            tipRt.sizeDelta = Vector2.one * (_playerMarkerSize * 0.5f);
            tipRt.anchoredPosition = new Vector2(0f, _playerMarkerSize * 0.75f);
            var tipImg = tip.GetComponent<Image>();
            tipImg.sprite = _dotSprite;
            tipImg.color = new Color(1f, 0.85f, 0.2f);
            tipImg.raycastTarget = false;
        }

        private static Color ColorOf(IRescueTarget t)
        {
            switch (t.Type)
            {
                case NpcType.Child: return new Color(1f, 0.55f, 0.85f);
                case NpcType.Elderly: return new Color(0.7f, 0.65f, 1f);
                default: return new Color(0.45f, 0.85f, 1f);
            }
        }
    }
}
