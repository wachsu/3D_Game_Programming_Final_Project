// Written by Claude (AI assistant).
using System;
using Game.Core;
using UnityEngine;

namespace Game.Characters
{
    /// <summary>
    /// 老人 FSM：走得慢；追不上玩家時會停下來喘氣，玩家就算馬上回到她身邊，也要等她喘完才會再走；
    /// 連續走太久也會累，要停下來休息。
    ///
    ///   Waiting ──E──▶ Following ──玩家太遠──▶ LaggingBehind (停下來喘，開始倒數)
    ///                    ▲   │                      │ 玩家回來
    ///                    │   │                      ▼
    ///                    │   └──體力用完──▶ Recovering (喘完剩下的時間，至少一下下) ──喘完──┐
    ///                    └──────────────────────────────────────────────────────────────────────┘
    ///   Following / LaggingBehind / Recovering ──玩家到廁所──▶ EnteringRestroom ──▶ Arrived
    /// </summary>
    public class ElderlyFsm : EscortFsm<ElderlyFsm.ElderlyState>
    {
        public enum ElderlyState { Waiting, Following, LaggingBehind, Recovering, EnteringRestroom, Arrived }

        [Serializable]
        public class Settings
        {
            [Tooltip("連續走幾秒會累 (體力)")] public float StaminaSeconds = 15f;
            [Tooltip("累了要休息幾秒")] public float RestSeconds = 2.5f;
            [Tooltip("追不上玩家時要喘幾秒 (從落後那一刻開始算)")] public float LagRestSeconds = 3f;
            [Tooltip("玩家回到身邊後，最少還要再等幾秒才走")] public float MinCatchBreathSeconds = 0.8f;
        }

        private readonly Settings _s;
        private float _stamina;
        private float _restRemaining;   // 還要喘幾秒 (落後時就開始倒數)
        private bool _fromLagging;

        public ElderlyFsm(EscortFollower npc, Settings settings) : base(npc)
        {
            _s = settings;
            _stamina = settings.StaminaSeconds;
        }

        public override RescueState RescueState =>
            State == ElderlyState.Waiting ? RescueState.Waiting :
            State == ElderlyState.Arrived ? RescueState.Arrived : RescueState.Following;

        public override void Begin() => ChangeState(ElderlyState.Waiting);

        protected override void OnEnter(ElderlyState state)
        {
            switch (state)
            {
                case ElderlyState.Waiting:
                case ElderlyState.Arrived:
                    Npc.Stop();
                    break;
                case ElderlyState.Following:
                    Npc.StartFollowing();
                    break;
                case ElderlyState.LaggingBehind:
                    Npc.Stop();
                    _restRemaining = _s.LagRestSeconds;   // 一落後就開始喘
                    break;
                case ElderlyState.Recovering:
                    Npc.Stop();
                    _restRemaining = _fromLagging
                        ? Mathf.Max(_s.MinCatchBreathSeconds, _restRemaining)   // 落後時還沒喘完的部分
                        : _s.RestSeconds;                                        // 走太久累了
                    break;
            }
        }

        protected override void OnExit(ElderlyState state)
        {
            _fromLagging = state == ElderlyState.LaggingBehind;
        }

        protected override void OnTick(float dt)
        {
            switch (State)
            {
                case ElderlyState.Waiting:
                    if (WaitForInteract("[E] Help me to the restroom!"))
                        ChangeState(ElderlyState.Following);
                    break;

                case ElderlyState.Following:
                    Npc.SetLabel("", White);
                    Npc.FollowTick();
                    if (Npc.HasPath && !Npc.IsHolding)
                        _stamina -= dt;   // 走路才會消耗體力，停著等玩家不會
                    if (Npc.DistanceToPlayer > Npc.TooFarDistance)
                        ChangeState(ElderlyState.LaggingBehind);
                    else if (_stamina <= 0f)
                        ChangeState(ElderlyState.Recovering);
                    break;

                case ElderlyState.LaggingBehind:
                    Npc.FacePlayer();
                    Npc.SetLabel("Wait for me! *huff*", Orange);
                    Rest(dt);
                    if (Npc.DistanceToPlayer <= Npc.ComeBackDistance)
                        ChangeState(ElderlyState.Recovering);
                    break;

                case ElderlyState.Recovering:
                    Npc.FacePlayer();
                    Npc.SetLabel(_fromLagging ? "Phew... one moment." : "Let me catch my breath...", Orange);
                    Rest(dt);
                    if (_restRemaining <= 0f)
                    {
                        _stamina = _s.StaminaSeconds;
                        ChangeState(Npc.DistanceToPlayer > Npc.TooFarDistance ? ElderlyState.LaggingBehind : ElderlyState.Following);
                    }
                    break;

                case ElderlyState.EnteringRestroom:
                    Npc.SetLabel("", White);
                    if (Npc.RestroomReached(TimeInState))
                        Arrive();
                    break;

                case ElderlyState.Arrived:
                    Npc.SetLabel("Thank you, dear!", Green);
                    Npc.TickArrived(TimeInState);
                    break;
            }
        }

        // 喘氣：倒數剩下的時間，體力也慢慢回復
        private void Rest(float dt)
        {
            _restRemaining -= dt;
            _stamina = Mathf.Min(_s.StaminaSeconds, _stamina + dt * _s.StaminaSeconds / Mathf.Max(0.1f, _s.RestSeconds));
        }

        public override void OnPlayerArrivedAtRestroom(Transform restroom)
        {
            if (State != ElderlyState.Following && State != ElderlyState.LaggingBehind && State != ElderlyState.Recovering)
                return;
            ChangeState(ElderlyState.EnteringRestroom);
            if (!Npc.BeginEnterRestroom(restroom))
                Arrive();
        }

        public override void OnReachedRestroom()
        {
            if (State != ElderlyState.Waiting && State != ElderlyState.Arrived)
                Arrive();
        }

        private void Arrive()
        {
            ChangeState(ElderlyState.Arrived);
            Npc.RaiseRescueCompleted();
        }
    }
}
