using System;
using Game.Core;
using Game.Core.Fx;
using UnityEngine;

namespace Game.Level
{
    [RequireComponent(typeof(Collider))]
    public class BonusTreasure : MonoBehaviour, ISaveable
    {
        [Header("Score")]
        [SerializeField] private string _id;
        [SerializeField] private string _displayName = "Treasure";
        [SerializeField] private int _points = 500;
        [SerializeField] private float _bonusSeconds = 0f;

        [Header("Motion")]
        [SerializeField] private Transform _visual;
        [SerializeField] private float _spinSpeed = 90f;
        [SerializeField] private float _bobAmplitude = 0.15f;
        [SerializeField] private float _bobSpeed = 2f;

        [Header("Feedback (empty = procedural)")]
        [SerializeField] private AudioClip _pickupClip;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.8f;
        [SerializeField] private GameObject _collectFxPrefab;

        public string Id => string.IsNullOrEmpty(_id) ? $"{gameObject.scene.name}/{name}" : _id;
        public string DisplayName => _displayName;
        public int Points => _points;
        public bool Collected { get; private set; }

        private Vector3 _visualOrigin;
        private float _phase;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (_visual == null) _visual = transform.childCount > 0 ? transform.GetChild(0) : transform;
            _visualOrigin = _visual.localPosition;
            _phase = UnityEngine.Random.value * Mathf.PI * 2f;
        }

        private void Start()
        {
            var sm = ScoreManager.Instance;
            if (sm != null && sm.IsCollected(Id)) SetCollected(true);
        }

        private void Update()
        {
            _visual.Rotate(0f, _spinSpeed * Time.deltaTime, 0f, Space.World);
            if (_visual != transform)
                _visual.localPosition = _visualOrigin + Vector3.up * (Mathf.Sin(Time.time * _bobSpeed + _phase) * _bobAmplitude);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Collected || !other.CompareTag("Player")) return;

            var sm = ScoreManager.Instance;
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;

            Vector3 pos = _visual.position;
            if (sm != null) sm.CollectTreasure(Id, _points, pos);
            else GameEvents.RaiseTreasureCollected(Id, _points, pos);

            if (gm != null && _bonusSeconds > 0f) gm.AddTime(_bonusSeconds);

            PlayFeedback(pos);
            SetCollected(true);
        }

        private void PlayFeedback(Vector3 pos)
        {
            ParticleFactory.CreateFlash(pos).Play();
            if (_pickupClip == null) _pickupClip = ProceduralAudio.Pickup();
            AudioSource.PlayClipAtPoint(_pickupClip, pos, _volume * Game.UI.GameSettings.SfxVolume);
            if (_collectFxPrefab != null) Instantiate(_collectFxPrefab, pos, Quaternion.identity);
        }

        private void SetCollected(bool collected)
        {
            Collected = collected;
            gameObject.SetActive(!collected);
        }

        [Serializable]
        private class State { public bool Collected; }

        public string SaveId => "Treasure:" + Id;
        public string CaptureState() => JsonUtility.ToJson(new State { Collected = Collected });

        public void RestoreState(string json)
        {
            var s = JsonUtility.FromJson<State>(json);
            if (s != null) SetCollected(s.Collected);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 0.5f);
        }
    }
}
