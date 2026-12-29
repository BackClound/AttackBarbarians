using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 升级卡背包格子：卡面（复用 <see cref="UpgradeCardDisplayView"/>）+ 库存张数 + 当前养成等级 + 使用按钮。
/// </summary>
/// <remarks>
/// <para><b>是否需要挂载：</b>是。<c>UpgradeCardBagPanelUI</c> 的格子模板，由面板按筛选结果实例化。</para>
/// <para><b>职责边界：</b>只刷显示与回发点击，扣卡与写等级全在
/// <see cref="UpgradeCardManager.TryUseCard(string, out string)"/>，本组件不碰存档。</para>
/// <para><b>场景接线：</b>由 <c>UpgradeCardBagPanelBuilder</c> 生成，见 docs/TODO.md Fix-6。</para>
/// </remarks>
public class UpgradeCardBagItemView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private UpgradeCardDisplayView cardDisplay;
    [SerializeField] private TMP_Text ownedText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private Button useButton;
    [SerializeField] private Image dimImage;

    private string cardConfigId = string.Empty;

    /// <summary>格子上的「使用」按钮被点击时向上回发卡片的配置 ID。</summary>
    public event Action<string> UseClicked;

    /// <summary>本格子当前绑定的升级卡配置 ID，未绑定或空卡时为空串。</summary>
    public string CardConfigId => cardConfigId;

    /// <summary>绑定使用按钮点击。</summary>
    private void Awake()
    {
        if (useButton != null)
        {
            useButton.onClick.AddListener(OnUseClicked);
        }
    }

    /// <summary>解绑使用按钮点击。</summary>
    private void OnDestroy()
    {
        if (useButton != null)
        {
            useButton.onClick.RemoveListener(OnUseClicked);
        }
    }

    /// <summary>刷新格子展示。</summary>
    /// <param name="card">升级卡配置；为 null 时隐藏整格。</param>
    /// <param name="ownedCount">库存张数。</param>
    /// <param name="levelDescription">当前养成等级文案，例 <c>Lv.3/10</c> 或 <c>累计 5 级</c>。</param>
    /// <param name="canUse">是否允许使用（库存为 0 或通用卡时为 <c>false</c>）。</param>
    public void SetData(UpgradeCardSO card, int ownedCount, string levelDescription, bool canUse)
    {
        if (card == null)
        {
            cardConfigId = string.Empty;
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);
        cardConfigId = card.ConfigId;
        cardDisplay?.SetData(card);

        if (ownedText != null)
        {
            ownedText.text = ownedCount > 0 ? $"x{ownedCount}" : "暂无";
            ownedText.color = ownedCount > 0
                ? UiTechWastelandPalette.AccentAmber
                : UiTechWastelandPalette.TextSecondary;
        }

        if (levelText != null)
        {
            levelText.text = levelDescription ?? string.Empty;
        }

        if (dimImage != null)
        {
            dimImage.enabled = ownedCount <= 0;
        }

        SetUseInteractable(canUse);
    }

    /// <summary>设置使用按钮的可点状态。</summary>
    /// <param name="interactable">为 <c>true</c> 时可点。</param>
    public void SetUseInteractable(bool interactable)
    {
        if (useButton != null)
        {
            useButton.interactable = interactable;
        }
    }

    /// <summary>使用按钮回调：把配置 ID 交给上层，由服务扣卡。</summary>
    private void OnUseClicked()
    {
        if (string.IsNullOrWhiteSpace(cardConfigId))
        {
            return;
        }

        UseClicked?.Invoke(cardConfigId);
    }
}
