using UnityEngine;
using UnityEngine.UI;

public class Health : MonoBehaviour
{
    [SerializeField, Min(0f)] private float Mhealth = 100f;
    [SerializeField] private Slider healthBar;

    private float ch;    // 当前血量
    private bool baba;   // 死亡标记

    private void Awake()
    {
        ch = Mhealth;
        updateBar();
    }

    public void td(float damage)   // 扣血
    {
        if (ch <= 0f || baba) return;

        ch = Mathf.Max(0f, ch - damage);
        updateBar();

        if (ch <= 0f)
        {
            baba = true;
            Debug.Log("你死了");
        }
    }

    private void updateBar()
    {
        if (healthBar == null)
        {
            Debug.LogError("Health 的 Health Bar 没拖东西，血条不会动。", this);
            return;
        }

        healthBar.minValue = 0f;
        healthBar.maxValue = Mhealth;
        healthBar.value = ch;
    }

    [ContextMenu("测试扣血")]
    private void testDamage()
    {
        if (!Application.isPlaying) return;
        td(10f);
    }
}
