namespace FpsShooter.Combat
{
    /// <summary>
    /// Всё, что может получать урон от оружия. Позволяет не привязывать Weapon
    /// к конкретным классам врагов.
    /// </summary>
    public interface IDamageable
    {
        void TakeDamage(float amount);
    }
}
