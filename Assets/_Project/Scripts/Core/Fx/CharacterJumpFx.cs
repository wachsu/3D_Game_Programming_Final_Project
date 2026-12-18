using UnityEngine;

namespace Game.Core.Fx
{
    /// <summary>
    /// 4.D.3 角色跳躍特效：掛在玩家身上，從 CharacterController 的著地狀態與速度偵測
    /// 起跳 / 落地，播音效並噴灰塵。不引用 PlayerMotor，只讀 Unity 內建元件，
    /// 所以不論用 R 鍵、IPlayerMotor.Jump 還是彈跳床起跳都會觸發。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CharacterJumpFx : MonoBehaviour
    {
        [Header("Optional overrides (empty = procedural)")]
        [SerializeField] private AudioClip _jumpClip;
        [SerializeField] private AudioClip _landClip;
        [SerializeField] private Material _particleMaterial;

        [Header("Settings")]
        [SerializeField, Range(0f, 1f)] private float _volume = 0.7f;
        [SerializeField] private float _minJumpVelocity = 1.5f;   // 向上速度超過才算起跳
        [SerializeField] private float _minAirTime = 0.12f;       // 離地至少這麼久才算落地（避免走下小台階）
        [SerializeField] private float _hardLandSpeed = 8f;       // 落地速度達此值視為最重

        private CharacterController _controller;
        private AudioSource _audio;
        private AudioClip _landLight, _landHard;
        private bool _wasGrounded = true;
        private float _airTime;
        private float _maxFallSpeed;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;

            if (_jumpClip == null) _jumpClip = ProceduralAudio.Jump();
            if (_landClip != null) { _landLight = _landClip; _landHard = _landClip; }
            else { _landLight = ProceduralAudio.Land(0f); _landHard = ProceduralAudio.Land(1f); }
        }

        private void Update()
        {
            bool grounded = _controller.isGrounded;
            float vy = _controller.velocity.y;

            if (_wasGrounded && !grounded && vy > _minJumpVelocity)
                OnJump();

            if (!grounded)
            {
                _airTime += Time.deltaTime;
                _maxFallSpeed = Mathf.Max(_maxFallSpeed, -vy);
            }
            else if (!_wasGrounded)
            {
                if (_airTime >= _minAirTime)
                    OnLand(Mathf.Clamp01(_maxFallSpeed / _hardLandSpeed));
                _airTime = 0f;
                _maxFallSpeed = 0f;
            }

            _wasGrounded = grounded;
        }

        private void OnJump()
        {
            _audio.PlayOneShot(_jumpClip, _volume * Game.UI.GameSettings.SfxVolume);
            ParticleFactory.CreateDust(FeetPosition(), 6, _particleMaterial).Play();
        }

        private void OnLand(float intensity)
        {
            _audio.PlayOneShot(intensity > 0.5f ? _landHard : _landLight, _volume * Game.UI.GameSettings.SfxVolume * Mathf.Lerp(0.6f, 1f, intensity));
            ParticleFactory.CreateDust(FeetPosition(), Mathf.RoundToInt(Mathf.Lerp(6f, 18f, intensity)), _particleMaterial).Play();
        }

        private Vector3 FeetPosition()
        {
            return transform.position + _controller.center - Vector3.up * (_controller.height * 0.5f - _controller.skinWidth);
        }
    }
}
