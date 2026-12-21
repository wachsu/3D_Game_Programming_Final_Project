// Written by Claude (AI assistant).
using System;
using Game.Core;
using UnityEngine;

namespace Game.Characters
{
    /// <summary>三個護送 NPC FSM 的共同介面，EscortFollower 只透過這個跟 FSM 溝通。</summary>
    public abstract class EscortFsm
    {
        public abstract string StateName { get; }
        public abstract RescueState RescueState { get; }
        public abstract void Begin();
        public abstract void Tick(float dt);
        public abstract void OnPlayerArrivedAtRestroom(Transform restroom);   // 玩家走進廁所觸發區
        public abstract void OnReachedRestroom();                             // NPC 自己碰到廁所觸發區
    }

    /// <summary>
    /// 用 enum 當狀態的 FSM 骨架：記錄目前狀態、在這個狀態待了幾秒，換狀態時呼叫 Exit / Enter。
    /// 每個子類別 (AdultFsm、ChildFsm、ElderlyFsm) 有自己的狀態 enum 和轉換規則。
    /// </summary>
    public abstract class EscortFsm<TState> : EscortFsm where TState : struct, Enum
    {
        protected readonly EscortFollower Npc;
        protected TState State { get; private set; }
        protected float TimeInState { get; private set; }

        protected EscortFsm(EscortFollower npc) { Npc = npc; }

        public override string StateName => State.ToString();

        public override void Tick(float dt)
        {
            TimeInState += dt;
            OnTick(dt);
        }

        protected void ChangeState(TState next)
        {
            OnExit(State);
            State = next;
            TimeInState = 0f;
            OnEnter(next);
            Npc.NotifyStateChanged();
        }

        protected abstract void OnEnter(TState state);
        protected virtual void OnExit(TState state) { }
        protected abstract void OnTick(float dt);

        // ---- 三個 FSM 都會用到的小工具 ----

        protected static readonly Color White = Color.white;
        protected static readonly Color Orange = new Color(1f, 0.6f, 0.2f);
        protected static readonly Color Yellow = new Color(1f, 0.9f, 0.3f);
        protected static readonly Color Green = new Color(0.4f, 1f, 0.5f);

        /// <summary>
        /// Waiting：焦點 NPC 才顯示提示
        /// 按 E 回傳 true (並送出 RescueStarted)。
        /// </summary>
        protected bool WaitForInteract(string prompt)
        {
            // 1. 不是焦點 (不在範圍內，或旁邊有更近的 NPC)：什麼都不顯示
            if (!Npc.IsFocused)
            {
                Npc.SetLabel("", White);
                return false;
            }

            Npc.FacePlayer();

            // 2. 是焦點，但名額滿了，NPC 不回應
            if (!Npc.CanStartEscort)
            {
                Npc.SetLabel("", White);
                return false;
            }

            // 3. 是焦點，名額也有空：顯示 [E] 提示，按 E 就接受
            Npc.SetLabel(prompt, White);
            if (!Npc.InteractPressed())
                return false;
            Npc.RaiseRescueStarted();
            return true;
        }
    }
}
