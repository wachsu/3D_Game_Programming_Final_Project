// Written by Claude (AI assistant).
using System;
using Game.Characters.Pathfinding;
using Game.Core;
using UnityEngine;

namespace Game.Characters
{
    /// <summary>
    /// 小孩 FSM：走得比較快；玩家太久沒注意他 (離太遠，或他不在鏡頭畫面裡)，就會被玩具吸引跑掉，
    /// 玩家要走過去按 E 才會回來。
    ///
    ///   Waiting ──E──▶ Following ──太久沒被注意──▶ Distracted ──停頓一下──▶ RunningToToy ──跑到──▶ PlayingWithToy
    ///                    ▲  │                                                                        │
    ///                    │  └──玩家到廁所──▶ EnteringRestroom ──▶ Arrived                    玩家靠近按 E
    ///                    │                         ▲                                                 ▼
    ///                    └─────────追上玩家────────┴──────────────────────────────────────────── Returning
    /// </summary>
    public class ChildFsm : EscortFsm<ChildFsm.ChildState>
    {
        public enum ChildState { Waiting, Following, Distracted, RunningToToy, PlayingWithToy, Returning, EnteringRestroom, Arrived }

        [Serializable]
        public class Settings
        {
            [Tooltip("玩家在幾公尺內，而且小孩在鏡頭畫面裡，才算有在注意他")] public float AttentionRange = 2.5f;
            [Tooltip("沒被注意多久之後分心 (秒，最短)")] public float DistractAfterMin = 2f;
            [Tooltip("沒被注意多久之後分心 (秒，最長)，每次在兩者之間隨機")] public float DistractAfterMax = 5f;
            [Tooltip("分心時先停下來看玩具幾秒")] public float DistractedPause = 1.2f;
            [Tooltip("跑去玩具的速度")] public float RunSpeed = 5f;
            [Tooltip("被找回後追上玩家的速度")] public float ReturnSpeed = 4.5f;
            [Tooltip("找玩具的範圍 (公尺)：場景裡沒有 ToyAttractor 時，在這個距離內隨機挑一個可走的位置")] public float ToySearchRadius = 12f;
            [Tooltip("玩具至少要離小孩幾公尺")] public float ToyMinDistance = 4f;
            [Tooltip("跑去玩具最多幾秒，卡住也算到了")] public float RunTimeout = 8f;
        }

        private readonly Settings _s;
        private float _unnoticed;          // 累積多久沒被注意
        private float _distractThreshold;  // 這次要累積到幾秒才分心
        private Vector3 _toyTarget;

        public ChildFsm(EscortFollower npc, Settings settings) : base(npc) { _s = settings; }

        public override RescueState RescueState
        {
            get
            {
                switch (State)
                {
                    case ChildState.Waiting: return RescueState.Waiting;
                    case ChildState.Arrived: return RescueState.Arrived;
                    case ChildState.Distracted:
                    case ChildState.RunningToToy:
                    case ChildState.PlayingWithToy: return RescueState.Wandering;   // 救援清單可以顯示「跑掉了」
                    default: return RescueState.Following;
                }
            }
        }

        public override void Begin() => ChangeState(ChildState.Waiting);

        protected override void OnEnter(ChildState state)
        {
            switch (state)
            {
                case ChildState.Waiting:
                case ChildState.PlayingWithToy:
                case ChildState.Arrived:
                    Npc.Stop();
                    break;

                case ChildState.Following:
                    _unnoticed = 0f;
                    _distractThreshold = UnityEngine.Random.Range(_s.DistractAfterMin, _s.DistractAfterMax);
                    Npc.StartFollowing();
                    break;

                case ChildState.Distracted:
                    Npc.Stop();
                    _toyTarget = PickToyTarget();
                    break;

                case ChildState.RunningToToy:
                    Npc.SetSpeed(_s.RunSpeed);
                    if (!Npc.WalkTo(_toyTarget))
                        ChangeState(ChildState.PlayingWithToy);
                    break;

                case ChildState.Returning:
                    Npc.StartFollowing();
                    Npc.SetSpeed(_s.ReturnSpeed);
                    break;
            }
        }

