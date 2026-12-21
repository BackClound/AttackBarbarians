using UnityEngine;

/// <summary>
/// 实体状态机：管理 <see cref="EntityState"/> 的进入、退出与每帧更新。
/// </summary>
/// <remarks>纯 C# 类，无需挂载。由 <see cref="Entity"/> 持有并由 Controller 驱动。</remarks>
public class StateMachine
{
    /// <summary>当前激活的状态。</summary>
    public EntityState currentState { get; private set; }

    /// <summary>
    /// 设置初始状态并触发 <see cref="EntityState.OnEnter"/>。
    /// </summary>
    /// <param name="state">首个状态实例。</param>
    /// <remarks>仅用于实例首次初始化。已持有状态时属于用法错误（对象池复用应改用 <see cref="ResetState"/>），按 <c>LogError</c> 上报。</remarks>
    public void InitialState(EntityState state)
    {
        if (currentState != null)
        {
            Debug.LogError("[StateMachine] InitialState 调用时已有激活状态（" +
                           (currentState.GetType().Name ?? "null") + "）。对象池复用应改用 ResetState。",
                           state?.Context);
            return;
        }

        currentState = state;
        currentState?.OnEnter();
    }

    /// <summary>
    /// 强制重置为指定状态：无条件 Exit 旧状态、Enter 新状态。
    /// </summary>
    /// <param name="state">目标状态；为 null 时等价于 <see cref="Clear"/>。</param>
    /// <remarks>
    /// 与 <see cref="ChangeState"/> 的区别：不做「同状态早返回」，也不要求旧状态非空，
    /// 因此可用于对象池复用把一个死亡态实例强制拉回起始态。
    /// 目标状态的 <see cref="EntityState.OnEnter"/> 负责复位 <c>isAnimFinished</c> 等按次状态。
    /// </remarks>
    public void ResetState(EntityState state)
    {
        currentState?.OnExit();
        currentState = state;
        currentState?.OnEnter();
    }

    /// <summary>清空当前状态，不调用 <see cref="EntityState.OnExit"/>（用于回池，表现层已由回收流程统一复位）。</summary>
    public void Clear()
    {
        currentState = null;
    }

    /// <summary>切换到新状态：先 Exit 旧状态再 Enter 新状态。</summary>
    /// <param name="newState">目标状态。</param>
    public void ChangeState(EntityState newState)
    {
        if (currentState == newState) return;

        if (currentState == null)
        {
            currentState = newState;
            currentState?.OnEnter();
            return;
        }

        if (newState == null)
        {
            Debug.LogError("[StateMachine] ChangeState 目标状态为 null，状态机保持不变。", currentState.Context);
            return;
        }

        currentState.OnExit();
        currentState = newState;
        currentState.OnEnter();
    }

    /// <summary>驱动当前状态的 <see cref="EntityState.OnUpdate"/>。</summary>
    public void UpdateState()
    {
        currentState?.OnUpdate();
    }

    /// <summary>驱动当前状态的 <see cref="EntityState.OnFixedUpdate"/>。</summary>
    public void FixedUpdateState()
    {
        currentState?.OnFixedUpdate();
    }
}
