/// <summary>
/// 弹窗面板契约：供常驻弹窗层在页面切换时统一收口（docs/TODO.md 缺陷 15）。
/// </summary>
/// <remarks>
/// <para><b>为什么需要它：</b>弹窗宿主从页面根节点（<c>BattlePagePanelRoot</c> / <c>ShopPageRoot</c>）
/// 提到了与 <c>BottomNav</c> 同级的常驻 <c>PopupLayerRoot</c> 下之后，切页不再连带把弹窗 <c>SetActive(false)</c>。
/// 显隐改由 <c>MainSceneView.ShowPage</c> 遍历本接口逐个 <see cref="ClosePopup"/>，
/// 于是「切页再切回来弹窗带着旧数据自己弹回来」与「再点入口没反应」这两个症状都不会出现 ——
/// 前者靠整页停用、后者靠各面板 <c>OnDisable</c> 自收口，两条兜底在新结构下都不再触发。</para>
/// <para><b>谁来实现：</b><see cref="UiPanelBase"/> 直接在基类实现（结算 / 签到 / 背包等派生面板免费获得），
/// 以及 MainScene 里四个不继承 <see cref="UiPanelBase"/> 的弹窗 Presenter。</para>
/// <para><b>查找方式：</b><c>MainSceneView</c> 用 <c>GetComponentsInChildren&lt;IPopupPanel&gt;(true)</c>
/// 在弹窗层子树内发现实现者，所以新增弹窗面板不需要在 <c>MainSceneView</c> 上加序列化字段；
/// 面板只要挂进 <c>PopupLayerRoot</c> 就自动被收口。</para>
/// </remarks>
public interface IPopupPanel
{
    /// <summary>
    /// 弹窗当前是否开着。以序列化的 <c>root</c> 节点激活态为准，不看面板自己记的可见标志：
    /// 整页被 <c>SetActive(false)</c> 时 <c>root.activeSelf</c> 仍为 <c>true</c>，这正是收口要纠正的状态。
    /// </summary>
    bool IsPopupOpen { get; }

    /// <summary>关闭弹窗，语义与面板自己的关闭按钮一致（该播退场的播退场，该停协程的停协程）。</summary>
    void ClosePopup();
}