        protected override void OnTick(float dt)
        {
            switch (State)
            {
                case ChildState.Waiting:
                    if (WaitForInteract("[E] I need to pee!"))
                        ChangeState(ChildState.Following);
                    break;

                case ChildState.Following:
                    Npc.SetLabel("", White);
                    Npc.FollowTick();
                    if (IsNoticedByPlayer())
                        _unnoticed = Mathf.Max(0f, _unnoticed - dt * 2f);   // 有在看他：慢慢消氣
                    else
                        _unnoticed += dt;
                    if (_unnoticed >= _distractThreshold)
                        ChangeState(ChildState.Distracted);
                    break;

                case ChildState.Distracted:
                    Npc.SetLabel("Ooh! Toys!", Yellow);
                    Npc.FaceTowards(_toyTarget);
                    if (TimeInState >= _s.DistractedPause)
                        ChangeState(ChildState.RunningToToy);
                    break;

                case ChildState.RunningToToy:
                    Npc.SetLabel("Yay!", Yellow);
                    bool reached = TimeInState > 0.3f && !Npc.HasPath;
                    if (reached || TimeInState >= _s.RunTimeout)
                        ChangeState(ChildState.PlayingWithToy);
                    break;

                case ChildState.PlayingWithToy:
                    // 要玩家走過來按 E 才會回去 (規格：跑掉要重新找回並互動)
                    if (Npc.DistanceToPlayer <= Npc.InteractRange)
                    {
                        Npc.FacePlayer();
                        Npc.SetLabel("[E] Come back, we need to go!", White);
                        if (Npc.InteractPressed())
                            ChangeState(ChildState.Returning);
                    }
                    else
                    {
                        Npc.SetLabel("Wheee!", Yellow);
                    }
                    break;

                case ChildState.Returning:
                    Npc.SetLabel("Okay...", White);
                    Npc.FollowTick();
                    if (Npc.IsHolding || Npc.DistanceToPlayer <= Npc.FollowDistance + 0.5f)
                        ChangeState(ChildState.Following);
                    break;

                case ChildState.EnteringRestroom:
                    Npc.SetLabel("", White);
                    if (Npc.RestroomReached(TimeInState))
                        Arrive();
                    break;

                case ChildState.Arrived:
                    Npc.SetLabel("Thank you!", Green);
                    Npc.TickArrived(TimeInState);
                    break;
            }
        }

        public override void OnPlayerArrivedAtRestroom(Transform restroom)
        {
            // 跑去玩的時候不會跟著進廁所，要先把他找回來
            if (State != ChildState.Following && State != ChildState.Returning)
                return;
            ChangeState(ChildState.EnteringRestroom);
            if (!Npc.BeginEnterRestroom(restroom))
                Arrive();
        }

        public override void OnReachedRestroom()
        {
            if (State == ChildState.Following || State == ChildState.Returning || State == ChildState.EnteringRestroom)
                Arrive();
        }

        private void Arrive()
        {
            ChangeState(ChildState.Arrived);
            Npc.RaiseRescueCompleted();
        }

        // 有在注意：玩家在 AttentionRange 內，而且小孩在主鏡頭畫面裡
        private bool IsNoticedByPlayer()
        {
            if (Npc.DistanceToPlayer > _s.AttentionRange)
                return false;
            Camera cam = Camera.main;
            if (cam == null)
                return true;
            Vector3 v = cam.WorldToViewportPoint(Npc.transform.position + Vector3.up * 0.6f);
            return v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f;
        }

        // 先找場景裡的 ToyAttractor (玩具展示區)；沒有的話在附近隨機挑一個走得到的位置
        private Vector3 PickToyTarget()
        {
            Vector3 me = Npc.transform.position;
            ToyAttractor best = null;
            float bestDist = float.MaxValue;
            foreach (ToyAttractor toy in ToyAttractor.All)
            {
                if (toy.gameObject.scene != Npc.gameObject.scene)
                    continue;
                float d = EscortFollower.FlatDistance(me, toy.transform.position);
                if (d >= _s.ToyMinDistance && d <= _s.ToySearchRadius && d < bestDist)
                {
                    best = toy;
                    bestDist = d;
                }
            }
            if (best != null)
                return best.RandomPoint();

            AStarGrid grid = Npc.Grid;
            for (int i = 0; i < 6; i++)
            {
                Vector2 dir = UnityEngine.Random.insideUnitCircle.normalized;
                float dist = UnityEngine.Random.Range(_s.ToyMinDistance, _s.ToySearchRadius);
                Vector3 candidate = me + new Vector3(dir.x, 0f, dir.y) * dist;
                GridNode node = grid.NearestWalkable(candidate);
                if (node != null && AStarPathfinder.FindPath(grid, me, node.WorldPosition) != null)
                    return node.WorldPosition;
            }
            return me + Npc.transform.forward * _s.ToyMinDistance;
        }
    }
}
