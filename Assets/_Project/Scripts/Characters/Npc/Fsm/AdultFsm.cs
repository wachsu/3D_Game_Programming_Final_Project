// Written by Claude (AI assistant).
using System;
using Game.Core;
using UnityEngine;

namespace Game.Characters
{
    /// <summary>
    /// 大人 FSM：正常速度、穩定跟隨、不亂跑。前面被會動的東西 (清潔車、其他人) 擋住時會側身讓開。
    ///
    ///   Waiting ──E──▶ Following ──被擋住──▶ Avoiding ──讓開了 / 超時──▶ Following
    ///                     │ ▲                    │
    ///                     └─┴──玩家到廁所────────┴──▶ EnteringRestroom ──走到──▶ Arrived
    /// </summary>
    public class AdultFsm : EscortFsm<AdultFsm.AdultState>
    {
        public enum AdultState { Waiting, Following, Avoiding, EnteringRestroom, Arrived }

        [Serializable]
        public class Settings
        {
            [Tooltip("往前檢查幾公尺內有沒有擋路的東西")] public float DetectDistance = 1.0f;
            [Tooltip("有路要走卻幾乎沒移動超過幾秒，也算被擋住")] public float StuckTime = 0.8f;
            [Tooltip("側身讓開的距離 (公尺)")] public float SidestepDistance = 1.2f;
            [Tooltip("讓開最多幾秒")] public float AvoidMaxTime = 1.5f;
            [Tooltip("讓完之後幾秒內不會再讓 (避免一直來回)")] public float AvoidCooldown = 1.0f;
        }

        private readonly Settings _s;
        private float _stuckTimer;
        private Vector3 _lastPosition;
        private float _cooldown;

        public AdultFsm(EscortFollower npc, Settings settings) : base(npc) { _s = settings; }

        public override RescueState RescueState =>
            State == AdultState.Waiting ? RescueState.Waiting :
            State == AdultState.Arrived ? RescueState.Arrived : RescueState.Following;

        public override void Begin() => ChangeState(AdultState.Waiting);

        protected override void OnEnter(AdultState state)
        {
            switch (state)
            {
                case AdultState.Waiting:
                case AdultState.Arrived:
                    Npc.Stop();
                    break;
                case AdultState.Following:
                    _stuckTimer = 0f;
                    _lastPosition = Npc.transform.position;
                    Npc.StartFollowing();
                    break;
                case AdultState.Avoiding:
                    Sidestep();
                    break;
                case AdultState.EnteringRestroom:
                    break;   // 由 OnPlayerArrivedAtRestroom 開始走
            }
        }

        protected override void OnExit(AdultState state)
        {
            if (state == AdultState.Avoiding)
                _cooldown = _s.AvoidCooldown;
        }

        protected override void OnTick(float dt)
        {
            _cooldown -= dt;
            switch (State)
            {
                case AdultState.Waiting:
                    if (WaitForInteract("[E] Excuse me, where's the restroom?"))
                        ChangeState(AdultState.Following);
                    break;

                case AdultState.Following:
                    Npc.SetLabel("", White);
                    Npc.FollowTick();
                    if (_cooldown <= 0f && IsBlocked(dt))
                        ChangeState(AdultState.Avoiding);
                    break;

                case AdultState.Avoiding:
                    Npc.SetLabel("Excuse me!", Yellow);
                    if (TimeInState >= _s.AvoidMaxTime || (TimeInState > 0.3f && !Npc.HasPath))
                        ChangeState(AdultState.Following);
                    break;

                case AdultState.EnteringRestroom:
                    Npc.SetLabel("", White);
                    if (Npc.RestroomReached(TimeInState))
                        Arrive();
                    break;

                case AdultState.Arrived:
                    Npc.SetLabel("Thanks a lot!", Green);
                    Npc.TickArrived(TimeInState);
                    break;
            }
        }

        public override void OnPlayerArrivedAtRestroom(Transform restroom)
        {
            if (State != AdultState.Following && State != AdultState.Avoiding)
                return;
            ChangeState(AdultState.EnteringRestroom);
            if (!Npc.BeginEnterRestroom(restroom))
                Arrive();
        }

        public override void OnReachedRestroom()
        {
            if (State != AdultState.Waiting && State != AdultState.Arrived)
                Arrive();
        }

        private void Arrive()
        {
            ChangeState(AdultState.Arrived);
            Npc.RaiseRescueCompleted();
        }

        // 被擋住：(1) 前面有會動的東西，或 (2) 有路要走卻卡住不動
        private bool IsBlocked(float dt)
        {
            // 快走到玩家身邊時本來就會減速，不算卡住
            if (!Npc.HasPath || Npc.IsHolding || Npc.DistanceToPlayer < Npc.FollowDistance + 1f)
            {
                _stuckTimer = 0f;
                _lastPosition = Npc.transform.position;
                return false;
            }

            Transform t = Npc.transform;
            if (Physics.SphereCast(t.position + Vector3.up * 0.9f, 0.25f, t.forward, out RaycastHit hit,
                                   _s.DetectDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                bool movable = hit.collider.attachedRigidbody != null && !hit.collider.attachedRigidbody.isKinematic;
                bool otherPerson = hit.collider is CharacterController && hit.transform != Npc.Player && !hit.transform.IsChildOf(t);
                if (movable || otherPerson)
                    return true;
            }

            // 卡住偵測：每 StuckTime 秒檢查一次移動距離
            _stuckTimer += dt;
            if (_stuckTimer >= _s.StuckTime)
            {
                bool stuck = EscortFollower.FlatDistance(t.position, _lastPosition) < 0.15f;
                _stuckTimer = 0f;
                _lastPosition = t.position;
                return stuck;
            }
            return false;
        }

        // 往比較空的那一側 (左或右) 跨一步
        private void Sidestep()
        {
            Transform t = Npc.transform;
            Vector3 origin = t.position + Vector3.up * 0.9f;
            float rightFree = Physics.Raycast(origin, t.right, out RaycastHit r, _s.SidestepDistance + 0.3f, ~0, QueryTriggerInteraction.Ignore) ? r.distance : 99f;
            float leftFree = Physics.Raycast(origin, -t.right, out RaycastHit l, _s.SidestepDistance + 0.3f, ~0, QueryTriggerInteraction.Ignore) ? l.distance : 99f;
            Vector3 side = rightFree >= leftFree ? t.right : -t.right;
            Npc.WalkTo(t.position + side * _s.SidestepDistance + t.forward * 0.3f);
        }
    }
}
