// Written by Claude (AI assistant).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Characters
{
    /// <summary>
    /// 手電筒：有 PlayerAbilities.HasFlashlight (第三關) 時，玩家右手拿著手電筒往前伸，按 Q 開關燈。
    /// - 右手姿勢借用跑步動畫 (Man_Run) 裡「右手往前擺」的那一格：遊戲開始時取樣一次，記下右肩以下所有骨頭的角度，
    ///   之後每幀在 LateUpdate 蓋過動畫，所以走路、跑步時右手都固定在往前伸的樣子 (左手照常擺)。
    /// - 手電筒模型和燈光由程式建立，放在手心 (手指和大拇指之間)，Player prefab 不用另外設定。
    /// - 拿到手電筒時自動開燈，按 Q 關 / 開；失去手電筒 (重新開始回到第一關、讀檔) 時會收起來並關燈。
    /// (F 已經被第三關的 TheaterPushInteraction 用掉，所以用 Q。)
    /// 調整：Play 時改 Pose Time (取樣跑步動畫的哪個時間點，0~1)，會立刻重新取樣，找到右手最往前的那一格。
    /// </summary>
    [RequireComponent(typeof(PlayerAbilities))]
    public class PlayerFlashlight : MonoBehaviour
    {
        [SerializeField] private string _toggleKey = "<Keyboard>/q";

        [Header("Hold pose (從跑步動畫借姿勢)")]
        [SerializeField, Tooltip("名稱以這個結尾的動畫片段")] private string _poseClipName = "Man_Run";
        [SerializeField, Range(0f, 1f), Tooltip("取樣動畫的哪個時間點 (0~1)：找右手往前伸的那一格，Play 時改會立刻更新")]
        private float _poseTime = 0.25f;
        [SerializeField, Tooltip("右手最上面那根骨頭，它和底下所有骨頭都會被蓋成取樣的姿勢")] private string _shoulderBone = "Shoulder.R";
        [SerializeField, Tooltip("舉起 / 放下手的速度")] private float _blendSpeed = 6f;

        [Header("Flashlight model")]
        [SerializeField] private string _palmBone = "Palm.R";
        [SerializeField] private string _fingersBone = "Fingers.R";
        [SerializeField] private string _thumbBone = "Thumb2.R";
        [SerializeField, Range(0f, 1f), Tooltip("握的位置 (手背那條線)：0 = 手掌骨頭 (手腕)，1 = 手指骨頭 (指根)")] private float _gripLerp = 0.6f;
        [SerializeField, Range(0f, 1f), Tooltip("再往大拇指拉多少：0 = 不拉 (會在手背外側)，1 = 拉到大拇指上。0.5 左右就是手心")] private float _thumbLerp = 0.5f;
        [SerializeField, Tooltip("手電筒再偏移一點 (玩家本地方向，x 負 = 往身體內側)")] private Vector3 _gripOffset = new Vector3(-0.01f, 0f, 0f);
        [SerializeField, Tooltip("手電筒往下照的角度 (度)")] private float _aimPitch = 8f;
        [SerializeField] private Color _bodyColor = new Color(0.15f, 0.15f, 0.17f);
        [SerializeField] private Color _headColor = new Color(0.55f, 0.55f, 0.58f);

        [Header("Light")]
        [SerializeField] private float _range = 18f;
        [SerializeField] private float _spotAngle = 45f;
        [SerializeField] private float _intensity = 15f;
        [SerializeField] private Color _lightColor = new Color(1f, 0.95f, 0.8f);

        private PlayerAbilities _abilities;
        private Animator _animator;
        private InputAction _toggleAction;
        private Transform _palm, _fingers, _thumb;
        private Transform[] _armBones = new Transform[0];   // 右肩和它底下所有骨頭
        private Quaternion[] _holdPose = new Quaternion[0];  // 取樣到的 localRotation
        private float _sampledTime = -1f;
        private Transform _model;
        private Light _light;
        private float _weight;   // 0 = 動畫原本的手，1 = 拿手電筒的姿勢
        private bool _hadFlashlight;   // 上一次檢查時有沒有手電筒，用來判斷「剛拿到」

        public bool IsOn => _light != null && _light.enabled;

        private void Awake()
        {
            _abilities = GetComponent<PlayerAbilities>();
            _animator = GetComponentInChildren<Animator>();

            Transform shoulder = FindDeep(transform, _shoulderBone);
            if (shoulder != null)
                _armBones = shoulder.GetComponentsInChildren<Transform>();
            else
                Debug.LogWarning($"[PlayerFlashlight] 找不到骨頭 {_shoulderBone}，右手不會擺姿勢", this);
            _palm = FindDeep(transform, _palmBone);
            _fingers = FindDeep(transform, _fingersBone);
            _thumb = FindDeep(transform, _thumbBone);

            SampleHoldPose();
            BuildModel();
            _toggleAction = new InputAction("Flashlight", InputActionType.Button, _toggleKey);
        }

        private void OnEnable()
        {
            _toggleAction.Enable();
            _abilities.Changed += OnAbilitiesChanged;
            OnAbilitiesChanged();   // 測試場景預設就有手電筒，一開始就要亮
        }

        private void OnDisable()
        {
            _toggleAction.Disable();
            _abilities.Changed -= OnAbilitiesChanged;
        }

        private void OnDestroy()
        {
            _toggleAction.Dispose();
        }

        private void Update()
        {
            if (!Mathf.Approximately(_sampledTime, _poseTime))   // Play 時在 Inspector 改了 Pose Time
                SampleHoldPose();

            bool has = _abilities.HasFlashlight;
            if (has && _toggleAction.WasPressedThisFrame())
                _light.enabled = !_light.enabled;

            _weight = Mathf.MoveTowards(_weight, has ? 1f : 0f, _blendSpeed * Time.deltaTime);
            _model.gameObject.SetActive(_weight > 0.5f);
        }

        // Animator 在 LateUpdate 之前已經把這一幀的動畫套到骨頭上，這裡再把右手蓋掉
        private void LateUpdate()
        {
            for (int i = 0; i < _armBones.Length && _weight > 0f; i++)
                _armBones[i].localRotation = Quaternion.Slerp(_armBones[i].localRotation, _holdPose[i], _weight);

            if (_model.gameObject.activeSelf)
                PlaceModel();
        }

        // 剛拿到手電筒 → 自動開燈；被拿掉 (換關、重新開始、讀檔) → 關燈
        private void OnAbilitiesChanged()
        {
            bool has = _abilities.HasFlashlight;
            if (has && !_hadFlashlight)
                _light.enabled = true;
            else if (!has)
                _light.enabled = false;
            _hadFlashlight = has;
        }

        // ================= 從跑步動畫取樣姿勢 =================

        // AnimationClip.SampleAnimation 會把整個角色擺成動畫某一格的樣子。
        // 先存下所有骨頭的位置和角度 → 取樣 → 記下右手的角度 → 全部還原，角色本身不會被移動。
        private void SampleHoldPose()
        {
            _sampledTime = _poseTime;
            if (_armBones.Length == 0 || _animator == null || _animator.runtimeAnimatorController == null)
                return;

            AnimationClip clip = null;
            foreach (AnimationClip c in _animator.runtimeAnimatorController.animationClips)
                if (c != null && c.name.EndsWith(_poseClipName)) { clip = c; break; }
            if (clip == null)
            {
                Debug.LogWarning($"[PlayerFlashlight] Animator 裡找不到名稱結尾是 {_poseClipName} 的動畫", this);
                return;
            }

            Transform[] all = _animator.GetComponentsInChildren<Transform>();
            var savedPos = new Vector3[all.Length];
            var savedRot = new Quaternion[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                savedPos[i] = all[i].localPosition;
                savedRot[i] = all[i].localRotation;
            }
            Vector3 rootPos = transform.position;
            Quaternion rootRot = transform.rotation;

            clip.SampleAnimation(_animator.gameObject, _poseTime * clip.length);

            var pose = new List<Quaternion>(_armBones.Length);
            foreach (Transform bone in _armBones)
                pose.Add(bone.localRotation);
            _holdPose = pose.ToArray();

            for (int i = 0; i < all.Length; i++)
                all[i].SetLocalPositionAndRotation(savedPos[i], savedRot[i]);
            transform.SetPositionAndRotation(rootPos, rootRot);
        }

        // ================= 手電筒模型 =================

        // 放在手心：先取「手掌 → 手指」線上的一點 (這條線在手背那側)，再往大拇指拉過去，就是握拳中空的地方。
        // 方向跟著身體朝前，不跟著骨頭轉，這樣不用管骨頭的軸向
        private void PlaceModel()
        {
            Vector3 grip;
            if (_palm != null && _fingers != null)
            {
                grip = Vector3.Lerp(_palm.position, _fingers.position, _gripLerp);
                if (_thumb != null)
                    grip = Vector3.Lerp(grip, _thumb.position, _thumbLerp);
            }
            else if (_palm != null)
                grip = _palm.position;
            else
                grip = transform.TransformPoint(new Vector3(0.2f, 1.1f, 0.4f));

            _model.position = grip + transform.TransformDirection(_gripOffset);
            _model.rotation = transform.rotation * Quaternion.Euler(_aimPitch, 0f, 0f);
        }

        // 筒身 + 燈頭 + 燈光；z 軸 (forward) 是照射方向，原點在握的地方 (筒身中間)
        private void BuildModel()
        {
            _model = new GameObject("Flashlight").transform;
            _model.SetParent(transform, false);

            // Unity 的 Cylinder 是高 2、直徑 1、沿 y 軸，轉 90 度讓它沿 z 軸
            CreatePart("Body", new Vector3(0f, 0f, 0f), new Vector3(0.035f, 0.08f, 0.035f), _bodyColor);
            CreatePart("Head", new Vector3(0f, 0f, 0.09f), new Vector3(0.055f, 0.025f, 0.055f), _headColor);

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(_model, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, 0.12f);
            _light = lightGo.AddComponent<Light>();
            _light.type = LightType.Spot;
            _light.range = _range;
            _light.spotAngle = _spotAngle;
            _light.intensity = _intensity;
            _light.color = _lightColor;
            _light.shadows = LightShadows.None;
            _light.enabled = false;
            lightGo.AddComponent<Game.Core.Fx.FlashlightFx>();   // 光束灰塵、燈頭光暈等粒子特效

            _model.gameObject.SetActive(false);
        }

        private void CreatePart(string partName, Vector3 localPos, Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = partName;
            Destroy(part.GetComponent<Collider>());   // 不要撞到玩家自己的 CharacterController
            part.layer = gameObject.layer;
            part.transform.SetParent(_model, false);
            part.transform.localPosition = localPos;
            part.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            part.transform.localScale = scale;

            var renderer = part.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null)
            {
                var mat = new Material(lit);
                mat.SetColor("_BaseColor", color);
                renderer.material = mat;
            }
        }

        private static Transform FindDeep(Transform parent, string boneName)
        {
            if (parent.name == boneName)
                return parent;
            foreach (Transform child in parent)
            {
                Transform found = FindDeep(child, boneName);
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
