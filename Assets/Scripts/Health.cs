using UnityEngine;
using UnityEngine.UI;

public class Health : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField] private Slider healthBar;

    private float currentHealth;
    private bool isDead;

    private void Awake()
    {
        currentHealth = maxHealth;
        UpdateBar();
    }

    public void TakeDamage(float damage)
    {
        if (isDead || damage <= 0f) return;

        currentHealth = Mathf.Max(0f, currentHealth - damage);
        UpdateBar();

        if (currentHealth <= 0f)
        {
            isDead = true;
            Debug.Log($"{gameObject.name} 已死亡");

            // 后续在这里接死亡动画、禁用控制或重生。
        }
    }

    private void UpdateBar()
    {
        if (healthBar == null) return;

        healthBar.minValue = 0f;
        healthBar.maxValue = maxHealth;
        healthBar.value = currentHealth;
    }

    [ContextMenu("测试：扣除20点血")]
    private void TestDamage()
    {
        if (Application.isPlaying)
            TakeDamage(20f);
    }
}